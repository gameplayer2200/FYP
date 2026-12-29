$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
$src = Join-Path $PSScriptRoot '../../Library/MetroPhase1'
$dest = Join-Path $PSScriptRoot '../../Assets/Audio/Metro/Field'
[void][IO.Directory]::CreateDirectory($src)
[void][IO.Directory]::CreateDirectory($dest)
$voice=[System.Speech.Synthesis.SpeechSynthesizer]::new()
$voice.SelectVoice('Microsoft Huihui Desktop')
$lines = [ordered]@{
    Empty = '这里是零号窗口。您旁边的座位，还有人吗？'
    Call = '二时十七分。三号站台。请失主本人来认领。'
    Echo = '不用去失物亭了。你已经在车上了。'
    Track1 = '末班车已停运。请不要在站台逗留。'
    Track2 = '刚才这段脚步，是从箱子里录下来的。'
    Track3 = '你把我带回去以后。谁来关实验室的门？'
}
try {
    foreach ($key in $lines.Keys) {
        $voice.Rate = if ($key -eq 'Track3') {-3} else {-1}
        $voice.SetOutputToWaveFile((Join-Path $src "$key.wav"))
        $voice.Speak($lines[$key])
        $voice.SetOutputToNull()
    }
} finally { $voice.Dispose() }
@'
import numpy as np, wave, sys
from pathlib import Path
src, out=map(Path,sys.argv[1:])
rng=np.random.default_rng(22)
rate=22050
def save(key,x):
    with wave.open(str(out/(key+'.wav')),'wb') as w:
        w.setparams((1,2,rate,0,'NONE',''))
        w.writeframes(np.int16(np.clip(x,-1,1)*29500).tobytes())
for key in ('Empty','Call','Echo','Track1','Track2','Track3'):
    with wave.open(str(src/(key+'.wav')),'rb') as w:
        data=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)
        hz=w.getframerate()
    phase=np.arange(0,len(data),hz/rate*(.91 if key=='Track3' else .975))
    x=np.interp(phase+6*np.sin(phase/813),np.arange(len(data)),data)
    x=np.convolve(x,np.ones(6)/6,'same')-np.convolve(x,np.ones(78)/78,'same')
    x=np.pad(np.tanh(x/np.max(abs(x))*3), (1700,12000))
    y=x.copy()
    for delay,f in [(1701,.26),(3440,.15),(5870,.09),(10399,.06)]:
        y[delay:]+=x[:-delay]*f
    t=np.arange(len(y))/rate
    y+=rng.normal(0,.014 if 'Track' in key else .009,len(y))
    if key=='Track3':y+=x[::-1]*.19
    if key=='Track2':
        for d in (0.27,.9,1.54,2.12,3.32,3.85):
            y+=(np.sin(531*(t-d))+rng.normal(0,.44,len(t)))*np.exp(-31*np.abs(t-d))*.4
    save(key,y*.65)
t=np.arange(rate*2)/rate
r=np.zeros_like(t)
for at in [0,.084,.168,.252,.336,.78,.864,.948,1.032,1.116]:
    u=t-at
    for i,f in enumerate((1100,1463,2771,3414)):
        r+=np.sin(2*np.pi*f*u)*np.exp(-np.maximum(0,u)*(7+2*i))*(u>0)/(i+1)
save('Ring',r*.31)
t=t[:4500]
save('Latch',np.exp(-32*t)*(.52*np.sin(1631*t)+.19*rng.normal(size=len(t)))+np.exp(-92*abs(t-.066))*.42*np.sin(943*t))
'@ | & "$env:LOCALAPPDATA\Python\pythoncore-3.14-64\python.exe" - $src $dest
if ($LASTEXITCODE -ne 0) {throw 'Audio generation failed'}
