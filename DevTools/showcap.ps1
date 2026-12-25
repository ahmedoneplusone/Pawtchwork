param([string]$name = 'show', [int]$wait = 5000, [string]$file = 'show.cs')
# play mode, the test quilt (show.cs), one capture of it (errors from show.cs are printed)
& D:\Unity\_pawtools\playcaps.ps1 | Out-Null
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 'own:1'
& D:\Unity\_pawtools\uc.ps1 script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds 3000
& D:\Unity\_pawtools\ev2.ps1 -file $file
Start-Sleep -Milliseconds $wait
& D:\Unity\_pawtools\shot.ps1 $name
