cd D:\Unity\Pawtchwork
(Get-Content ProjectSettings\ProjectSettings.asset)[276..284]
'--blender'
Get-ChildItem D:\Unity\_pawtools\blender | ForEach-Object { if($_.PSIsContainer){ $m=Get-ChildItem $_.FullName -Recurse -File -Force | Measure-Object Length -Sum; "[$($_.Name)] $($m.Count) $([math]::Round($m.Sum/1MB,1))MB" } else { "$($_.Name) $($_.Length)" } }
'--blender work'
Get-ChildItem D:\Unity\_pawtools\blender\work -Recurse -File -ErrorAction SilentlyContinue | Group-Object Extension | ForEach-Object { "$($_.Name) $($_.Count) $([math]::Round(($_.Group | Measure-Object Length -Sum).Sum/1MB,2))MB" }
'--secret scan of loose tools + own scripts'
$own=@(Get-ChildItem D:\Unity\_pawtools -File) + @(Get-ChildItem D:\Unity\_pawtools\blender\work,D:\Unity\_pawtools\campcode,D:\Unity\_pawtools\campcode2,D:\Unity\_pawtools\music,D:\Unity\_pawtools\snd -Recurse -File -ErrorAction SilentlyContinue)
$own | Where-Object { $_.Extension -in '.ps1','.cs','.txt','.json','.py','.log','.md','.cmd' } | Select-String -Pattern 'accessToken|token|password|secret|hf_[A-Za-z0-9]{20}|ghp_|api[_-]?key|Bearer' | ForEach-Object { "$($_.Path.Substring(18)):$($_.LineNumber) len=$($_.Line.Length)" } | Select-Object -First 40
'--git auth'
git config --global --get credential.helper; git config --system --get credential.helper
'END'
