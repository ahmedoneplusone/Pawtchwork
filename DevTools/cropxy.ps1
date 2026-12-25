param([string]$name, [double]$x0 = 0, [double]$x1 = 1, [double]$y0 = 0, [double]$y1 = 1, [int]$w = 900)
# cut a rectangle (fractions of the screenshot) out of Screenshots\<name>.png and save <name>_z.jpg at width w
Add-Type -AssemblyName System.Drawing
$src = "D:\Unity\Pawtchwork\Screenshots\$name.png"
$img = [System.Drawing.Image]::FromFile($src)
$rx = [int]($img.Width * $x0); $ry = [int]($img.Height * $y0)
$rw = [int]($img.Width * ($x1 - $x0)); $rh = [int]($img.Height * ($y1 - $y0))
$h = [int]($rh * $w / $rw)
$bmp = New-Object System.Drawing.Bitmap $w, $h
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.DrawImage($img, (New-Object System.Drawing.Rectangle 0, 0, $w, $h), (New-Object System.Drawing.Rectangle $rx, $ry, $rw, $rh), [System.Drawing.GraphicsUnit]::Pixel)
$g.Dispose(); $img.Dispose()
$out = "D:\Unity\Pawtchwork\Screenshots\${name}_z.jpg"
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Jpeg); $bmp.Dispose()
"zoom $out"
