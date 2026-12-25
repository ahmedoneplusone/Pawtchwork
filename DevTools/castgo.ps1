param([int]$first = 0, [string]$shape = 'I3', [int]$toys = 0, [string]$shot = '', [int]$wait = 3500, [int]$w = 1080, [switch]$play)
# show four members of the cast up close (enter play mode first with -play)
$uc = 'D:\Unity\_pawtools\uc.ps1'
if ($play) {
    & $uc script eval --file D:\Unity\_pawtools\gv.cs | Out-Null
    & $uc editor set_auto_tick --enabled | Out-Null
    & $uc editor.playmode start | Select-Object -Last 1
    Start-Sleep -Seconds 9
}
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value ("{0} {1} {2}" -f $first, $shape, $toys)
& $uc script eval --file D:\Unity\_pawtools\cast4.cs 2>&1 | Select-Object -Last 1
Start-Sleep -Milliseconds $wait
if ($shot -ne '') {
    & D:\Unity\_pawtools\shot.ps1 $shot | Out-Null
    & D:\Unity\_pawtools\small.ps1 -names $shot -w $w
}
