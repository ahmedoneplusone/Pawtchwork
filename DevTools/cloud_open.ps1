# open the project in Unity if needed (never touches other projects), recompile, run the cloud save checks
$t = 'D:\Unity\_pawtools'
$p = 'D:\Unity\Pawtchwork'
$log = "$t\cloud_open_log.txt"
. $env:TEMP\paw-env.ps1
Set-Content $log ("start " + (Get-Date -Format 'HH:mm:ss'))
function Ready {
    $j = unity status --project-path $p --format json 2>$null | Out-String
    return ($j -match '"state":\s*"ready"')
}
if (-not (Ready)) {
    Add-Content $log 'opening the project in Unity'
    unity open $p *>> $log
    $ok = $false
    for ($i = 0; $i -lt 72; $i++) { Start-Sleep -Seconds 5; if (Ready) { $ok = $true; break } }
    if ($ok) { Start-Sleep -Seconds 30; if (-not (Ready)) { unity open $p *>> $log; for ($i = 0; $i -lt 72; $i++) { Start-Sleep -Seconds 5; if (Ready) { break } } } }
}
Add-Content $log ("ready " + (Get-Date -Format 'HH:mm:ss'))
$r = unity recompile --project-path $p 2>&1 | Out-String
Add-Content $log ("recompile:`n" + $r.Trim())
for ($i = 0; $i -lt 24; $i++) { Start-Sleep -Seconds 5; if (Ready) { break } }
Add-Content $log ("test: " + ((& "$t\ev2.ps1" -file cloudtest.cs) | Out-String).Trim())
Add-Content $log ("api: " + ((& "$t\ev2.ps1" -file capapi.cs) | Out-String).Trim())
Add-Content $log ("done " + (Get-Date -Format 'HH:mm:ss'))
