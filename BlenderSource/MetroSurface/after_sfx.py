"""Metro phases 5–7 Foley and PA. Run with Python 3 + NumPy, Windows Huihui Desktop.
Use --effects-only on machines without the Chinese system voice. No source recordings.
"""
import base64
import io
import os
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[2] / 'Assets/Resources/MetroAfter'
HZ = 22050
TAU = np.pi * 2
RNG = np.random.default_rng(21707)


def clock(seconds):
    return np.arange(round(seconds * HZ)) / HZ


def band(t, low, high, samples=None):
    """Periodic filtered noise, or a band of the provided recording."""
    f = np.fft.rfftfreq(len(t), 1 / HZ)
    shape = (1 - np.exp(-(f / low)**4)) * np.exp(-(f / high)**4)
    raw = RNG.standard_normal(len(t)) if samples is None else samples
    x = np.fft.irfft(np.fft.rfft(raw) * shape, n=len(t))
    return x / x.std()


def ramp(t, start, end, rise=.03, fall=.09):
    return np.clip((t-start)/rise, 0, 1) * np.clip((end-t)/fall, 0, 1)


def strike(t, start, pitch, decay=.045, grit=.35):
    """Impact excites inharmonic steel, then a short contact scrape."""
    u = np.maximum(0, t-start)
    ring = (np.sin(TAU*pitch*u) + .68*np.sin(TAU*pitch*2.78*u)*np.exp(-u/decay)
            + .35*np.sin(TAU*pitch*5.11*u)*np.exp(-2*u/decay))
    return (t > start) * (ring*np.exp(-u/decay) +
                          grit*RNG.standard_normal(len(t))*np.exp(-u/.006))


def room(x, amount):
    """Tiled station reflections and a diffuse tail."""
    y = x.copy()
    for offset, gain in [(.017, .38), (.041, -.26), (.078, .23), (.135, .13), (.229, .08)]:
        delay = round(offset * HZ)
        y[delay:] += amount*gain*x[:-delay]
    t = clock(.48)
    tail = band(t, 175, 3200)*np.exp(-t/.093)*np.minimum(1, t/.04)
    size = len(x) + len(t) - 1
    echo = np.fft.irfft(np.fft.rfft(x, size)*np.fft.rfft(tail, size), size)
    return y + .14*amount*echo[:len(x)] / np.linalg.norm(tail)


def write(name, x, db, reflections=.4, loop=False):
    if not loop:
        t = np.arange(len(x)) / HZ
        x = room(x, reflections)*ramp(t, 0, t[-1], .002, .038)
    x = x - np.mean(x) if loop else x
    # Leave headroom for simultaneous play and Unity's import compression.
    x = .85*np.tanh(x / x.std() * (10**(db / 20) / .85))
    if not loop:
        # Reject subsonic thumps from asymmetric latch and panel transients.
        guard = HZ // 8
        padded = np.pad(x, guard)
        freq = np.fft.rfftfreq(len(padded), 1 / HZ)
        low = np.fft.irfft(np.fft.rfft(padded)*np.exp(-(freq/25)**2), n=len(padded))
        x = (x-low[guard:-guard])*ramp(t, 0, t[-1], .002, .038)
    data = np.rint(x*32767).astype('<i2').tobytes()
    target = OUT / (name+'.wav')
    out = io.BytesIO()
    with wave.open(out, 'wb') as w:
        w.setparams((1, 2, HZ, 0, 'NONE', ''))
        w.writeframes(data)
    if not target.exists() or target.read_bytes() != out.getvalue():
        target.write_bytes(out.getvalue())
    print(f'{name:14s} {len(x)/HZ:6.2f}s  RMS {20*np.log10(x.std()):5.1f} dBFS')


def inspector():
    # Pull, shear the ticket, spring return and rebound.
    t = clock(.48)
    x = .4*strike(t, .012, 607, .016) + strike(t, .057, 153, .046, .6)
    x += .75*strike(t, .064, 937, .032) + .35*band(t, 1200, 5500)*ramp(t, .04, .122, .016, .055)
    x += .57*strike(t, .195, 421, .029) + .29*strike(t, .214, 843)
    write('Punch', x, -19)
    # The split flaps slow before the ratchet locks.
    t = clock(.68)
    x = .11*band(t, 450, 3800)*ramp(t, .01, .52)
    for at in (.01, .048, .083, .12, .161, .204, .254, .313, .382, .478):
        x += strike(t, at, RNG.uniform(515, 650), .009, .27)
        x += .38*strike(t, at+.009, 295, .007)
    write('Flip', x + .64*strike(t, .506, 197), -22)


def cabinet():
    t = clock(1.35)
    x = .67*strike(t, .015, 387) + .5*strike(t, .068, 272)
    gear = TAU*(54*t + .8*np.sin(16*t) + 17*t*t)
    x += ramp(t, .075, .54, .056)*(.13*np.sin(gear) + .09*np.sin(gear*7) +
                                    .1*band(t, 258, 1990)*(1+.56*np.sin(gear*2)))
    x += strike(t, .537, 139, .087) + .6*strike(t, .562, 441, .077)
    # Uneven hinge tension and a damped stop.
    squeal = TAU*(694*t - 119*t*t + .3*np.sin(35*t))
    x += ramp(t, .54, 1.02, .12, .22)*(.068*np.sin(squeal) + .09*band(t, 540, 1650))
    x += .76*strike(t, 1.01, 108, .064) + .32*strike(t, 1.064, 408)
    write('Cabinet', x, -20)


