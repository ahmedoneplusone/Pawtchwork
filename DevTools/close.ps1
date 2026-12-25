# close the Pawtchwork editor (only that one) and show which editors are still open
. $env:TEMP\paw-env.ps1
unity close D:\Unity\Pawtchwork 2>&1 | Select-Object -Last 4
Start-Sleep -Seconds 6
unity status 2>&1 | Select-Object -Last 14
