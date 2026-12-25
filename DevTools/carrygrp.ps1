param([int]$first = 0, [string]$prefix = 'car', [int]$x = 540, [int]$y = 820, [int]$hold = 1100, [string]$shape = 'I3', [int]$toys = 0, [switch]$nostart)
# pick up each of the four cats in turn (as a finger would) and capture it being carried
$uc = 'D:\Unity\_pawtools\uc.ps1'
if (-not $nostart) { & D:\Unity\_pawtools\castgo.ps1 -first $first -shape $shape -toys $toys -wait 2600 | Out-Null }
for ($k = 0; $k -lt 4; $k++) {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value ("{0} {1} {2}" -f $k, $x, $y)
    & $uc script eval --file D:\Unity\_pawtools\hold.cs 2>&1 | Out-Null
    Start-Sleep -Milliseconds $hold
    & D:\Unity\_pawtools\shot.ps1 ("{0}{1}" -f $prefix, ($first + $k)) | Select-Object -Last 1
    & $uc script eval --file D:\Unity\_pawtools\drop.cs 2>&1 | Out-Null
    Start-Sleep -Milliseconds 500
}
