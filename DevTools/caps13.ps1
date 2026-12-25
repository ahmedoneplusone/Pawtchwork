param([string]$list, [string]$prefix = 'v13', [int]$wait = 3200)
$uc = 'D:\Unity\_pawtools\uc.ps1'
foreach ($idx in $list.Split(',')) {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $idx
    $r = & $uc script eval --file D:\Unity\_pawtools\start.cs 2>&1 | Select-String 'result'
    Start-Sleep -Milliseconds $wait
    & D:\Unity\_pawtools\shot.ps1 ("{0}_L{1}" -f $prefix, ([int]$idx + 1))
}
