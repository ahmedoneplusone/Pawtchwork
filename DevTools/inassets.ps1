param([string]$zip = 'assets.zip')
# unpack a zip from _pawtools\in180: .ogg files go to Resources\Audio\Cat, .hlsl/.shader files to Resources\Shaders
$dir = 'D:\Unity\_pawtools\in180'
$tmp = Join-Path $dir ('x_' + [IO.Path]::GetFileNameWithoutExtension($zip))
Expand-Archive -Path (Join-Path $dir $zip) -DestinationPath $tmp -Force
$res = 'D:\Unity\Pawtchwork\Assets\Pawtchwork\Resources'
Get-ChildItem $tmp -File | ForEach-Object {
    $dst = $null
    if ($_.Extension -eq '.ogg') { $dst = Join-Path $res ('Audio\Cat\' + $_.Name) }
    elseif ($_.Extension -eq '.hlsl' -or $_.Extension -eq '.shader') { $dst = Join-Path $res ('Shaders\' + $_.Name) }
    if ($dst) { Copy-Item $_.FullName $dst -Force; '  ' + $_.Name + ' ' + $_.Length }
}
