# copy the baked floor-light stamps (Blender: work\out\light) into the game as Resources\Light\<name>.bytes + sizes.txt
$src = 'C:\Games\Unity\_pawtools\blender\work\out\light'
$dst = 'C:\Games\Unity\Pawtchwork\Assets\Pawtchwork\Resources\Light'
New-Item -ItemType Directory -Force -Path $dst | Out-Null
Get-ChildItem "$src\*.png" | ForEach-Object { Copy-Item $_.FullName "$dst\$($_.BaseName).bytes" -Force; $_.BaseName + ' ' + $_.Length }
Copy-Item "$src\sizes.txt" "$dst\sizes.txt" -Force
Get-Content "$dst\sizes.txt"
