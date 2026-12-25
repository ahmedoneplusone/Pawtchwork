param([string]$src, [string]$dst, [int]$x, [int]$y, [int]$w, [int]$h, [int]$scale = 100)
# crop a screenshot (and optionally scale it, in percent) so a detail can be looked at without the whole frame
Add-Type -AssemblyName System.Drawing
$dir = 'D:\Unity\Pawtchwork\Screenshots'
$img = [System.Drawing.Image]::FromFile((Join-Path $dir "$src.png"))
$ow = [int]($w * $scale / 100); $oh = [int]($h * $scale / 100)
$bmp = New-Object System.Drawing.Bitmap $ow, $oh
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.DrawImage($img, (New-Object System.Drawing.Rectangle 0, 0, $ow, $oh), (New-Object System.Drawing.Rectangle $x, $y, $w, $h), [System.Drawing.GraphicsUnit]::Pixel)
$g.Dispose(); $img.Dispose()
$out = Join-Path $dir "$dst.png"
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
"saved $out"
