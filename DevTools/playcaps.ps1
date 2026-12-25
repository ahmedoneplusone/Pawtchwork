param([string]$list = '', [string]$prefix = 'vv', [int]$wait = 4300, [switch]$title, [int]$w = 540)
# enter play mode (if not already), optionally capture the title, then start each level index and capture it
$uc = 'D:\Unity\_pawtools\uc.ps1'
$shot = 'D:\Unity\_pawtools\shot.ps1'
$st = & $uc editor status 2>&1 | Out-String
if ($st -notmatch 'isPlaying:\s*true') {
    & $uc script eval --file D:\Unity\_pawtools\gv.cs | Out-Null
    & $uc editor set_auto_tick --enabled | Out-Null
    & $uc editor.playmode start | Select-Object -Last 1
    Start-Sleep -Seconds 11
}
$names = @()
if ($title) { & $shot ($prefix + '_title') | Out-Null; $names += ($prefix + '_title') }
if ($list -ne '') {
    foreach ($idx in $list.Split(',')) {
        Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $idx
        & $uc script eval --file D:\Unity\_pawtools\start.cs 2>&1 | Out-Null
        Start-Sleep -Milliseconds $wait
        $n = "{0}_L{1}" -f $prefix, ([int]$idx + 1)
        & $shot $n | Out-Null; $names += $n
    }
}
& D:\Unity\_pawtools\small.ps1 -names ($names -join ',') -w $w
