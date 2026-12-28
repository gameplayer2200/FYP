using UnityEngine;

/// <summary>掌心魔方转动演出：整环锁定落位时，盘心魔方绕世界竖轴同向转过90°，与圆点共用补间进度；到位才换色。音效来自CC0 Small Cube - Twist 9。</summary>
public partial class FreeTwistMazeController
{
    public const float PalmTurnAngle = 90f;
    private bool palmTurnAnimating;
    private Quaternion palmTurnBaseRot = Quaternion.identity;
    private float palmTurnSignedAngle;
    private float palmTurnDuration;
    private float palmTurnProgress;
    private AudioSource palmTurnAudio;
    private AudioClip palmTurnClip;
    public bool IsPalmTurning { get { return palmTurnAnimating; } }
    public float PalmTurnProgress { get { return palmTurnProgress; } }
    public float PalmTurnCurrentAngle { get { return palmTurnSignedAngle * palmTurnProgress; } }
    public float LastTurnDuration { get; private set; }
    public int TurnSoundStarts { get; private set; }
    public int TurnCancelSoundStops { get; private set; }
    public AudioSource TurnAudioSource { get { return palmTurnAudio; } }
    public AudioClip TurnAudioClip { get { return palmTurnClip; } }

    private Transform PalmPresentationRoot() { return externalCube != null ? externalCube : transform; }

    private void BeginPalmTurnAnimation(int dir, float duration)
    {
        Transform root = PalmPresentationRoot();
        palmTurnBaseRot = root.rotation;
        palmTurnSignedAngle = Mathf.Clamp(dir, -1, 1) * PalmTurnAngle; // 顶视：dir>0顺时针；Unity +Y为正俯视顺时针
        palmTurnDuration = Mathf.Max(0.05f, duration); palmTurnProgress = 0f; palmTurnAnimating = true;
        root.rotation = palmTurnBaseRot;
        LastTurnDuration = palmTurnDuration;
        PlayPalmTurnSound(palmTurnDuration);
    }

    private void ApplyPalmTurnProgress(float eased)
    {
        if (!palmTurnAnimating) return;
        palmTurnProgress = Mathf.Clamp01(eased);
        Transform root = PalmPresentationRoot();
        root.rotation = Quaternion.AngleAxis(palmTurnSignedAngle * palmTurnProgress, Vector3.up) * palmTurnBaseRot;
    }

    private void CompletePalmTurnAnimation()
    {
        if (!palmTurnAnimating) return;
        palmTurnProgress = 1f; palmTurnAnimating = false;
        Transform root = PalmPresentationRoot();
        root.rotation = Quaternion.AngleAxis(palmTurnSignedAngle, Vector3.up) * palmTurnBaseRot; // 停留新朝向，下一次从该姿态继续
    }

    private void CancelPalmTurnAnimation()
    {
        if (!palmTurnAnimating) return;
        palmTurnAnimating = false; palmTurnProgress = 0f;
        PalmPresentationRoot().rotation = palmTurnBaseRot;
        if (palmTurnAudio != null && palmTurnAudio.isPlaying) { palmTurnAudio.Stop(); TurnCancelSoundStops++; }
    }

    private void EnsurePalmTurnAudio()
    {
        if (palmTurnAudio != null) return;
        Transform root = PalmPresentationRoot();
        palmTurnAudio = root.GetComponent<AudioSource>(); if (palmTurnAudio == null) palmTurnAudio = root.gameObject.AddComponent<AudioSource>();
        palmTurnAudio.playOnAwake = false; palmTurnAudio.loop = false; palmTurnAudio.spatialBlend = 0f; palmTurnAudio.volume = 1f; palmTurnAudio.priority = 64;
        if (palmTurnClip == null) palmTurnClip = Resources.Load<AudioClip>("Sourced/Audio/Cube/RubiksCube_Twist9_CC0");
    }

    private void PlayPalmTurnSound(float duration)
    {
        EnsurePalmTurnAudio();
        if (palmTurnAudio == null || palmTurnClip == null) return;
        if (palmTurnAudio.isPlaying) palmTurnAudio.Stop();
        // 补间越短，转动越急，音高略高；全部来自同一条真实录音。
        palmTurnAudio.pitch = Mathf.Lerp(1.12f, 0.94f, Mathf.InverseLerp(0.16f, 0.45f, duration));
        palmTurnAudio.volume = 1f;
        palmTurnAudio.PlayOneShot(palmTurnClip, 1.35f);
        TurnSoundStarts++;
    }

}
