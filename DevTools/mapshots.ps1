param([int]$n = 37, [string]$prefix = 'mq')
Set-Content -Path D:\Unity\_pawtools\arg.txt -Value $n
& D:\Unity\_pawtools\uc.ps1 script eval --file D:\Unity\_pawtools\prog.cs 2>&1 | Select-Object -Last 1
& D:\Unity\_pawtools\seq.ps1 -steps "title,map,shot,maptop,shot,mapend,shot,title" -prefix $prefix -wait 1800
