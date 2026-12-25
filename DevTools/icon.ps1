param([string]$hero = '0,Rock,0', [string]$cam = '62,26,2.9,0,0.05', [string]$name = 'icon_a', [int]$size = 1536, [int]$settle = 6000)
# render an icon candidate with the real game: start a one-hero quilt, set the hero down, aim the camera, capture a square
$uc = 'D:\Unity\_pawtools\uc.ps1'
& D:\Unity\_pawtools\playcaps.ps1 | Out-Null
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $hero
& $uc script eval --file D:\Unity\_pawtools\icon1.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 4500
Set-Content -Path D:\Unity\_pawtools\arg2.txt -Value $cam
& $uc script eval --file D:\Unity\_pawtools\icon2.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds $settle
& $uc script eval --file D:\Unity\_pawtools\icon2.cs 2>&1 | Out-Null
Start-Sleep -Milliseconds 400
$h = [int]($size * 16 / 9)
& $uc capture game_view --result-only -- --source screen --width $size --height $h --output-path "Screenshots/$name.png" | Out-Null
& D:\Unity\_pawtools\cropsq.ps1 -name $name -w 640
