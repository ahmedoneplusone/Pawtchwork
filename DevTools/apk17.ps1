$src = 'D:\Unity\Pawtchwork\Builds\Android\Pawtchwork.apk'
$desk = [Environment]::GetFolderPath('Desktop')
$dst = Join-Path $desk 'Meowsaic-1.7.0.apk'
Copy-Item $src $dst -Force
$a = Get-Item $src; $b = Get-Item $dst
"apk " + $a.Length + " bytes, built " + $a.LastWriteTime.ToString('MM-dd HH:mm:ss')
"desktop copy " + $b.FullName + " " + $b.Length + " sha256 " + (Get-FileHash -Algorithm SHA256 $dst).Hash.ToLower()
& D:\Unity\_pawtools\split.ps1 -src $src -outDir D:\Unity\_pawtools\apk_parts17 -chunkMB 12
