param([string]$ver = '1.7.1', [string]$step = 'apk', [int]$wait = 0)
# release helpers for any version: apk (copy to Desktop + split), iospack (tar + split, background), iosstat, ipa (join pieces on Desktop)
$tools = 'D:\Unity\_pawtools'
$name = 'Nyatto'          # the game's name on the Desktop files (was Meowsaic up to 2.0.3); IPA pieces must be named $name-$ver.ipa.partNN
$tag = $ver -replace '\.', ''
$desk = [Environment]::GetFolderPath('Desktop')
if ($step -eq 'apk') {
    $src = 'D:\Unity\Pawtchwork\Builds\Android\Pawtchwork.apk'
    $dst = Join-Path $desk "$name-$ver.apk"
    Copy-Item $src $dst -Force
    "apk " + (Get-Item $src).Length + " built " + (Get-Item $src).LastWriteTime.ToString('MM-dd HH:mm:ss')
    "desktop " + $dst + " sha256 " + (Get-FileHash -Algorithm SHA256 $dst).Hash.ToLower()
    & "$tools\split.ps1" -src $src -outDir "$tools\apk_parts$tag" -chunkMB 12 | Select-Object -First 1
}
elseif ($step -eq 'iospack') {
    $work = "$tools\iospack_$tag.ps1"
    @"
`$log = '$tools\ios${tag}_done.txt'
Set-Content -Path `$log -Value 'packing'
`$tgz = '$tools\meowsaic-ios-$tag.tgz'
Push-Location 'D:\Unity\Pawtchwork\Builds\iOS'
& tar -czf `$tgz Pawtchwork
Pop-Location
Set-Content -Path `$log -Value 'splitting'
`$r = & '$tools\split.ps1' -src `$tgz -outDir '$tools\ios_parts$tag' -chunkMB 12
Set-Content -Path `$log -Value (@('done ' + (Get-Item `$tgz).Length) + (`$r | Select-Object -First 1))
"@ | Set-Content -Path $work
    Start-Process -FilePath powershell -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File',$work -WindowStyle Hidden
    "packing started"
    if ($wait -gt 0) { Start-Sleep -Seconds $wait }
    Get-Content "$tools\ios${tag}_done.txt" -ErrorAction SilentlyContinue
    "parts: " + (Get-ChildItem "$tools\ios_parts$tag" -ErrorAction SilentlyContinue | Measure-Object).Count
}
elseif ($step -eq 'iosstat') {
    Get-Content "$tools\ios${tag}_done.txt" -ErrorAction SilentlyContinue
    Get-ChildItem "$tools\ios_parts$tag" -ErrorAction SilentlyContinue | ForEach-Object { $_.Name + ' ' + $_.Length }
}
elseif ($step -eq 'ipa') {
    $dst = Join-Path $desk "$name-$ver.ipa"
    $parts = Get-ChildItem "$tools\ipa_pieces$tag" -Filter "$name-$ver.ipa.part*" | Sort-Object Name
    $o = [IO.File]::Create($dst)
    try { foreach ($p in $parts) { $b = [IO.File]::ReadAllBytes($p.FullName); $o.Write($b, 0, $b.Length) } } finally { $o.Close() }
    "ipa " + $dst + " " + (Get-Item $dst).Length + " sha256 " + (Get-FileHash -Algorithm SHA256 $dst).Hash.ToLower()
    Get-ChildItem $desk -Filter "$name*" | ForEach-Object { 'desktop: ' + $_.Name + ' ' + $_.Length }
}
