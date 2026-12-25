$desk = [Environment]::GetFolderPath('Desktop')
$dst = Join-Path $desk 'Meowsaic-1.7.0.ipa'
$parts = Get-ChildItem 'D:\Unity\_pawtools\ipa_pieces17' -Filter 'Meowsaic-1.7.0.ipa.part*' | Sort-Object Name
$o = [IO.File]::Create($dst)
try { foreach ($p in $parts) { $b = [IO.File]::ReadAllBytes($p.FullName); $o.Write($b, 0, $b.Length) } } finally { $o.Close() }
$f = Get-Item $dst
"ipa " + $f.FullName + " " + $f.Length + " sha256 " + (Get-FileHash -Algorithm SHA256 $dst).Hash.ToLower()
$a = Get-Item (Join-Path $desk 'Meowsaic-1.7.0.apk')
"apk " + $a.FullName + " " + $a.Length + " sha256 " + (Get-FileHash -Algorithm SHA256 $a.FullName).Hash.ToLower()
Get-ChildItem $desk -Filter 'Meowsaic*' | ForEach-Object { 'desktop: ' + $_.Name + ' ' + $_.Length }
