param([string]$dir = 'C:\Games\Unity\Pawtchwork\Screenshots\bake', [string]$out = 'C:\Games\Unity\Pawtchwork\Screenshots\bake_sheet.png', [int]$cols = 5, [int]$cell = 200, [string]$bg = '#FFE3C7')
# contact sheet of baked faces (face_*.png, in number order) on a coloured background, to judge them together
Add-Type -AssemblyName System.Drawing
$files = Get-ChildItem $dir -Filter 'face_*.png' | Sort-Object { [int]($_.BaseName -replace 'face_', '') }
$rows = [Math]::Ceiling($files.Count / $cols)
$bmp = New-Object System.Drawing.Bitmap ($cols * $cell), ($rows * $cell)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.Clear([System.Drawing.ColorTranslator]::FromHtml($bg))
$i = 0
foreach ($f in $files) {
    $img = [System.Drawing.Image]::FromFile($f.FullName)
    $x = ($i % $cols) * $cell; $y = [Math]::Floor($i / $cols) * $cell
    $g.DrawImage($img, (New-Object System.Drawing.Rectangle ($x + 8), ($y + 8), ($cell - 16), ($cell - 16)))
    $img.Dispose(); $i++
}
$g.Dispose(); $bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
"saved $out ($i faces)"
