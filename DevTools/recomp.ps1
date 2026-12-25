# stop play mode if needed, then recompile and print any errors
$uc = 'D:\Unity\_pawtools\uc.ps1'
& $uc editor.playmode stop 2>&1 | Out-Null
Start-Sleep -Milliseconds 1500
. $env:TEMP\paw-env.ps1
$r = unity recompile --project-path D:\Unity\Pawtchwork 2>&1
if ($LASTEXITCODE -ne 0 -and ($r | Out-String) -match '400') { Start-Sleep -Seconds 4; $r = unity recompile --project-path D:\Unity\Pawtchwork 2>&1 }
$r | Select-Object -Last 25
