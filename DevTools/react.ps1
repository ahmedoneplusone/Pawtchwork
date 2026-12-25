param([int]$level = 6)
# play a level and capture the new reactions close up: heart eyes, "no", dizzy
$uc = 'D:\Unity\_pawtools\uc.ps1'
& D:\Unity\_pawtools\playcaps.ps1 | Out-Null
& D:\Unity\_pawtools\seq.ps1 -steps "own:1,level:$level" -wait 4500 | Out-Null
$names = @()
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 'love'
& $uc script eval --file D:\Unity\_pawtools\react1.cs 2>&1 | Out-Null
Start-Sleep -Milliseconds 1800
foreach ($step in @(@('love', 700), @('no', 0), @('dizzy', 300))) {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $step[0]
    & $uc script eval --file D:\Unity\_pawtools\react1.cs 2>&1 | Select-Object -Last 1
    Start-Sleep -Milliseconds $step[1]
    $n = 'react_' + $step[0]
    & $uc capture game_view --result-only -- --source screen --width 720 --height 1280 --output-path "Screenshots/$n.png" | Out-Null
    & D:\Unity\_pawtools\cropsq.ps1 -name $n -w 420 | Out-Null
    $names += $n
}
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 'free'
& $uc script eval --file D:\Unity\_pawtools\react1.cs 2>&1 | Out-Null
# one strip of the three squares
Add-Type -AssemblyName System.Drawing
$dir = 'D:\Unity\Pawtchwork\Screenshots'
$bmp = New-Object System.Drawing.Bitmap 1260, 420
$g = [System.Drawing.Graphics]::FromImage($bmp); $i = 0
foreach ($n in $names) { $img = [System.Drawing.Image]::FromFile((Join-Path $dir ($n + '_sq_s.jpg'))); $g.DrawImage($img, $i * 420, 0, 420, 420); $img.Dispose(); $i++ }
$g.Dispose(); $bmp.Save((Join-Path $dir 'react_strip.jpg'), [System.Drawing.Imaging.ImageFormat]::Jpeg); $bmp.Dispose()
'strip done'
