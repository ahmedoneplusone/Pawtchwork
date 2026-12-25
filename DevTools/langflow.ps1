param([string]$code = 'th', [int]$idx = 12, [int]$first = 2)
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value ("lang:" + $code)
& D:\Unity\_pawtools\uc.ps1 script eval --file D:\Unity\_pawtools\ui2.cs 2>&1 | Select-Object -Last 1
& D:\Unity\_pawtools\flow.ps1 -idx $idx -prefix ("lf_" + $code) -first $first
