param([int]$level = 48, [int]$frames = 16, [string]$tag = 'after')
# a sharp still and a short slowed-down frame sequence of the fur, cropped around three cats
$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
$shots = 'D:\Unity\Pawtchwork\Screenshots'
$out = "$t\furclip_$tag"
$done = "$t\furclip_done.txt"
Remove-Item $done -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out | Remove-Item -Force
Add-Type -AssemblyName System.Drawing
function Crop($src, $dst, $x, $y, $w, $h) {
    $img = [Drawing.Image]::FromFile($src)
    $bmp = New-Object Drawing.Bitmap $w, $h
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.DrawImage($img, (New-Object Drawing.Rectangle 0, 0, $w, $h), (New-Object Drawing.Rectangle $x, $y, $w, $h), [Drawing.GraphicsUnit]::Pixel)
    $g.Dispose(); $img.Dispose()
    $bmp.Save($dst, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
Set-Content "$t\arg.txt" $level
& $uc script eval --file "$t\start2.cs" | Out-Null
Start-Sleep -Seconds 12
# sharp still at twice the phone resolution
& $uc capture game_view --result-only -- --source screen --width 2160 --height 3840 --output-path "Screenshots/fur_hi_$tag.png" | Out-Null
if (Test-Path "$shots\fur_hi_$tag.png") { Crop "$shots\fur_hi_$tag.png" "$out\hi_cats.png" 400 2000 1700 1300 }
# slowed-down sequence so the breeze is easy to see
& $uc script eval "UnityEngine.Time.timeScale = 0.3f; 0" | Out-Null
for ($i = 0; $i -lt $frames; $i++) {
    $n = "furclip_{0:d2}" -f $i
    & $uc capture game_view --result-only -- --source screen --width 1080 --height 1920 --output-path "Screenshots/$n.png" | Out-Null
    if (Test-Path "$shots\$n.png") { Crop "$shots\$n.png" ("$out\" + $n + ".png") 200 1000 860 620; Remove-Item "$shots\$n.png" }
}
& $uc script eval "UnityEngine.Time.timeScale = 1f; 0" | Out-Null
Set-Content $done 'done'
