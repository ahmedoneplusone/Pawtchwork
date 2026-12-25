$desk = [Environment]::GetFolderPath('Desktop')
$dst = Join-Path $desk 'Meowsaic-1.7.0.ipa'
$want = 'b16904c346f3d975adca6c843e55f8b25acec38a6f2e88fb0b3254b30859572f'
$t = 0
while ($t -lt 50) {
    try { $h = (Get-FileHash -Algorithm SHA256 $dst -ErrorAction Stop).Hash.ToLower(); break } catch { Start-Sleep -Seconds 5; $t += 5; $h = $null }
}
$f = Get-Item $dst
"ipa on desktop: " + $f.Length + " bytes, hash " + $h + ", matches: " + ($h -eq $want)
if ($h -and $h -ne $want) {
    # an incomplete or different copy: write ours beside it under a clear name rather than overwrite a file someone else is using
    $alt = Join-Path $desk 'Meowsaic-1.7.0-iphone.ipa'
    $parts = Get-ChildItem 'D:\Unity\_pawtools\ipa_pieces17' -Filter 'Meowsaic-1.7.0.ipa.part*' | Sort-Object Name
    $o = [IO.File]::Create($alt)
    try { foreach ($p in $parts) { $b = [IO.File]::ReadAllBytes($p.FullName); $o.Write($b, 0, $b.Length) } } finally { $o.Close() }
    "wrote " + $alt + " " + (Get-Item $alt).Length + " " + (Get-FileHash -Algorithm SHA256 $alt).Hash.ToLower()
}
Get-ChildItem $desk -Filter 'Meowsaic*' | ForEach-Object { 'desktop: ' + $_.Name + ' ' + $_.Length }
