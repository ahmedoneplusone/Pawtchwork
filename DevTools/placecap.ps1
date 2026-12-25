param([string]$place = 'Beach', [string]$time = 'day', [int]$wait = 6000)
# play mode, open the first level of a place by day or night, capture it as <place>_<time>.png
Set-Content -Path D:\Unity\_pawtools\arg2.txt -Value ($place + ' ' + $time)
& D:\Unity\_pawtools\showcap.ps1 -name ($place + '_' + $time) -wait $wait -file placelvl.cs | Select-Object -Last 2
