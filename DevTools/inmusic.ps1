param([string]$zip = 'music.zip')
# unpack music (ogg) from _pawtools\in180 into Resources\Audio\Music
$dir = 'D:\Unity\_pawtools\in180'
$tmp = Join-Path $dir ('x_' + [IO.Path]::GetFileNameWithoutExtension($zip))
if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
Expand-Archive -Path (Join-Path $dir $zip) -DestinationPath $tmp -Force
$dst = 'D:\Unity\Pawtchwork\Assets\Pawtchwork\Resources\Audio\Music'
Get-ChildItem $tmp -Filter *.ogg | ForEach-Object { Copy-Item $_.FullName (Join-Path $dst $_.Name) -Force; '  ' + $_.Name + ' ' + $_.Length }
