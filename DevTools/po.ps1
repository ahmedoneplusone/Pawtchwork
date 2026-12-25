# play mode, for real: playon.ps1 sometimes reports playing and then stops, so check and try again (up to 4 times)
for ($i = 0; $i -lt 4; $i++) {
    & "$PSScriptRoot\playon.ps1" | Out-Null
    Start-Sleep -Seconds 5
    $s = & "$PSScriptRoot\uc.ps1" editor status | Select-String 'playMode'
    if ($s -match 'playing') { Write-Output "play mode on (try $($i + 1))"; exit 0 }
}
Write-Output "play mode FAILED to start"
exit 1
