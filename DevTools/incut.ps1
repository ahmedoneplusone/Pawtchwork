param([string]$zip = 'cut.zip')
# unpack painted pictures (png) from _pawtools\in180 into Resources\Cut
$dir = 'D:\Unity\_pawtools\in180'
$tmp = Join-Path $dir ('x_' + [IO.Path]::GetFileNameWithoutExtension($zip))
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
Expand-Archive -Path (Join-Path $dir $zip) -DestinationPath $tmp -Force
$dst = 'D:\Unity\Pawtchwork\Assets\Pawtchwork\Resources\Cut'
New-Item -ItemType Directory -Force -Path $dst | Out-Null
$n = 0
Get-ChildItem $tmp -Recurse -Filter *.png | ForEach-Object { Copy-Item $_.FullName (Join-Path $dst $_.Name) -Force; $n++ }
"copied $n pictures"
