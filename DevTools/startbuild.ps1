param([string]$which = 'android')
# stop play mode and start a player build in the background; the result lands in build_<which>.txt
$uc = 'D:\Unity\_pawtools\uc.ps1'
& $uc editor.playmode stop 2>&1 | Out-Null
Start-Sleep -Milliseconds 1500
Set-Content -Path ("D:\Unity\_pawtools\build_" + $which + ".txt") -Value 'pending'
& $uc script eval --file ("D:\Unity\_pawtools\build_" + $which + ".cs") --detach --timeout 3000000 2>&1 | Select-Object -Last 6
"started " + $which + " build at " + (Get-Date -Format 'HH:mm:ss')
