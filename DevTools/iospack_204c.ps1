$log = 'D:\Unity\_pawtools\ios204c_done.txt'
Set-Content -Path $log -Value 'packing'
$tgz = 'D:\Unity\_pawtools\meowsaic-ios-204c.tgz'
Push-Location 'D:\Unity\Pawtchwork\Builds\iOS'
& tar -czf $tgz Pawtchwork
Pop-Location
Set-Content -Path $log -Value 'splitting'
$r = & 'D:\Unity\_pawtools\split.ps1' -src $tgz -outDir 'D:\Unity\_pawtools\ios_parts204c' -chunkMB 12
Set-Content -Path $log -Value (@('done ' + (Get-Item $tgz).Length) + ($r | Select-Object -First 1))
