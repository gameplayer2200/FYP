using UnityEngine;

public sealed partial class CarryMonitor
{
    bool missed, emitting, dark;
    float nextSample, nextCall=32, outsideRing, replayAt, ghostTime, rainfall, quiet, pulseEnd;
    int transits;
    string line, reply;
    AudioSource audioOut, weather;
    static MetroField Field => MetroField.Current;
    bool EchoPair => Free(Phone) && Free(Tape);
    bool RainPair => Free(Phone) && Free(Rain);
    bool ClockPair => Free(Meter) && Free(Ticket);
    bool Calling => outsideRing>0 || (Field && Field.Ringing);

    void ClearTransient()
    {
        nextRelease=warningUntil=outsideRing=replayAt=pulseEnd=rainfall=ghostTime=quiet=0;
        nextCall=32;
        callback=0;
        missed=dark=false;
        pending=-1;
        transits=0;
        line=null;
    }
    void Play(AudioClip clip,float gain=.58f)
    {
        if (!clip) return;
        if (!audioOut) {
            audioOut=gameObject.AddComponent<AudioSource>();
            audioOut.playOnAwake=false;
        }
        audioOut.PlayOneShot(clip,gain);
    }
    void StopSounds()
    {
        if(audioOut && audioOut.isPlaying) audioOut.Stop();
        if(weather && weather.isPlaying) weather.Stop();
    }
    void Feedback(string msg, float duration=3)
    {
        line=msg;
        warningUntil=Time.time+duration;
    }

    float Rate(int i)
    {
        switch(i) {
            case Phone: return missed ? .010f : 0;
            case Meter: return dark ? .020f : -.013f;
            case Tape: return quiet>5 ? -.009f : 0;
            case Rain: return MetroField.UmbrellaOpen ? .024f : -.028f;
            default: return ClockPair && items[Meter].state.Stage>=1 ? .003f : 0;
        }
    }
    void Hear(NoiseBus.Noise n)
    {
        if(emitting || GamePause.Paused || !Live || Lab || IsOpen || !Free(Tape) ||
           InTransit || n.Loudness<.38f || !PlayerInputGate.CanAct) return;
        float distance=(n.Position-transform.position).magnitude;
        if(distance>=12) return;
        recordedLevel=Mathf.Max(recordedLevel,n.Loudness);
        // 蹲伏不留录音。脚步小幅叠加，冲刺、投掷和柜门产生更大的峰值。
        float gain=Mathf.InverseLerp(.38f,1f,n.Loudness);
        items[Tape].state.Add(Mathf.Lerp(.002f,.016f,gain*gain)*(1-distance/12));
        quiet=0;
    }
    void SoundAlarm(float strength)
    {
        emitting=true;
        try { NoiseBus.Emit(transform.position,strength); }
        finally { emitting=false; }
    }

    public static void MissedCall()
    {
        if(!active || !active.Free(Phone)) return;
        active.missed=true;
        active.items[Phone].state.Add(.335f);
        active.CrossTalk();
    }
    public static void Silenced()
    {
        if (!active || !active.Carried(Phone)) return;
        active.missed=false;
        active.outsideRing=0;
        active.items[Phone].state.Resolve();
    }

