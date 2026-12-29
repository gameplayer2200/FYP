"""Original SG-05 relay, interference and contact sounds. Uses only this project's phone recording."""
from pathlib import Path
import wave, numpy as np
root = Path(__file__).resolve().parents[2] / "Assets/Audio/Metro"
dest = root / "Stability"
dest.mkdir(exist_ok=True)
hz = 22050
rng = np.random.default_rng(217)
def noise(duration):
    t = np.arange(int(hz*duration))/hz
    return t, rng.standard_normal(len(t))
def write(name,x):
    x *= np.minimum(1,np.arange(len(x))/80)*np.minimum(1,np.arange(len(x))[::-1]/450)
    x = x/max(abs(x).max(),.01)
    with wave.open(str(dest / (name+'.wav')),'wb') as w:
        w.setparams((1,2,hz,0,'NONE',''))
        w.writeframes((x*29320).astype('<i2').tobytes())
def impact(name, sequence, pitch):
    t,n=noise(max(sequence)+.52)
    snd=t*0
    for i,start in enumerate(sequence):
        dt=t-start
        b=np.maximum(dt,0)
        snd += (dt>=0)*(.29*n*np.exp(-160*b)+.26*np.exp(-24*b)*np.sin(b*(pitch*6.28+350*i-63*b))+
              .21*np.exp(-52*b)*np.sin(b*9042))
    write(name,snd)
impact('Contact',[0,.041],331)
impact('Seal',[.02,.08,.206],166)
impact('Trip',[.015,.04,.27,.36],126)
t,n=noise(.88)
write('Warning',(.8*np.sin(6710*t+3*np.sin(220*t))+.18*n)*np.exp(-12*(t%.24))*(t<.72))
t,n=noise(1.75)
write('Surge',(np.sin(t*345+5*np.sin(206*t))+.3*n)*np.exp(-2.9*t)*(.6+.4*np.cos(62*t)))
t,n=noise(5.5)
rain=n*.068+np.convolve(n,np.ones(11)/11,'same')*.43
for start in rng.uniform(0,5.45,260):
    k=int(start*hz)
    d=t[:950]
    rain[k:k+950]+=rng.uniform(.16,.85)*np.sin(d*rng.uniform(1900,12900)*(1+6*d))*np.exp(-113*d)
write('LineRain',rain)
with wave.open(str(root/'Field/Call.wav')) as w:
    assert w.getsampwidth()==2 and w.getnchannels()==1
    x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)
    rate=w.getframerate()
u=np.arange(0,min(len(x),rate*4.4),rate/hz*.895)
out=np.interp(u+11*np.sin(u*.012),np.arange(len(x)),x)
out[4940:]+=out[:-4940]*.41
write('Overprint',out)
