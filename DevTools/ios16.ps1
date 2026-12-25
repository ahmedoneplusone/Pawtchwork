param([int]$wait = 0, [switch]$start)
if ($start) {
    Start-Process -FilePath powershell -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','D:\Unity\_pawtools\ios16_work.ps1' -WindowStyle Hidden
    "packing started " + (Get-Date -Format 'HH:mm:ss')
}
if ($wait -gt 0) { Start-Sleep -Seconds $wait }
Get-Content D:\Unity\_pawtools\ios16_done.txt -ErrorAction SilentlyContinue
$p = Get-ChildItem D:\Unity\_pawtools\ios_parts16 -ErrorAction SilentlyContinue
"parts: " + ($p | Measure-Object).Count
$p | ForEach-Object { $_.Name + ' ' + $_.Length }
