param([string]$place, [string]$names)
# copy Blender prop pictures (work\out\<place>) into Resources\Env\<place> and merge their lines into its sizes.txt
$src = "C:\Games\Unity\_pawtools\blender\work\out\$place"
$dst = "C:\Games\Unity\Pawtchwork\Assets\Pawtchwork\Resources\Env\$place"
New-Item -ItemType Directory -Force -Path $dst | Out-Null
$want = $names.Split(',')
$new = @{}
foreach ($line in Get-Content "$src\sizes.txt") { $p = $line.Trim().Split(' '); if ($p.Length -ge 2 -and $want -contains $p[0]) { $new[$p[0]] = $line.Trim() } }
$lines = @()
if (Test-Path "$dst\sizes.txt") { foreach ($line in Get-Content "$dst\sizes.txt") { $t = $line.Trim(); $p = $t.Split(' '); if ($p.Length -ge 2 -and -not $new.ContainsKey($p[0])) { $lines += $t } } }
$lines += $new.Values
Set-Content -Path "$dst\sizes.txt" -Value $lines -Encoding ASCII
foreach ($n in $want) { if (Test-Path "$src\$n.png") { Copy-Item "$src\$n.png" "$dst\$n.png" -Force; "copied $place/$n" } else { "MISSING $place/$n" } }
