param([string]$list)
# Says which of the given English lines (separated by |) are already translation keys.
$utf8 = New-Object Text.UTF8Encoding $false
$k = @(ConvertFrom-Json ([IO.File]::ReadAllText('D:\Unity\Pawtchwork\Tools\Loc\keys.json', $utf8)) | ForEach-Object { $_ })
foreach ($s in $list.Split('|')) { if ($k -contains $s) { "HAVE  $s" } else { "NEW   $s" } }
