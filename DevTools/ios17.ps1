param([int]$wait = 0, [switch]$start)
if ($start) {
    Start-Process -FilePath powershell -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','D:\Unity\_pawtools\ios17_work.ps1' -WindowStyle Hidden
    "packing started " + (Get-Date -Format 'HH:mm:ss')
}
if ($wait -gt 0) { Start-Sleep -Seconds $wait }
Get-Content D:\Unity\_pawtools\ios17_done.txt -ErrorAction SilentlyContinue
$p = Get-ChildItem D:\Unity\_pawtools\ios_parts17 -ErrorAction SilentlyContinue
"parts: " + ($p | Measure-Object).Count
