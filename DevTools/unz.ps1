param([string]$zip, [string]$dest = "D:\Unity\Pawtchwork\Assets\Pawtchwork\Scripts")
Expand-Archive -Path $zip -DestinationPath $dest -Force
Get-ChildItem $dest -Filter "Loc*.cs" | Select-Object Name, Length
Get-ChildItem $dest -Filter "LevelData*.cs" | Select-Object Name, Length
