$uc = 'D:\Unity\_pawtools\uc.ps1'
$shot = 'D:\Unity\_pawtools\shot.ps1'
& $uc script eval --file D:\Unity\_pawtools\gv.cs | Out-Null
& $uc editor set_auto_tick --enabled | Out-Null
& $uc editor.playmode start | Select-Object -Last 1
Start-Sleep -Seconds 7
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value '4'
& $uc script eval --file D:\Unity\_pawtools\start.cs | Out-Null
Start-Sleep -Milliseconds 3500
& $uc script eval --file D:\Unity\_pawtools\win.cs | Out-Null
Start-Sleep -Milliseconds 3000
& $shot 'b1_win'
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value '27'
& $uc script eval --file D:\Unity\_pawtools\start.cs | Out-Null
Start-Sleep -Milliseconds 4000
& $uc script eval --file D:\Unity\_pawtools\wish.cs | Select-Object -Last 1
Start-Sleep -Milliseconds 1200
& $shot 'b1_wish'
& $uc editor.playmode stop | Select-Object -Last 1
