param([string[]]$names, [int]$x0 = 0, [int]$y0 = 0, [int]$w = 1080, [int]$h = 1920, [double]$s = 0.5, [int]$cols = 2, [string]$out = 'grid')
# the same rectangle cut out of several screenshots, side by side in one picture: Screenshots\<out>.jpg
Add-Type -AssemblyName System.Drawing
$tw = [int]($w * $s); $th = [int]($h * $s)
$rows = [int][Math]::Ceiling($names.Count / $cols)
$bmp = New-Object System.Drawing.Bitmap ($tw * $cols), ($th * $rows)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.Clear([System.Drawing.Color]::Black)
$src = New-Object System.Drawing.Rectangle $x0, $y0, $w, $h
for ($i = 0; $i -lt $names.Count; $i++) {
    $img = [System.Drawing.Image]::FromFile("D:\Unity\Pawtchwork\Screenshots\$($names[$i]).png")
    $dst = New-Object System.Drawing.Rectangle (($i % $cols) * $tw), ([int][Math]::Floor($i / $cols) * $th), $tw, $th
    $g.DrawImage($img, $dst, $src, [System.Drawing.GraphicsUnit]::Pixel)
    $img.Dispose()
}
$g.Dispose()
$bmp.Save("D:\Unity\Pawtchwork\Screenshots\$out.jpg", [System.Drawing.Imaging.ImageFormat]::Jpeg)
$bmp.Dispose()
"grid $out"
