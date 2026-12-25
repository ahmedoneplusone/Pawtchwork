$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap22_done.txt" -ErrorAction SilentlyContinue
& "$t\showcap.ps1" -name hugD1 -wait 9000 -file hugshowA.cs | Out-Null
foreach ($d in 48,1080,1007,55,88,46,1041,1036,1116) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hugD_" + $d) | Out-Null
}
Set-Content "$t\cap22_done.txt" 'done'
