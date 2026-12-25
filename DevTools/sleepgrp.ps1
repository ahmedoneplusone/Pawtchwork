param([string]$firsts = '0,3,6', [string]$prefix = 'slp', [int]$nap = 6500, [int]$n = 3, [string]$shape = 'I3', [int]$toys = 0)
# put three of four cats to bed (hint button) and capture them once they have dozed off
$uc = 'D:\Unity\_pawtools\uc.ps1'
foreach ($f in $firsts.Split(',')) {
    & D:\Unity\_pawtools\castgo.ps1 -first ([int]$f) -shape $shape -toys $toys -wait 2200 | Out-Null
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $n
    & $uc script eval --file D:\Unity\_pawtools\hints.cs 2>&1 | Out-Null
    Start-Sleep -Milliseconds $nap
    & D:\Unity\_pawtools\shot.ps1 ($prefix + $f) | Select-Object -Last 1
}
