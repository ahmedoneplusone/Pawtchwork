$uc = 'D:\Unity\_pawtools\uc.ps1'
$shot = 'D:\Unity\_pawtools\shot.ps1'
& $uc script eval --file D:\Unity\_pawtools\gv.cs | Out-Null
& $uc editor set_auto_tick --enabled | Out-Null
& $uc editor.playmode start | Select-Object -Last 1
Start-Sleep -Seconds 7
& $shot 'rv_title'
& $uc script eval --file D:\Unity\_pawtools\sel.cs | Out-Null
Start-Sleep -Milliseconds 1800
& $shot 'rv_select'
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value '4'
& $uc script eval --file D:\Unity\_pawtools\start.cs | Out-Null
Start-Sleep -Milliseconds 3800
& $shot 'rv_play'
& $uc script eval --file D:\Unity\_pawtools\win.cs | Out-Null
Start-Sleep -Milliseconds 3200
& $shot 'rv_win'
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value '14'
& $uc script eval --file D:\Unity\_pawtools\start.cs | Out-Null
Start-Sleep -Milliseconds 3800
& $shot 'rv_play2'
& $uc script eval --file D:\Unity\_pawtools\settings.cs | Out-Null
Start-Sleep -Milliseconds 1500
& $shot 'rv_settings'
& $uc script eval --file D:\Unity\_pawtools\reset.cs | Select-Object -Last 1
& $uc editor.playmode stop | Select-Object -Last 1
