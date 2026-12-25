param([int]$idx = 31, [string]$prefix = 'fl', [int]$first = 2)
# play one level with the hint button: a few cats, look at a wish card, then the rest and the win sheet
$uc = 'D:\Unity\_pawtools\uc.ps1'
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $idx
& $uc script eval --file D:\Unity\_pawtools\start.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 3200
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $first
& $uc script eval --file D:\Unity\_pawtools\hints.cs 2>&1 | Select-Object -Last 12
Start-Sleep -Milliseconds 1500
& $uc script eval --file D:\Unity\_pawtools\wish.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 900
& D:\Unity\_pawtools\shot.ps1 ($prefix + '_a') | Out-Null
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 0
& $uc script eval --file D:\Unity\_pawtools\hints.cs 2>&1 | Select-Object -Last 12
Start-Sleep -Milliseconds 1200
& D:\Unity\_pawtools\shot.ps1 ($prefix + '_b') | Out-Null
Start-Sleep -Milliseconds 3200
& D:\Unity\_pawtools\shot.ps1 ($prefix + '_c') | Out-Null
& D:\Unity\_pawtools\small.ps1 -names ($prefix + '_a,' + $prefix + '_b,' + $prefix + '_c') -w 540
