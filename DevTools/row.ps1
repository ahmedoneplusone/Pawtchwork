param([string]$names, [string]$out, [int]$h = 900)
# screenshots side by side (names comma-separated, from Pawtchwork\Screenshots, without .png), each scaled to height $h
Add-Type -AssemblyName System.Drawing
$dir = 'D:\Unity\Pawtchwork\Screenshots'
$list = $names.Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' }
$imgs = @(); $w = 0; $gap = 14
foreach ($n in $list) { $im = [System.Drawing.Image]::FromFile((Join-Path $dir "$n.png")); $imgs += $im; $w += [int]($im.Width * $h / $im.Height) + $gap }
$w += $gap
$bmp = New-Object System.Drawing.Bitmap $w, ($h + 2 * $gap)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.Clear([System.Drawing.ColorTranslator]::FromHtml('#2B2233'))
$x = $gap
foreach ($im in $imgs) { $iw = [int]($im.Width * $h / $im.Height); $g.DrawImage($im, (New-Object System.Drawing.Rectangle $x, $gap, $iw, $h)); $x += $iw + $gap; $im.Dispose() }
$g.Dispose(); $bmp.Save((Join-Path $dir "$out.png"), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
"saved $out ($($list.Count) shots, ${w}x$($h + 2 * $gap))"
