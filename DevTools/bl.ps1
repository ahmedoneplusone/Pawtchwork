param([string]$step = 'run', [string]$zip = '', [string]$script = 'scene.py', [int]$wait = 60, [string]$show = '')
# Blender helper. unzip: unpack _pawtools\blender\work\in\<zip> into work. run: start blender in the background on a
# script (log in work\log.txt) and wait up to $wait seconds. stat: show the end of the log. small: shrink an output picture.
$bl = 'D:\Unity\_pawtools\blender\blender-5.1.1-windows-x64\blender.exe'
$work = 'D:\Unity\_pawtools\blender\work'
New-Item -ItemType Directory -Force -Path "$work\out", "$work\in" | Out-Null
if ($step -eq 'unzip') {
    Expand-Archive -Path "$work\in\$zip" -DestinationPath $work -Force
    Get-ChildItem $work -File | ForEach-Object { $_.Name + ' ' + $_.Length }
}
elseif ($step -eq 'run') {
    Remove-Item "$work\log.txt" -ErrorAction SilentlyContinue
    Start-Process -FilePath $bl -ArgumentList '-b', '-P', "$work\$script", '--', $work -RedirectStandardOutput "$work\log.txt" -RedirectStandardError "$work\err.txt" -WindowStyle Hidden
    $t = 0
    while ($t -lt $wait) { Start-Sleep -Seconds 3; $t += 3; if ((Get-Content "$work\log.txt" -ErrorAction SilentlyContinue | Select-String -Pattern '^rendered|Traceback|Blender quit' -Quiet)) { break } }
    Get-Content "$work\log.txt" -Tail 12
    Get-Content "$work\err.txt" -Tail 12 -ErrorAction SilentlyContinue
}
elseif ($step -eq 'stat') {
    Get-Content "$work\log.txt" -Tail 12
    Get-Content "$work\err.txt" -Tail 12 -ErrorAction SilentlyContinue
}
elseif ($step -eq 'small') {
    Add-Type -AssemblyName System.Drawing
    $img = [System.Drawing.Image]::FromFile("$work\out\$show.png")
    $w = 760; $h = [int]($img.Height * $w / $img.Width)
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($img, 0, 0, $w, $h); $g.Dispose(); $img.Dispose()
    $bmp.Save("$work\out\${show}_s.jpg", [System.Drawing.Imaging.ImageFormat]::Jpeg); $bmp.Dispose()
    "small $work\out\${show}_s.jpg"
}
