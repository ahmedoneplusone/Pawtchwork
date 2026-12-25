$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap20_done.txt" -ErrorAction SilentlyContinue
& $uc script eval --file "$t\gv.cs" | Out-Null
& $uc editor.playmode start | Out-Null
Start-Sleep -Seconds 12
& "$t\showcap.ps1" -name hugC1 -wait 9000 -file hugshowA.cs | Out-Null
foreach ($d in 43,94,1016,54,1000,1107,1118,55,1007,1080,48) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hugC_" + $d) | Out-Null
}
Set-Content "$t\cap20_done.txt" 'done'
