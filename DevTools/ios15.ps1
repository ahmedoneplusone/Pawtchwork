# start the packing job in the background
Start-Process -FilePath powershell -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','D:\Unity\_pawtools\ios15_work.ps1' -WindowStyle Hidden
"packing started " + (Get-Date -Format 'HH:mm:ss')
