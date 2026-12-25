param([string]$steps = 'title', [string]$prefix = 'sq', [int]$wait = 1500, [int]$w = 540)
# steps separated by commas: any ui2.cs argument, or "shot" to capture after the step before it
$uc = 'D:\Unity\_pawtools\uc.ps1'
$names = @(); $i = 0; $last = 'x'
foreach ($s in $steps.Split(',')) {
    if ($s -eq 'shot') {
        $i++
        $n = "{0}_{1}_{2}" -f $prefix, $i, ($last -replace '[:]', '')
        & D:\Unity\_pawtools\shot.ps1 $n | Out-Null
        $names += $n
        continue
    }
    $last = $s
    Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $s
    & $uc script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Select-Object -Last 1
    Start-Sleep -Milliseconds $wait
}
& D:\Unity\_pawtools\small.ps1 -names ($names -join ',') -w $w
