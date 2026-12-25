param([string]$name = 'wide', [int]$w = 1800, [int]$h = 2000, [string]$file = 'lvl14.cs', [int]$wait = 4000)
# play mode at a given Game view size: set the size, load a level (file), capture at that size
& D:\Unity\_pawtools\playcaps.ps1 | Out-Null
Set-Content -Path D:\Unity\_pawtools\gvres.txt -Value "$w $h"
& D:\Unity\_pawtools\ev2.ps1 -file gvres.cs
Start-Sleep -Milliseconds 1500
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 'own:1'
& D:\Unity\_pawtools\uc.ps1 script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 2000
& D:\Unity\_pawtools\ev2.ps1 -file $file
Start-Sleep -Milliseconds $wait
$out = "D:\Unity\Pawtchwork\Screenshots\$name.png"
& D:\Unity\_pawtools\uc.ps1 capture game_view --result-only -- --source screen --width $w --height $h --output-path "Screenshots/$name.png" | Out-Null
if (Test-Path $out) { "saved $out" } else { "FAILED $name" }
