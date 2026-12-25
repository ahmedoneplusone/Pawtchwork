$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap11_done.txt" -ErrorAction SilentlyContinue
& $uc script eval --file "$t\gv.cs" | Out-Null
& $uc editor.playmode start | Out-Null
Start-Sleep -Seconds 12
& "$t\showcap.ps1" -name hugA3 -wait 9000 -file hugshowA.cs | Out-Null
foreach ($d in 48,1041,1037,43,46,54,55,56,1007,1078,1080) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hug3_" + $d) | Out-Null
}
Set-Content "$t\cap11_done.txt" 'done'
