# join the IPA pieces on the Desktop, check it, and unpack the updated level tools into the project
$desk = [Environment]::GetFolderPath('Desktop')
$dst = Join-Path $desk 'Meowsaic-1.5.0.ipa'
$parts = Get-ChildItem 'D:\Unity\_pawtools\ipa_pieces15' -Filter 'Meowsaic-1.5.0.ipa.part*' | Sort-Object Name
$o = [IO.File]::Create($dst)
try { foreach ($p in $parts) { $b = [IO.File]::ReadAllBytes($p.FullName); $o.Write($b, 0, $b.Length) } } finally { $o.Close() }
$f = Get-Item $dst
"ipa " + $f.FullName + " " + $f.Length + " sha256 " + (Get-FileHash -Algorithm SHA256 $dst).Hash.ToLower()
$a = Get-Item (Join-Path $desk 'Meowsaic-1.5.0.apk')
"apk " + $a.FullName + " " + $a.Length + " sha256 " + (Get-FileHash -Algorithm SHA256 $a.FullName).Hash.ToLower()
Expand-Archive -Path 'D:\Unity\_pawtools\Meowsaic-LevelGen-1.5.zip' -DestinationPath 'D:\Unity\Pawtchwork\Tools\LevelGen' -Force
Get-ChildItem 'D:\Unity\Pawtchwork\Tools\LevelGen' | ForEach-Object { $_.Name + ' ' + $_.Length + ' ' + $_.LastWriteTime.ToString('MM-dd HH:mm') }
Get-ChildItem $desk -Filter 'Meowsaic*' | ForEach-Object { 'desktop: ' + $_.Name + ' ' + $_.Length }
