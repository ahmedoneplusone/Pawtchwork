$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap16_done.txt" -ErrorAction SilentlyContinue
& $uc script eval --file "$t\gv.cs" | Out-Null
& $uc editor.playmode start | Out-Null
Start-Sleep -Seconds 12
& "$t\showcap.ps1" -name hugA8 -wait 9000 -file hugshowA.cs | Out-Null
& "$t\ev2.ps1" -file dyecheck.cs | Set-Content "$t\dyecheck.txt"
foreach ($d in 48,1041,1037,1080,1007,46,43) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hug8_" + $d) | Out-Null
}
Set-Content "$t\cap16_done.txt" 'done'
