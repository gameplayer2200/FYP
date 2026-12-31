"""YF slide Foley. Run Python 3 directly. No samples, plugins or external assets."""
import io
import math
import random
import struct
import wave
from pathlib import Path

RATE = 48000
DURATION = .80
N = round(RATE * DURATION)
T = [i / RATE for i in range(N)]
PEAK, RECOVER = 1 / 15, .65


def smooth(x):
    x = min(1., max(0., x))
    return x * x * (3. - 2. * x)


def window(t, start, rise, release, stop):
    return smooth((t-start) / rise) * smooth((stop-t) / (stop-release))


def velocity(t):
    # Matches PlayerSlideTrack.SpeedAt with the standing exit.
    if t < PEAK:
        return 6 + 6 * smooth(t / PEAK)
    if t < RECOVER:
        return 12 - 9.5 * smooth((t-PEAK) / (RECOVER-PEAK))
    return 2.5 * (1 - smooth((t-RECOVER) / (DURATION-RECOVER)))


def biquad(x, hz, high=False, q=.70710678):
    w = math.tau * hz / RATE
    c, a = math.cos(w), math.sin(w) / (2*q)
    b = (1+c if high else 1-c) * .5 / (1+a)
    sign = -2 if high else 2
    a1, a2 = 2*c/(1+a), (a-1)/(1+a)
    x1 = x2 = y1 = y2 = 0.
    out = []
    for sample in x:
        y = b*(sample+sign*x1+x2) + a1*y1 + a2*y2
        out.append(y)
        x2, x1, y2, y1 = x1, sample, y1, y
    return out


def rms(a):
    return math.sqrt(sum(x*x for x in a) / len(a))


def band(rng, low, high, n=N, q=.7071):
    # Warm up filters before selecting a 0.8 s excerpt.
    x = [rng.random()*2-1 for _ in range(n + 6000)]
    x = biquad(biquad(x, low, True), high, False, q)
    x = biquad(x, high * 1.28)[-n:]
    scale = 1 / rms(x)
    return [v*scale for v in x]


def scrape(rng, x):
    # Read the surface in distance, not time, so each ridge passes more
    # slowly as the player decelerates. Index one sample at peak speed.
    stone = band(rng, 164, 700, q=.88)
    grit = band(rng, 1470, 4720)
    wear = band(rng, 27, 91)
    air = band(rng, 180, 970)
    dust = band(rng, 760, 2470)
    weight = band(rng, 85, 248)
    # A sparse layer of grains. Uneven little ridges, not a ratchet loop.
    contact = [0.] * N
    for _ in range(156):
        start = rng.randrange(N)
        width = rng.randrange(26, 260)
        amount = rng.random()**1.6
        for j in range(start, min(start + width, N)):
            contact[j] += amount * math.sin(math.pi*(j-start)/width)**2

    phase = 0.
    for i, t in enumerate(T):
        speed = velocity(t)/12
        phase += speed
        k = int(phase)
        def read(field):
            return field[k] + (field[k+1]-field[k]) * (phase-k)

        # Sole grabs first, then the leg plate bears weight at 0.2 s.
        drag = window(t, .037, .055, .34, .662) * speed**.66
        press = 1 + .32 * math.exp(-((t-.207)/.047)**2)
        texture = max(.32, 1+.24*read(wear))
        x[i] += drag * press * texture * (
            .54 * read(stone) + (.255+.56*read(contact))*read(grit))
        x[i] += .28 * dust[i] * drag * speed**.52
        x[i] += weight[i] * (.53 * window(t,.026,.029,.069,.193) +
                              .43 * window(t,.160,.036,.211,.328))
        x[i] += .26 * air[i] * window(t, .006, .060, .123, .515) * speed


def seat(rng, x, at, strength, size, spring):
    """Short, lossy non-harmonic modes of a latch seated against a bushing."""
    start = round(at * RATE)
    length = min(round(.13*RATE), N-start)
    hit = band(rng, 680*size, 3940*size, length)
    pad = band(rng, 128*size, 432*size, length)
    modes = ((193, .027, .78), (421, .014, .52), (892, .010, .39),
             (1673, .007, .28), (2575, .004, .16))
    for i in range(length):
        u = i / RATE
        ring = sum(a*math.exp(-u/d)*math.sin(math.tau*hz*size*u)
                   for hz, d, a in modes)
        body = .64 * pad[i]*math.exp(-u/.020)
        snap = spring * (.84*hit[i]*math.exp(-u/.006)+ring)
        x[start+i] += strength * (body + snap) * smooth(u/.0014) * smooth((.130-u)/.032)


def build():
    rng = random.Random(730085)
    x = [0.] * N
    scrape(rng, x)
    seat(rng, x, .009, 1.08, 1.07, 1.16)
    seat(rng, x, .033, .81, .79, .80)
    seat(rng, x, .192, .55, .76, .33)
    # As the knee unlocks the plate brushes, then settles softly.
    brushed = band(rng, 355, 1680)
    for i, t in enumerate(T):
        x[i] += .129*brushed[i]*window(t, .583, .046, .640, .700)
    seat(rng, x, RECOVER, .79, .89, .75)
    seat(rng, x, .672, .28, 1.27, .53)

    x = biquad(biquad(x, 6450), 68, True)
    gain = 10**(-23.5/20)/rms(x)
    limit = 10**(-7.8/20)
    pcm = [round(32767 * limit * math.tanh(v * gain / limit) *
                 window(t,.000,.004,.742,.795)) for t,v in zip(T,x)]
    return pcm


def write():
    pcm = build()
    assert len(pcm) == 38400 and pcm[0] == pcm[-1] == 0
    with io.BytesIO() as data:
        with wave.open(data, 'wb') as w:
            w.setparams((1,2,RATE,0,'NONE',''))
            w.writeframes(struct.pack('<%dh' % N, *pcm))
        out = Path(__file__).resolve().parents[2] / 'work' / '07' / 'Slide.wav'
        out.parent.mkdir(parents=True,exist_ok=True)
        if not out.exists() or out.read_bytes() != data.getvalue():
            out.write_bytes(data.getvalue())
    db = lambda signal: 20*math.log10(signal/32768)
    print(f'{out.name}  {N/RATE:.3f}s  {RATE}Hz mono PCM16  '
          f'RMS {db(rms(pcm)):.2f} dBFS  peak {db(max(map(abs,pcm))):.2f} dBFS')


if __name__ == '__main__':
    write()
