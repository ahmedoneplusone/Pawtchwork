param([string]$pattern)
# Lists the translation keys that match a regular expression.
$utf8 = New-Object Text.UTF8Encoding $false
$k = @(ConvertFrom-Json ([IO.File]::ReadAllText('D:\Unity\Pawtchwork\Tools\Loc\keys.json', $utf8)) | ForEach-Object { $_ })
$k | Where-Object { $_ -match $pattern }
