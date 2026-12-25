param([int]$level = 0, [string]$prefix = 'tip', [string]$waits = '1800,4200')
# start a level in play mode and capture it at the given delays (ms after the level starts, cumulative)
$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
function ui([string]$a) { Set-Content -Path "$t\arg.txt" -Value $a; & $uc script eval --file "$t\ui2.cs" 2>&1 | Select-Object -Last 1 }
$st = (& $uc editor.status 2>&1 | Out-String)
if ($st -notmatch '"isPlaying":\s*true' -and $st -notmatch 'isPlaying\s*[:=]\s*True') {
    & $uc editor.playmode start 2>&1 | Out-Null
    Start-Sleep -Seconds 12
}
ui 'closeall' | Out-Null
ui "level:$level" | Out-Null
$i = 0
foreach ($w in $waits.Split(',')) {
    Start-Sleep -Milliseconds ([int]$w)
    & "$t\shot.ps1" ("{0}_{1}" -f $prefix, $i) | Out-Null
    $i++
}
"done $i shots"
