param([string]$zip = 'src.zip')
# unpack a zip of C# files from _pawtools\in180 into the game's Scripts folder (Editor files: names starting with Paw go to Scripts\Editor)
$dir = 'D:\Unity\_pawtools\in180'
$tmp = Join-Path $dir ('x_' + [IO.Path]::GetFileNameWithoutExtension($zip))
Expand-Archive -Path (Join-Path $dir $zip) -DestinationPath $tmp -Force
$scripts = 'D:\Unity\Pawtchwork\Assets\Pawtchwork\Scripts'
Get-ChildItem $tmp -Filter *.cs | ForEach-Object {
    $dst = if ($_.Name -like 'Paw*') { Join-Path $scripts ('Editor\' + $_.Name) } else { Join-Path $scripts $_.Name }
    Copy-Item $_.FullName $dst -Force
    '  ' + $_.Name + ' ' + $_.Length
}
