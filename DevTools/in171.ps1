$tmp = 'D:\Unity\_pawtools\in171\x'
Expand-Archive -Path 'D:\Unity\_pawtools\in171\own17b.zip' -DestinationPath $tmp -Force
$p = 'D:\Unity\Pawtchwork'
$mu = "$p\Assets\Pawtchwork\Resources\Audio\Music"
foreach ($n in 'menu','morning','morning_2','afternoon','night','night_2') { Copy-Item "$tmp\$n.ogg" "$mu\$n.ogg" -Force }
New-Item -ItemType Directory -Force -Path "$p\Tools\OwnerMusic" | Out-Null
Copy-Item "$tmp\own_master.py" "$p\Tools\OwnerMusic\master.py" -Force
Get-ChildItem $mu -File | Where-Object { $_.Extension -ne '.meta' } | ForEach-Object { '  ' + $_.Name + ' ' + $_.Length }
