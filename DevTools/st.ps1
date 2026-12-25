param([int]$logs = 12)
# editor state + the latest console errors
$uc = 'D:\Unity\_pawtools\uc.ps1'
& $uc editor status 2>&1 | Select-Object -Last 14
if ($logs -gt 0) { & $uc console get_logs --type error --count $logs 2>&1 | Select-Object -Last ($logs * 3 + 6) }
