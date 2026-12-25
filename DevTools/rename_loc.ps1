# Renames the journey-map header "Your Meowsaic" to "Your Journey" in every language:
# Tools/Loc/keys.json, Tools/Loc/tr_<code>.txt (line 19) and the generated Assets/Pawtchwork/Scripts/LocData.cs
# (same strings gen_locdata.py would write). Keeps each file's BOM and line endings.
$ErrorActionPreference = 'Stop'
$proj = 'D:\Unity\Pawtchwork'
$loc = Join-Path $proj 'Tools\Loc'
$cs = Join-Path $proj 'Assets\Pawtchwork\Scripts\LocData.cs'
$utf8 = New-Object Text.UTF8Encoding $false
$utf8bom = New-Object Text.UTF8Encoding $true
$new = [IO.File]::ReadAllText('D:\Unity\_pawtools\rename_loc.json', $utf8) | ConvertFrom-Json
$codes = 'es pt fr de it id ms tr pl ru vi zh-Hans zh-Hant ja ko ar ur hi bn th'.Split(' ')
$oldKey = 'Your Meowsaic'; $newKey = $new.en
$out = New-Object System.Text.StringBuilder

# keys.json
$kp = Join-Path $loc 'keys.json'
$kt = [IO.File]::ReadAllText($kp, $utf8)
$n = ([regex]::Matches($kt, [regex]::Escape('"' + $oldKey + '"'))).Count
if ($n -ne 1) { throw "keys.json: expected 1 '$oldKey', found $n" }
[IO.File]::WriteAllText($kp, $kt.Replace('"' + $oldKey + '"', '"' + $newKey + '"'), $utf8)
[void]$out.AppendLine("keys.json: $oldKey -> $newKey")

# tr files, remembering old -> new for LocData.cs
$map = [ordered]@{}
$map['"' + $oldKey + '",'] = '"' + $newKey + '",'
foreach ($c in $codes) {
    $p = Join-Path $loc "tr_$c.txt"
    $t = [IO.File]::ReadAllText($p, $utf8)
    $nl = if ($t.Contains("`r`n")) { "`r`n" } else { "`n" }
    $lines = $t -split [regex]::Escape($nl)
    $old = $lines[18]
    if ($old -notmatch 'Meowsaic') { throw "tr_${c}: line 19 is '$old'" }
    $nv = $new.$c
    if ([string]::IsNullOrWhiteSpace($nv)) { throw "no new text for $c" }
    $lines[18] = $nv
    [IO.File]::WriteAllText($p, ($lines -join $nl), $utf8)
    $ok = '"' + $old + '",'; $nk = '"' + $nv + '",'
    if ($map.Contains($ok)) { if ($map[$ok] -ne $nk) { throw "conflict for $old" } } else { $map[$ok] = $nk }
    [void]$out.AppendLine("tr_${c}: $old -> $nv")
}

# LocData.cs
$bytes = [IO.File]::ReadAllBytes($cs)
$hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
$t = [IO.File]::ReadAllText($cs, $utf8)
$total = 0
foreach ($k in $map.Keys) {
    $cnt = ([regex]::Matches($t, [regex]::Escape($k))).Count
    if ($cnt -lt 1) { throw "LocData.cs: '$k' not found" }
    $t = $t.Replace($k, $map[$k]); $total += $cnt
}
if ($t.Contains('Meowsaic')) { throw 'LocData.cs still has Meowsaic' }
[IO.File]::WriteAllText($cs, $t, $(if ($hasBom) { $utf8bom } else { $utf8 }))
[void]$out.AppendLine("LocData.cs: $total strings replaced, bom=$hasBom")
[IO.File]::WriteAllText('D:\Unity\_pawtools\rename_loc_log.txt', $out.ToString(), $utf8)
"done: $total"
