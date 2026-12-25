param([string]$setup = '', [string]$pose = 'pose:62:12.5:0:0:0', [string]$name = 'icon3d', [int]$wait = 6000, [int]$shots = 1, [int]$view = 640, [int]$big = 2)
# icon photo studio: optional setup (starts the special level), then pose the camera, capture the phone-shaped view
# at $big times 1080x1920 and cut the middle square out of it (<name>_sq.png full size, <name>_sq.jpg small)
Add-Type -AssemblyName System.Drawing
$uc = 'D:\Unity\_pawtools\uc.ps1'
$dir = 'D:\Unity\Pawtchwork\Screenshots'
$st = & $uc editor status 2>&1 | Out-String
if ($st -notmatch 'playMode:\s*playing') { & D:\Unity\_pawtools\playcaps.ps1 | Out-Null }
if ($setup -ne '') {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $setup
    & $uc script eval --file D:\Unity\_pawtools\icon.cs 2>&1 | Select-Object -Last 1
    Start-Sleep -Milliseconds $wait
}
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $pose
& $uc script eval --file D:\Unity\_pawtools\icon.cs 2>&1 | Select-Object -Last 1
for ($i = 1; $i -le $shots; $i++) {
    Start-Sleep -Milliseconds 1200
    $n = if ($shots -gt 1) { "$name$i" } else { $name }
    & $uc capture game_view --result-only -- --source screen --width (1080 * $big) --height (1920 * $big) --output-path "Screenshots/$n.png" | Out-Null
    $img = [System.Drawing.Image]::FromFile((Join-Path $dir "$n.png"))
    $s = $img.Width; $y0 = [int](($img.Height - $s) / 2)
    $sq = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($sq)
    $g.DrawImage($img, (New-Object System.Drawing.Rectangle 0, 0, $s, $s), (New-Object System.Drawing.Rectangle 0, $y0, $s, $s), [System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose(); $img.Dispose()
    $sq.Save((Join-Path $dir "${n}_sq.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $sm = New-Object System.Drawing.Bitmap $view, $view
    $g2 = [System.Drawing.Graphics]::FromImage($sm)
    $g2.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g2.DrawImage($sq, 0, 0, $view, $view); $g2.Dispose(); $sq.Dispose()
    $codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $ep = New-Object System.Drawing.Imaging.EncoderParameters 1
    $ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 90L
    $sm.Save((Join-Path $dir "${n}_sq.jpg"), $codec, $ep); $sm.Dispose()
    "saved ${n}_sq " + $s
}
