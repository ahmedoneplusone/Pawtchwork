param([string]$step = 'start')
# download Blender 5.1.1 (portable zip, from blender.org) into _pawtools\blender, check it, unpack it
$dir = 'D:\Unity\_pawtools\blender'
$zip = Join-Path $dir 'blender-5.1.1-windows-x64.zip'
$url = 'https://download.blender.org/release/Blender5.1/blender-5.1.1-windows-x64.zip'
$sha = '307123caa3bad0c1d04ec373a2f22f622c403eecb34b9c646ede104906b04ced'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
if ($step -eq 'start') {
    $work = Join-Path $dir 'dl.ps1'
    @"
`$ProgressPreference = 'SilentlyContinue'
Set-Content -Path '$dir\dl.txt' -Value 'downloading'
try { Invoke-WebRequest -Uri '$url' -OutFile '$zip' -UseBasicParsing; Set-Content -Path '$dir\dl.txt' -Value 'downloaded' }
catch { Set-Content -Path '$dir\dl.txt' -Value ('failed ' + `$_.Exception.Message) }
"@ | Set-Content -Path $work
    Start-Process -FilePath powershell -ArgumentList '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $work -WindowStyle Hidden
    'download started'
}
elseif ($step -eq 'stat') {
    Get-Content (Join-Path $dir 'dl.txt') -ErrorAction SilentlyContinue
    if (Test-Path $zip) { 'bytes ' + (Get-Item $zip).Length + ' of 414370237' }
}
elseif ($step -eq 'unpack') {
    $h = (Get-FileHash -Algorithm SHA256 $zip).Hash.ToLower()
    if ($h -ne $sha) { 'CHECKSUM MISMATCH ' + $h; exit 1 }
    'checksum ok'
    Expand-Archive -Path $zip -DestinationPath $dir -Force
    $exe = Get-ChildItem $dir -Recurse -Filter blender.exe | Select-Object -First 1
    'exe ' + $exe.FullName
    & $exe.FullName --version | Select-Object -First 2
}
