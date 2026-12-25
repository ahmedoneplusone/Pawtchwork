$t = 'D:\Unity\_pawtools'
$uc = "$t\uc.ps1"
Remove-Item "$t\cap24_done.txt" -ErrorAction SilentlyContinue
& "$t\ev2.ps1" -file hugshowA.cs | Out-Null
Start-Sleep -Milliseconds 9000
& "$t\shot.ps1" hugF1 | Out-Null
foreach ($d in 48,1080,1007,55,46,1041,1036,1116,33,35) {
    Set-Content "$t\arg.txt" $d
    & $uc script eval --file "$t\start2.cs" | Out-Null
    Start-Sleep -Milliseconds 13000
    & "$t\shot.ps1" ("hugF_" + $d) | Out-Null
}
Set-Content "$t\cap24_done.txt" 'done'
