# enter play mode if needed (game view set up, editor kept ticking while unfocused), with the full game unlocked
$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
$st = & $uc editor status 2>&1 | Out-String
if ($st -notmatch 'isPlaying:\s*true') {
    & $uc script eval --file "$t\gv.cs" | Out-Null
    & $uc editor set_auto_tick --enabled | Out-Null
    & $uc editor.playmode start | Out-Null
    Start-Sleep -Seconds 14
}
Set-Content "$t\arg.txt" 'own:1'
& $uc script eval --file "$t\ui2.cs" | Out-Null
"playing"
