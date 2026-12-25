param([string]$langs = 'vi,th,ar')
# Nyatto rename check: play mode, title + journey map, then the map header in a few long languages; restores the language
$uc = 'D:\Unity\_pawtools\uc.ps1'
$shot = 'D:\Unity\_pawtools\shot.ps1'
function ui([string]$a) { Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $a; & $uc script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Select-Object -Last 1 }
function ev([string]$code) { Set-Content -Path D:\Unity\_pawtools\tour_ev.cs -Value $code; & $uc script eval --file D:\Unity\_pawtools\tour_ev.cs 2>&1 | Select-Object -Last 1 }
& $uc editor.playmode start 2>&1 | Out-Null
Start-Sleep -Seconds 12
$lang = (ev 'return Pawtchwork.Loc.Current.code;') -replace '^.*:\s*', ''
$lang = $lang.Trim()
"lang was '$lang'"
ui 'closeall' | Out-Null; ui 'title' | Out-Null; Start-Sleep -Milliseconds 2500; & $shot 'ny_title'
ui 'map' | Out-Null; Start-Sleep -Milliseconds 2600; & $shot 'ny_map'
foreach ($c in $langs.Split(',')) {
    ui "lang:$c" | Out-Null; ui 'title' | Out-Null; Start-Sleep -Milliseconds 1200
    ui 'map' | Out-Null; Start-Sleep -Milliseconds 2400; & $shot "ny_map_$c"
}
if ($lang -ne '') { ui "lang:$lang" } else { ui 'lang:en' }
ui 'title' | Out-Null
"done"
