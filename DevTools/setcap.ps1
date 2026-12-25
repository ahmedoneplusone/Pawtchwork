# capture the settings card from the title screen
$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
function ui([string]$a) { Set-Content -Path "$t\arg.txt" -Value $a; & $uc script eval --file "$t\ui2.cs" 2>&1 | Select-Object -Last 1 }
& "$t\playon.ps1" | Out-Null
ui 'closeall' | Out-Null
ui 'title' | Out-Null
Start-Sleep -Milliseconds 1500
ui 'settings' | Out-Null
Start-Sleep -Milliseconds 1500
& "$t\shot.ps1" 'set_after' | Out-Null
ui 'closeall' | Out-Null
"done"
