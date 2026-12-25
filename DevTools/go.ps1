param([int]$idx = 0, [string]$file = '', [int]$wait = 3000, [string]$shot = '', [int]$w = 720)
# start one level (by index), optionally run a C# file and take a screenshot
$uc = 'D:\Unity\_pawtools\uc.ps1'
if ($idx -ge 0) {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $idx
    & $uc script eval --file D:\Unity\_pawtools\start.cs 2>&1 | Select-Object -Last 1
    Start-Sleep -Milliseconds $wait
}
if ($file -ne '') { & $uc script eval --file ("D:\Unity\_pawtools\" + $file) 2>&1 | Select-Object -Last 30 }
if ($shot -ne '') {
    & D:\Unity\_pawtools\shot.ps1 $shot | Out-Null
    & D:\Unity\_pawtools\small.ps1 -names $shot -w $w
}
