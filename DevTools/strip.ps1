param([int]$n = 6, [int]$gap = 700, [string]$prefix = 'st', [string]$crop = '', [int]$cols = 3, [int]$w = 360, [string]$file = '')
# capture n frames of the game view, gap ms apart, and lay them out on one sheet.
# crop = "x,y,w,h" in source pixels (1080x1920) to look closely at one part. file = C# file to run before the first frame.
Add-Type -AssemblyName System.Drawing
$uc = 'D:\Unity\_pawtools\uc.ps1'
$dir = 'D:\Unity\Pawtchwork\Screenshots'
if ($file -ne '') { & $uc script eval --file ("D:\Unity\_pawtools\" + $file) 2>&1 | Select-Object -Last 2 }
$frames = @()
for ($i = 0; $i -lt $n; $i++) {
    $name = "{0}_{1}" -f $prefix, $i
    & $uc capture game_view --result-only -- --source screen --width 1080 --height 1920 --output-path "Screenshots/$name.png" | Out-Null
    $frames += (Join-Path $dir ($name + '.png'))
    if ($i -lt $n - 1 -and $gap -gt 0) { Start-Sleep -Milliseconds $gap }
}
$cx = 0; $cy = 0; $cw = 1080; $ch = 1920
if ($crop -ne '') { $p = $crop.Split(','); $cx = [int]$p[0]; $cy = [int]$p[1]; $cw = [int]$p[2]; $ch = [int]$p[3] }
$h = [int]($ch * $w / $cw)
$rows = [int][Math]::Ceiling($n / $cols)
$sheet = New-Object System.Drawing.Bitmap ($cols * $w + ($cols + 1) * 6), ($rows * $h + ($rows + 1) * 6)
$g = [System.Drawing.Graphics]::FromImage($sheet)
$g.Clear([System.Drawing.Color]::FromArgb(30, 30, 30))
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
for ($i = 0; $i -lt $frames.Count; $i++) {
    if (-not (Test-Path $frames[$i])) { continue }
    $img = [System.Drawing.Image]::FromFile($frames[$i])
    $dx = 6 + ($i % $cols) * ($w + 6); $dy = 6 + [int][Math]::Floor($i / $cols) * ($h + 6)
    $dst = New-Object System.Drawing.Rectangle $dx, $dy, $w, $h
    $src = New-Object System.Drawing.Rectangle $cx, $cy, $cw, $ch
    $g.DrawImage($img, $dst, $src, [System.Drawing.GraphicsUnit]::Pixel)
    $img.Dispose()
}
$g.Dispose()
$codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$ep = New-Object System.Drawing.Imaging.EncoderParameters 1
$ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 88L
$out = Join-Path $dir ($prefix + '_strip.jpg')
$sheet.Save($out, $codec, $ep); $sheet.Dispose()
"strip $out"
