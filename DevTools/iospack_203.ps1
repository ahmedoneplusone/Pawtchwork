$log = 'D:\Unity\_pawtools\ios203_done.txt'
Set-Content -Path $log -Value 'packing'
$tgz = 'D:\Unity\_pawtools\meowsaic-ios-203.tgz'
Push-Location 'D:\Unity\Pawtchwork\Builds\iOS'
& tar -czf $tgz Pawtchwork
Pop-Location
Set-Content -Path $log -Value 'splitting'
$r = & 'D:\Unity\_pawtools\split.ps1' -src $tgz -outDir 'D:\Unity\_pawtools\ios_parts203' -chunkMB 12
Set-Content -Path $log -Value (@('done ' + (Get-Item $tgz).Length) + ($r | Select-Object -First 1))
