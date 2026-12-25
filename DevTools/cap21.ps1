$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap21_done.txt" -ErrorAction SilentlyContinue
foreach ($d in 88,1036,1041,1116,46,56,1037,1078) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hugC_" + $d) | Out-Null
}
Set-Content "$t\cap21_done.txt" 'done'
