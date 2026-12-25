param([string]$hero = '1,Teddy,10,I3,1,0', [string]$cam = '66,24,2.5,0.1,-0.1', [string]$name = 'cut_a', [int]$size = 1440, [int]$settle = 5000)
# like icon.ps1, but saves the hero cut out of the scene: <name>_k.png (on black) and <name>_w.png (on white)
$uc = 'D:\Unity\_pawtools\uc.ps1'
& D:\Unity\_pawtools\playcaps.ps1 | Out-Null
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $hero
& $uc script eval --file D:\Unity\_pawtools\icon1.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 4500
Set-Content -Path D:\Unity\_pawtools\arg2.txt -Value $cam
& $uc script eval --file D:\Unity\_pawtools\icon2.cs 2>&1 | Out-Null
Start-Sleep -Milliseconds $settle
& $uc script eval --file D:\Unity\_pawtools\icon2.cs 2>&1 | Out-Null
Start-Sleep -Milliseconds 400
$h = [int]($size * 16 / 9)
foreach ($c in @(@('black', 'k'), @('white', 'w'))) {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $c[0]
    & $uc script eval --file D:\Unity\_pawtools\icon3.cs 2>&1 | Select-Object -Last 1
    Start-Sleep -Milliseconds 500
    & $uc capture game_view --result-only -- --source screen --width $size --height $h --output-path ("Screenshots/{0}_{1}.png" -f $name, $c[1]) | Out-Null
}
# leave play mode so the frozen, emptied scene is thrown away
& $uc editor.playmode stop 2>&1 | Out-Null
Get-ChildItem D:\Unity\Pawtchwork\Screenshots -Filter ($name + '_?.png') | ForEach-Object { $_.Name + ' ' + $_.Length }
