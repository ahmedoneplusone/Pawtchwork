param([int]$wait = 0)
if ($wait -gt 0) { Start-Sleep -Seconds $wait }
Get-Content D:\Unity\_pawtools\ios15_done.txt
$p = Get-ChildItem D:\Unity\_pawtools\ios_parts15 -ErrorAction SilentlyContinue
"parts: " + ($p | Measure-Object).Count
$p | ForEach-Object { $_.Name + ' ' + $_.Length }
