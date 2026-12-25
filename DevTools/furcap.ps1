param([string]$tag = 'before', [string]$levels = '48,33', [int]$wait = 12000)
# enter play mode if needed, unlock the full game, then start each level and capture it as fur_<tag>_<idx>
$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
$done = "$t\furcap_done.txt"
Remove-Item $done -ErrorAction SilentlyContinue
$st = & $uc editor status 2>&1 | Out-String
if ($st -notmatch 'isPlaying:\s*true') {
    & $uc script eval --file "$t\gv.cs" | Out-Null
    & $uc editor set_auto_tick --enabled | Out-Null
    & $uc editor.playmode start | Out-Null
    Start-Sleep -Seconds 14
}
Set-Content "$t\arg.txt" 'own:1'
& $uc script eval --file "$t\ui2.cs" | Out-Null
foreach ($d in $levels.Split(',')) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds $wait
    & "$t\shot.ps1" ("fur_" + $tag + "_" + $d) | Out-Null
}
Set-Content $done 'done'
