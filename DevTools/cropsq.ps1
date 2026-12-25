param([string]$name, [int]$w = 640)
# cut the centred square out of a portrait capture: <name>_sq.png (full size) and <name>_sq_s.jpg (small)
Add-Type -AssemblyName System.Drawing
$dir = 'D:\Unity\Pawtchwork\Screenshots'
$img = [System.Drawing.Image]::FromFile((Join-Path $dir ($name + '.png')))
$s = $img.Width; $y = [int](($img.Height - $s) / 2)
$bmp = New-Object System.Drawing.Bitmap $s, $s
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.DrawImage($img, (New-Object System.Drawing.Rectangle 0, 0, $s, $s), (New-Object System.Drawing.Rectangle 0, $y, $s, $s), [System.Drawing.GraphicsUnit]::Pixel)
$g.Dispose(); $img.Dispose()
$bmp.Save((Join-Path $dir ($name + '_sq.png')), [System.Drawing.Imaging.ImageFormat]::Png)
$sm = New-Object System.Drawing.Bitmap $w, $w
$g2 = [System.Drawing.Graphics]::FromImage($sm)
$g2.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g2.DrawImage($bmp, 0, 0, $w, $w); $g2.Dispose(); $bmp.Dispose()
$codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$ep = New-Object System.Drawing.Imaging.EncoderParameters 1
$ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 88L
$sm.Save((Join-Path $dir ($name + '_sq_s.jpg')), $codec, $ep); $sm.Dispose()
"square $name $s"
