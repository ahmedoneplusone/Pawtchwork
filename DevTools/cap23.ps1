$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap23_done.txt" -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 9000
& "$t\shot.ps1" hugE1 | Out-Null
foreach ($d in 48,1080,1007,55,88,46,1041,1036,1116,43,54) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hugE_" + $d) | Out-Null
}
Set-Content "$t\cap23_done.txt" 'done'
