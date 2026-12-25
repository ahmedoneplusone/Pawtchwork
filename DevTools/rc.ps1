param([string]$file = '')
# stop play mode, refresh + recompile, print errors (json summary), then optionally run a C# file
$uc = 'D:\Unity\_pawtools\uc.ps1'
& $uc editor.playmode stop 2>&1 | Out-Null
Start-Sleep -Milliseconds 1200
. $env:TEMP\paw-env.ps1
$r = unity recompile --project-path D:\Unity\Pawtchwork 2>&1
if ($LASTEXITCODE -ne 0 -and ($r | Out-String) -match '400') { Start-Sleep -Seconds 4; $r = unity recompile --project-path D:\Unity\Pawtchwork 2>&1 }
$r | Select-Object -Last 25
if ($file -ne '') { & $uc script eval --file ("D:\Unity\_pawtools\" + $file) 2>&1 | Select-Object -Last 40 }
