$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap18_done.txt" -ErrorAction SilentlyContinue
& $uc script eval --file "$t\gv.cs" | Out-Null
& $uc editor.playmode start | Out-Null
Start-Sleep -Seconds 12
& "$t\showcap.ps1" -name hugA10 -wait 9000 -file hugshowA.cs | Out-Null
foreach ($d in 48,1037,1041,1080,1007,46,43,54,56) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hug10_" + $d) | Out-Null
}
Set-Content "$t\cap18_done.txt" 'done'
