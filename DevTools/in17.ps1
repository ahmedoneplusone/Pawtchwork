# unpack the 1.7 package and put each file in its place in the project
$zip = 'D:\Unity\_pawtools\in17\Meowsaic-1.7-pending.zip'
$tmp = 'D:\Unity\_pawtools\in17\x'
Expand-Archive -Path $zip -DestinationPath $tmp -Force
$p = 'D:\Unity\Pawtchwork'
$au = "$p\Assets\Pawtchwork\Resources\Audio"
"before:"; Get-ChildItem "$au\Music","$au\Jingle" -File | Where-Object { $_.Extension -ne '.meta' } | ForEach-Object { '  ' + $_.Directory.Name + '\' + $_.Name + ' ' + $_.Length }
foreach ($n in 'menu','morning','afternoon','night','clear') { Copy-Item "$tmp\Music\$n.ogg" "$au\Music\$n.ogg" -Force }
Copy-Item "$tmp\Music\clear_01.ogg" "$au\Jingle\clear_01.ogg" -Force
Copy-Item "$tmp\Scripts\LocData.cs" "$p\Assets\Pawtchwork\Scripts\LocData.cs" -Force
Copy-Item "$tmp\Tools\*" "$p\Tools" -Recurse -Force
Copy-Item "$tmp\README.txt" "$p\Tools\CatMusic\README.txt" -Force
"after:"; Get-ChildItem "$au\Music","$au\Jingle" -File | Where-Object { $_.Extension -ne '.meta' } | ForEach-Object { '  ' + $_.Directory.Name + '\' + $_.Name + ' ' + $_.Length }
(Get-Item "$p\Assets\Pawtchwork\Scripts\LocData.cs").Length
Get-ChildItem $p -Filter 'CREDITS*' | ForEach-Object { $_.Name + ' ' + $_.Length }
