$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap19_done.txt" -ErrorAction SilentlyContinue
& $uc script eval --file "$t\gv.cs" | Out-Null
& $uc editor.playmode start | Out-Null
Start-Sleep -Seconds 12
& "$t\showcap.ps1" -name hugB1 -wait 9000 -file hugshowA.cs | Out-Null
foreach ($d in 43,55,88,94,1007,1016,54,1000,1036,1041,1080,1107,1116,1118,46,48,56,1037,1078) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hugB_" + $d) | Out-Null
}
Set-Content "$t\cap19_done.txt" 'done'
