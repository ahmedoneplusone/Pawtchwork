param([string]$screens = 'select,settings', [string]$prefix = 'ui', [int]$wait = 1800, [int]$w = 540)
# capture menu screens
$uc = 'D:\Unity\_pawtools\uc.ps1'
$names = @()
foreach ($s in $screens.Split(',')) {
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $s
    & $uc script eval --file D:\Unity\_pawtools\ui.cs 2>&1 | Select-Object -Last 1
    Start-Sleep -Milliseconds $wait
    if ($s -eq 'select') {
        # the list settles after its pop-in, so scroll again
        & $uc script eval --file D:\Unity\_pawtools\ui.cs 2>&1 | Out-Null
        Start-Sleep -Milliseconds 700
    }
    $n = $prefix + '_' + $s
    & D:\Unity\_pawtools\shot.ps1 $n | Out-Null
    $names += $n
}
& D:\Unity\_pawtools\small.ps1 -names ($names -join ',') -w $w