def doors():
    t = clock(1.7)
    for opening in (True, False):
        # The opening valve dumps pressure first. Closing ends with the bolt.
        at = .054 if opening else 1.01
        x = .6*strike(t, .012, 284, .028)
        x += .26*band(t, 1500, 5300)*ramp(t, at, at+.63, .013, .58)
        slide = ramp(t, .095, 1.23, .2, .36)
        phase = TAU*np.cumsum(slide)/HZ
        x += slide*(.13*band(t, 70, 360) + .055*np.sin(phase*287) +
                    .072*band(t, 380, 2100)*(1+.65*np.sin(phase*23)))
        x += strike(t, 1.202, 124, .067) * (.68 if opening else 1)
        x += .54*strike(t, 1.235, 348)
        if not opening:
            x += .7*strike(t, 1.383, 212) + .47*strike(t, 1.399, 680, .024)
        write('DoorOpen' if opening else 'DoorClose', x, -20)

def double():
    t = clock(2.25)
    # The two plates meet at one click. The second shadow's footsteps rewind.
    step = strike(t, .016, 96, .08) + .28*strike(t, .045, 314)
    x = step + .32*strike(t, .024, 743, .12)
    x += .22*band(t, 610, 1420)*np.exp(-t/.47)
    x += .14*band(t, 108, 440)*ramp(t, .07, 1.91, .6, 1.13)
    for onset, gain in [(.52, .44), (.98, .3), (1.51, .2)]:
        x += gain*np.roll(step[::-1], round(onset*HZ))
    write('Echo', x, -22, .91)


def coast():
    # All modulation completes whole cycles in 12 s. Filtered noise is circular
    # and each axle impact wraps across the boundary with its full decay.
    t = clock(12)
    angle = TAU*t/12
    x = (.81+.12*np.cos(3*angle))*band(t, 38, 101)
    x += (.46+.13*np.sin(7*angle))*band(t, 111, 248)
    x += .32*np.sin(581*angle + 2*np.sin(4*angle))
    x += .17*band(t, 290, 930)*(.88+.3*np.cos(17*angle))
    x += .04*band(t, 990, 3100)
    for at in (.49, 3.77):
        # Soft flange squeal under the floor.
        x += .092*np.exp(5*(np.cos(angle-at)-1))*band(t, 1080, 1280)
    bogie = clock(.57)
    for at in np.arange(0, 12, 1.5):
        for offset, level in [(0, 1), (.147, .76), (.76, .45), (.907, .39)]:
            impact = strike(bogie, 0, RNG.uniform(65, 76), .054, .16)
            impact += .19*strike(bogie, .021, 172, .064)
            impact += .39*band(bogie, 148, 857)*np.exp(-bogie/.043)
            idx = round((at+offset+RNG.uniform(-.009, .009))*HZ)
            x[(idx+np.arange(len(impact))) % len(x)] += impact*level*RNG.uniform(1.1, 2.4)
    write('Coast', x, -22, loop=True)


def announcements():
    lines = {
        'Request': '请出示回程票，或失物凭条。',
        'CabinetVoice': '零零号失物柜已开启。请失主确认，柜内遗失的，是否为您本人。',
        'Board': '列车即将发车。请为左侧空座检票，切勿打扰乘客。',
        'EndOfLine': '行车记录已恢复。全体乘客已下车。司机，请您也下车。',
    }
    # Keep the same PA voice as phase 2. Render in memory, without audio playback.
    script = r"""
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$voice = [System.Speech.Synthesis.SpeechSynthesizer]::new()
try {
    $voice.SelectVoice('Microsoft Huihui Desktop')
    $voice.Rate = 0
    $stream = [IO.MemoryStream]::new()
    $voice.SetOutputToWaveStream($stream)
    $voice.Speak($env:METRO_PA_LINE)
    $voice.SetOutputToNull()
    [Convert]::ToBase64String($stream.ToArray())
} finally { $voice.Dispose() }
"""
    for name, text in lines.items():
        data = subprocess.check_output(
            ['powershell.exe', '-NoProfile', '-NonInteractive', '-Command', script],
            env=dict(os.environ, METRO_PA_LINE=text))
        with wave.open(io.BytesIO(base64.b64decode(data))) as w:
            assert w.getsampwidth() == 2 and w.getnchannels() == 1
            raw = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float)
            rate = w.getframerate()
        active = np.flatnonzero(np.abs(raw) > np.max(abs(raw))*.003)
        raw = raw[active[0]:active[-1]+1]
        speed = .91 if name == 'Request' else .972
        pos = np.arange(0, len(raw), rate*speed/HZ)
        speech = np.interp(pos + 4*np.sin(pos/842), np.arange(len(raw)), raw)
        # Age the horn speaker while preserving the speech band.
        x = np.pad(speech, (round(HZ*.105), round(HZ*.54)))
        t = np.arange(len(x)) / HZ
        x = np.tanh(.39*band(t, 286, 3650, x))
        x += .009*band(t, 510, 4650)
        x += .19*strike(t, .019, 385, .017) + .14*strike(t, t[-1]-.146, 255, .014)
        write(name, x, -19, .59 if name == 'Request' else .86)


if __name__ == '__main__':
    OUT.mkdir(exist_ok=True)
    inspector()
    cabinet()
    doors()
    double()
    coast()
    if '--effects-only' not in sys.argv:
        announcements()