    void CrossTalk()
    {
        if (!EchoPair) return;
        replayAt=Time.time+1.4f;
        items[Tape].state.Add(.18f);
    }
    void EnvironmentTick(float dt)
    {
        quiet+=dt;
        if(Time.time>=nextSample) {
            nextSample=Time.time+.22f;
            dark=!PlayerGear.FlashlightOn && ((Surface && Field && Field.LocalDark) ||
                (WorldPresence.Current=="Factory" && FactoryShift.Current==FactoryShift.Phase.Night));
        }
        if(!EchoPair) replayAt=0;
        if (replayAt>0 && Time.time>=replayAt && CanPulse) {
            replayAt=0;
            Play(kit.echo,.47f);
            Feedback("电话 × 磁带   /   磁带里也响起同一句来电。",4);
            SoundAlarm(.48f);
        }
        bool wetLine=RainPair && CanPulse;
        if(wetLine && !weather) {
            weather=gameObject.AddComponent<AudioSource>();
            weather.playOnAwake=false;
            weather.loop=true;
            weather.clip=kit.rain;
        }
        if(weather) {
            float gain=wetLine ? (Calling || MetroField.UmbrellaOpen ? .58f : .21f) : 0;
            rainfall=Mathf.MoveTowards(rainfall,gain,dt*.75f);
            weather.volume=rainfall;
            if(rainfall>0 && !weather.isPlaying) weather.Play();
            if(rainfall<=0 && weather.isPlaying) weather.Stop();
        }
        // 表站由原电话负责，站外沿用相同的来电/耗电规则。
        if(Surface || !Free(Phone) || Pursuit) { outsideRing=0; return; }
        if(callback>0) callback=callback<=dt ? -1 : callback-dt;
        if(outsideRing>0) {
            outsideRing-=dt;
            if(Input.GetKeyDown(KeyCode.T) && BatterySystem.Instance && BatterySystem.Instance.Battery>2 &&
               !Afterimage07State.Draining && !BatterySystem.IsDimensionalPhaseActive) {
                BatterySystem.Instance.Drain(2);
                Silenced();
                if(audioOut) audioOut.Stop();
                Feedback("来电已挂断   /   电量 −2");
            } else if(outsideRing<=0) {
                MissedCall();
                SoundAlarm(1);
            }
        } else if(((nextCall-=dt)<=0 || (callback<0)) && CanPulse) {
            callback=0;
            nextCall=46;
            outsideRing=3.4f;
            Play(kit.ring);
        }
    }

    void StageChanged(int i, Entry e)
    {
        int old=e.lastStage;
        e.lastStage=e.state.Stage;
        if(e.muted || old>=e.lastStage || Lab) return;
        e.pulse=Time.time+2;
        if (CanPulse) {
            Play(e.lastStage==3 ? kit.alarm : kit.click,.52f);
            if(e.lastStage>1 || Time.time>=warningUntil)
                Feedback(Names[i]+"   /   "+Levels[e.lastStage]+"    "+ActionLabel(i));
        }
    }

    static readonly string[] Consequence={
        "听筒自动接通，位置已暴露。", "电表反冲，过载声传遍周围。", "磁带自行外放，附近能听见你的脚步。",
        "验票器正在重复你的到站记录。", "伞扣松脱，收伞声传了出去。"
    };
    void Effects()
    {
        if(Time.time<nextRelease || !kit) return;
        for(int i=0;i<Count;i++) {
            var e=items[i];
            if(!Free(i)) continue;
            if(e.state.Due) {
                // 所有强反应共用一个窗口。此前被其他事件阻塞时先重新提示。
                if(pending!=i) {
                    pending=i;
                    pulseEnd=Time.time+1.15f;
                    Play(kit.alarm);
                    return;
                }
                if(Time.time<pulseEnd) return;
                nextRelease=Time.time+10;
                pending=-1;
                e.state.Discharge();
                if(i==Phone) { missed=false; CrossTalk(); }
                if(i==Rain && MetroField.UmbrellaOpen && Field) Field.LowerCanopy();
                if(i==Meter && Surface) MetroPacing.PowerDip(5,transform.position);
                SoundAlarm(1);
                if(Surface) MetroPacing.ReportRing(transform.position);
                Play(i==Tape?kit.steps:i==Phone?kit.voice:i==Rain?kit.snap:i==Ticket?kit.stamp:kit.surge,.85f);
                Feedback(Names[i]+"   /   "+Consequence[i],4.5f);
                flashUntil=Time.time+.82f;
                return;
            }
        }
        pending=-1;
        if(highest<0) return;
        Entry top=items[highest];
        if(!top.muted && top.state.Stage==2 && Time.time>top.pulse) {
            top.pulse=Time.time+12;
            Play(highest==Tape?kit.steps:highest==Rain?kit.snap:highest==Ticket?kit.stamp:kit.click,.36f);
            SoundAlarm(.55f);
            flashUntil=Time.time+.26f;
        }
    }
}
