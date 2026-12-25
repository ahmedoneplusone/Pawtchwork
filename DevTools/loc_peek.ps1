param([string]$pattern = '^(Daily Level|Your Cats|Your Cat|Next level)$')
# Prints the translations of the keys matching $pattern in every language (to match the register of new lines).
$loc = 'D:\Unity\Pawtchwork\Tools\Loc'
$utf8 = New-Object Text.UTF8Encoding $false
$k = @(ConvertFrom-Json ([IO.File]::ReadAllText((Join-Path $loc 'keys.json'), $utf8)) | ForEach-Object { $_ })
$idx = @(); for ($i = 0; $i -lt $k.Count; $i++) { if ($k[$i] -match $pattern) { $idx += $i } }
$idx = $idx | Select-Object -First 8
foreach ($i in $idx) { "== $($k[$i])" }
foreach ($c in 'es pt fr de it id ms tr pl ru vi zh-Hans zh-Hant ja ko ar ur hi bn th'.Split(' ')) {
    $l = [IO.File]::ReadAllText((Join-Path $loc "tr_$c.txt"), $utf8).Split("`n")
    "[$c] " + (($idx | ForEach-Object { $l[$_] }) -join ' | ')
}
