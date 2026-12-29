# Run in PowerShell with ffmpeg and ffprobe on PATH. Sources are real 60 fps Blender PNGs.
[CmdletBinding()]
param([ValidateSet('run','walk','squat','all')][string]$Mode='all')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root
$Data=[ordered]@{walk=@(64,3,'01-Walk');run=@(44,4,'02-Run');squat=@(180,1,'03-Squat')}
foreach ($key in $Data.Keys) {
    if ($Mode -ne 'all' -and $Mode -ne $key){continue}
    $n,$repeat,$name=$Data[$key]
    $options=@('-hide_banner','-loglevel','error','-nostdin','-y')
    foreach($camera in 'hero','side','foot'){
        $folder="work/sequence/$key-$camera"
        $files=Get-ChildItem -LiteralPath $folder -File -Filter '*.png'
        if ($files.Count -ne $n){throw "Expected $n frames in $folder, got $($files.Count)"}
        for ($i=0;$i -lt $n;$i++){
            $f=Get-Item -LiteralPath ("$folder/{0:d4}.png" -f $i)
            if ($f.Length -lt 10000){throw "Short frame $f"}
        }
        $options+=@('-framerate','60','-start_number','0','-i',"$folder/%04d.png")
    }
    $filters=foreach ($i in 0,1,2){
        "[$i"+":v]loop=loop=$($repeat-1):size=$n"+":start=0,trim=end_frame=$($n*$repeat),setpts=N/(60*TB),setsar=1[v$i]"
    }
    $filter=($filters -join ';')+';[v0][v1][v2]concat=n=3:v=1:a=0,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[out]'
    $target="films/$name.mp4"
    & ffmpeg @options -filter_complex $filter -map '[out]' -an -c:v libx264 -threads 6 -preset slow -crf 15 -pix_fmt yuv420p -color_primaries bt709 -color_trc bt709 -colorspace bt709 -r 60 -movflags +faststart $target
    if ($LASTEXITCODE -ne 0){throw "Encoding failed for $key"}
    $test=& ffprobe -v error -select_streams v:0 -count_frames -show_entries 'stream=width,height,codec_name,nb_read_frames,avg_frame_rate,pix_fmt,duration' -of json $target | ConvertFrom-Json
    $v=$test.streams[0]
    if ([int]$v.nb_read_frames -ne $n*$repeat*3 -or $v.width -ne 1920 -or $v.height -ne 1080 -or $v.avg_frame_rate -ne '60/1'){throw "Failed frame verification $key"}
    $v | ConvertTo-Json | Set-Content -LiteralPath "work/$key-video.json" -Encoding utf8
    Write-Output "$target $($v.nb_read_frames) frames, $($v.duration) s"
}
