# open the Pawtchwork editor in the background and wait until it is ready
. $env:TEMP\paw-env.ps1
Start-Process -FilePath unity -ArgumentList 'open','D:\Unity\Pawtchwork','--non-interactive' -WindowStyle Hidden
unity status --until-ready --project-path D:\Unity\Pawtchwork --timeout 60 2>&1 | Select-Object -Last 4
