# pack the Xcode export and cut it into 12 MB pieces for the cloud session (runs in the background)
$log = 'D:\Unity\_pawtools\ios15_done.txt'
Set-Content -Path $log -Value 'packing'
$tgz = 'D:\Unity\_pawtools\meowsaic-ios-15.tgz'
Push-Location 'D:\Unity\Pawtchwork\Builds\iOS'
& tar -czf $tgz Pawtchwork
$code = $LASTEXITCODE
Pop-Location
if ($code -ne 0 -or -not (Test-Path $tgz)) { Set-Content -Path $log -Value ("tar failed " + $code); exit 1 }
Set-Content -Path $log -Value 'splitting'
$r = & D:\Unity\_pawtools\split.ps1 -src $tgz -outDir D:\Unity\_pawtools\ios_parts15 -chunkMB 12
Set-Content -Path $log -Value (@('done ' + (Get-Item $tgz).Length) + ($r | Select-Object -First 1))
