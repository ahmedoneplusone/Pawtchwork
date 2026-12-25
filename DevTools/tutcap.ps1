param([string]$lang = '', [string]$prefix = 'tut')
# level 1-1 coaching check: title card, the level tip in the HUD row, the note on the waiting cat, the note on the
# cat on the blanket, and the bulb note after it is turned
$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
function ui([string]$a) { Set-Content -Path "$t\arg.txt" -Value $a; & $uc script eval --file "$t\ui2.cs" 2>&1 | Select-Object -Last 1 }
function tut([string]$a) { Set-Content -Path "$t\arg.txt" -Value $a; & $uc script eval --file "$t\tut.cs" 2>&1 | Select-Object -Last 1 }
& "$t\playon.ps1" | Out-Null
if ($lang -ne '') { ui "lang:$lang" | Out-Null }
ui 'closeall' | Out-Null
ui 'level:0' | Out-Null
Start-Sleep -Milliseconds 1000
& "$t\shot.ps1" "${prefix}_0" | Out-Null
Start-Sleep -Milliseconds 2700
& "$t\shot.ps1" "${prefix}_1" | Out-Null
tut 'place'
Start-Sleep -Milliseconds 900
& "$t\shot.ps1" "${prefix}_2" | Out-Null
tut 'turn'
Start-Sleep -Milliseconds 1700
& "$t\shot.ps1" "${prefix}_3" | Out-Null
tut 'state'
if ($lang -ne '') { ui 'lang:en' | Out-Null }
"done"
