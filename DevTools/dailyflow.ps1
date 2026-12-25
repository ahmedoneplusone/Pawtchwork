$uc = 'D:\Unity\_pawtools\uc.ps1'
& $uc script eval --file D:\Unity\_pawtools\daily.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 4200
& D:\Unity\_pawtools\shot.ps1 dq_a | Out-Null
& $uc script eval --file D:\Unity\_pawtools\nohint.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 1200
& D:\Unity\_pawtools\shot.ps1 dq_b | Out-Null
Start-Sleep -Milliseconds 3600
& D:\Unity\_pawtools\shot.ps1 dq_c | Out-Null
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 'title'
& $uc script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Out-Null
Start-Sleep -Milliseconds 1500
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 'daily'
& $uc script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Out-Null
Start-Sleep -Milliseconds 1200
& D:\Unity\_pawtools\shot.ps1 dq_d | Out-Null
& D:\Unity\_pawtools\small.ps1 -names 'dq_a,dq_b,dq_c,dq_d' -w 540
