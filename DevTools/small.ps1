param([string]$names, [int]$w = 540)
# shrink captures to small JPEGs for a quick look: names are comma separated, without extension
Add-Type -AssemblyName System.Drawing
$dir = 'D:\Unity\Pawtchwork\Screenshots'
foreach ($n in $names.Split(',')) {
    $src = Join-Path $dir ($n + '.png')
    if (-not (Test-Path $src)) { "missing $n"; continue }
    $img = [System.Drawing.Image]::FromFile($src)
    $h = [int]($img.Height * $w / $img.Width)
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($img, 0, 0, $w, $h)
    $g.Dispose(); $img.Dispose()
    $codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $ep = New-Object System.Drawing.Imaging.EncoderParameters 1
    $ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 88L
    $out = Join-Path $dir ($n + '_s.jpg')
    $bmp.Save($out, $codec, $ep); $bmp.Dispose()
    "small $out"
}
