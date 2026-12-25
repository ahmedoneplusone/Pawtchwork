param([string]$which = 'android', [int]$max = 70)
$f = "D:\Unity\_pawtools\build_" + $which + ".txt"
$t = 0
while ($t -lt $max -and ((Get-Content $f -Raw) -match '^pending')) { Start-Sleep -Seconds 5; $t += 5 }
& D:\Unity\_pawtools\buildstat.ps1 -which $which
