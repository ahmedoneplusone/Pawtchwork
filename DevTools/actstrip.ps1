param([string]$act = 'sig', [string]$ts = '0.25', [int]$n = 8, [int]$gap = 0, [string]$prefix = 'as', [string]$crop = '0,1150,1080,620', [int]$cols = 2, [int]$w = 700, [switch]$keep)
# start a move on every cat in slow motion and capture a strip of it, then put the clock back
$uc = 'D:\Unity\_pawtools\uc.ps1'
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value ($act + ' ' + $ts)
$sw = [System.Diagnostics.Stopwatch]::StartNew()
& D:\Unity\_pawtools\strip.ps1 -n $n -gap $gap -prefix $prefix -crop $crop -cols $cols -w $w -file act.cs
"took " + [int]$sw.Elapsed.TotalMilliseconds + " ms"
if (-not $keep) {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value 'none 1'
    & $uc script eval --file D:\Unity\_pawtools\act.cs 2>&1 | Out-Null
}
