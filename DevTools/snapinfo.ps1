$ErrorActionPreference='Continue'
cd D:\Unity\Pawtchwork
$n=(Get-Location).Path.Length+1
'--sizes'
foreach($d in 'Assets','Packages','ProjectSettings','Tools','Licenses','UserSettings','.utmp'){ $m=Get-ChildItem -LiteralPath $d -Recurse -File -Force | Measure-Object Length -Sum; "$d $($m.Count) files $([math]::Round($m.Sum/1MB,1)) MB" }
'--over 40MB'
$all=Get-ChildItem Assets,Packages,ProjectSettings,Tools,Licenses -Recurse -File -Force
$all | Where-Object Length -gt 40MB | ForEach-Object { "$([math]::Round($_.Length/1MB)) MB $($_.FullName.Substring($n))" }
'--changed after 5 Dec 19:10'
$c=$all | Where-Object LastWriteTime -gt ([datetime]'2026-12-05T19:10:00')
"$(@($c).Count)"; $c | Select-Object -Last 40 | ForEach-Object { "$($_.LastWriteTime.ToString('MM-dd HH:mm')) $($_.FullName.Substring($n))" }
'--sensitive names'
$all | Where-Object { $_.Name -match 'keystore|\.jks|\.p12|\.pem|mobileprovision|secret|credential|\.env|google-services' } | ForEach-Object { $_.FullName.Substring($n) }
'--sensitive text'
$all | Where-Object { $_.Extension -in '.cs','.json','.asset','.txt','.py','.xml','.ps1','.md' -and $_.Length -lt 3MB } | Select-String -Pattern 'accessToken|hf_[A-Za-z0-9]{20}|ghp_|github_pat_|keystorePass\s*=|keyaliasPass\s*=|AndroidKeystoreName:' | ForEach-Object { "$($_.Path.Substring($n)):$($_.LineNumber)" } | Select-Object -First 30
'--ignored'
git status --ignored --porcelain 2>$null | Where-Object { $_ -like '!!*' }
'--gitlog all'
git log --all --oneline --decorate 2>$null
git remote -v
git --version
'--project version'
Get-Content ProjectSettings\ProjectVersion.txt
Get-Content Packages\manifest.json
'--embedded nested git'
Get-ChildItem Assets,Packages,Tools -Recurse -Force -Directory -Filter .git | ForEach-Object FullName
'--pawtools dirs'
Get-ChildItem D:\Unity\_pawtools -Directory | ForEach-Object { $m=Get-ChildItem $_.FullName -Recurse -File -Force | Measure-Object Length -Sum; "$($_.Name) $($m.Count) $([math]::Round($m.Sum/1MB,1))MB" }
'--pawtools loose'
Get-ChildItem D:\Unity\_pawtools -File | Group-Object Extension | ForEach-Object { "$($_.Name) $($_.Count) $([math]::Round(($_.Group | Measure-Object Length -Sum).Sum/1MB,2))MB" }
'--unused'
$m=Get-ChildItem D:\Unity\Pawtchwork_unused -Recurse -File | Measure-Object Length -Sum; "$($m.Count) $([math]::Round($m.Sum/1MB,1))MB"
'--procs'
Get-Process Unity,git -ErrorAction SilentlyContinue | ForEach-Object { "$($_.Id) $($_.ProcessName) $($_.StartTime) $($_.MainWindowTitle)" }
'END'
