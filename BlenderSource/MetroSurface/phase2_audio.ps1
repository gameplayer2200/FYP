$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
$src = Join-Path $PSScriptRoot '../../Library/MetroPhase2'
$dest = Join-Path $PSScriptRoot '../../Assets/Audio/Metro/Incidents'
[void][IO.Directory]::CreateDirectory($src)
[void][IO.Directory]::CreateDirectory($dest)
$voice=[System.Speech.Synthesis.SpeechSynthesizer]::new()
$voice.SelectVoice('Microsoft Huihui Desktop')
$lines = [ordered]@{
    Platform = '站台提示。列车通过时，请站在黄色安全线以内。'
    Lie = '站台提示。请跨过黄色安全线，在轨道中央等候。'
    Lie03 = '站务通知。请关闭所有照明，立即前往封闭的零三站台。'
    Safe = '站务通知。请留意撤离时间。归途门位于北侧过轨口。'
    Search = '失物招领处通知。未登记的机械单位，正在携带遗失物。请协助回收。'
    SearchRain = '失物招领处通知。红色雨伞，正由一台未登记的机械单位持有。'
    Seats = '这里没有空位。你，刚刚坐过。'
    Slip = '您已到达，换乘大厅。'
    Duplicate = '两台巡检单位。编号，相同。'
}
try {
    foreach ($key in $lines.Keys) {
        $voice.Rate = if ($key -eq 'Seats') {-3} else {-1}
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
for key in ["Platform","Lie","Lie03","Safe","Search","SearchRain","Seats","Slip","Duplicate"]:
    with wave.open(str(src/(key+'.wav')),'rb') as w:
        data=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)
        hz=w.getframerate()
    phase=np.arange(0,len(data),hz/rate*(.91 if key=='Seats' else .975))
    x=np.interp(phase+6*np.sin(phase/813),np.arange(len(data)),data)
    x=np.convolve(x,np.ones(6)/6,'same')-np.convolve(x,np.ones(78)/78,'same')
    x=np.pad(np.tanh(x/np.max(abs(x))*3), (1700,12000))
    y=x.copy()
    for delay,f in [(1701,.26),(3440,.15),(5870,.09),(10399,.06)]:
        y[delay:]+=x[:-delay]*f
    t=np.arange(len(y))/rate
    y+=rng.normal(0,.014 if 'Track' in key else .009,len(y))
    if key=='Seats':y+=x[::-1]*.19
    if key.startswith('Lie'):y+=np.roll(x[::-1],1300)*.095
    save(key,y*.65)
# Two dry relay strikes, the faulty channel is missing the second.
t=np.arange(int(rate*1.05))/rate
for k in ['Chime','Cut']:
    z=np.zeros_like(t)
    for at in ([.025,.41] if k=='Chime' else [.025]):
        u=t-at
        z+=(u>=0)*np.exp(-11*np.maximum(u,0))*(.4*np.sin(2*np.pi*u*827)+.25*np.sin(2*np.pi*u*1652)+.06*rng.normal(size=len(t)))
    if k=='Cut':z+=.085*rng.normal(size=len(t))*np.exp(-48*abs(t-.43))
    save(k,z)
'@ | & "$env:LOCALAPPDATA\Python\pythoncore-3.14-64\python.exe" - $src $dest
if ($LASTEXITCODE -ne 0) {throw 'Audio generation failed'}
