param([string]$which = 'android')
# has the background build finished? prints its result file and the newest build outputs
$f = "D:\Unity\_pawtools\build_" + $which + ".txt"
"--- " + $f + " (" + (Get-Item $f).LastWriteTime.ToString('HH:mm:ss') + ", now " + (Get-Date -Format 'HH:mm:ss') + ")"
Get-Content $f | Select-Object -Last 12
Get-ChildItem 'D:\Unity\Pawtchwork\Builds' -ErrorAction SilentlyContinue | ForEach-Object { $_.Name + '  ' + $_.Length + '  ' + $_.LastWriteTime.ToString('MM-dd HH:mm:ss') }
