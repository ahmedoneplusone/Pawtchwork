param([string]$since = '2026-11-15T21:13')
# Errors in the Unity console after a moment (UTC), and how many the console shows now.
$o = & D:\Unity\_pawtools\uc.ps1 console get --format json -- --level error --tail 40 | Out-String | ConvertFrom-Json
$o.entries | Where-Object { $_.timestampUtc -gt $since } | ForEach-Object { $_.timestampUtc + ' ' + $_.message }
'errors in the editor console now: ' + $o.groundTruth.consoleErrors
