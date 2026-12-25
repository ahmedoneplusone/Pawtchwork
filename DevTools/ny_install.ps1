# Nyatto logo v2 + T06 icon: open the project in Unity if needed (never touches other projects), recompile, apply the icons,
# reimport the logo, then capture the title screen. Logs to ny_install_log.txt.
$t = 'D:\Unity\_pawtools'
$p = 'D:\Unity\Pawtchwork'
$log = "$t\ny_install_log.txt"
. $env:TEMP\paw-env.ps1
Set-Content $log ("start " + (Get-Date -Format 'HH:mm:ss'))
function Ready {
    $j = unity status --project-path $p --format json 2>$null | Out-String
    return ($j -match '"state":\s*"ready"')
}
function OpenAndWait {
    unity open $p *>> $log
    for ($i = 0; $i -lt 72; $i++) { Start-Sleep -Seconds 5; if (Ready) { return $true } }
    return $false
}
if (-not (Ready)) {
    Add-Content $log 'opening the project in Unity'
    $ok = OpenAndWait
    if ($ok) { Start-Sleep -Seconds 45; if (-not (Ready)) { Add-Content $log 'editor went away after opening, opening again'; $ok = OpenAndWait } }
    if (-not $ok) { Add-Content $log 'EDITOR NOT READY'; exit }
}
Add-Content $log ("ready " + (Get-Date -Format 'HH:mm:ss'))
$r = unity recompile --project-path $p 2>&1 | Out-String
Add-Content $log ("recompile:`n" + $r.Trim())
for ($i = 0; $i -lt 24; $i++) { Start-Sleep -Seconds 5; if (Ready) { break } }
Add-Content $log ("icons: " + ((& "$t\ev2.ps1" -file icon202.cs) | Out-String).Trim())
Add-Content $log ("logo: " + ((& "$t\ev2.ps1" -file nyatto.cs) | Out-String).Trim())
& "$t\uc.ps1" editor.playmode start 2>&1 | Out-Null
Start-Sleep -Seconds 14
Set-Content -Path "$t\arg.txt" -Value 'closeall'; & "$t\uc.ps1" script eval --file "$t\ui2.cs" 2>&1 | Out-Null
Set-Content -Path "$t\arg.txt" -Value 'title'; & "$t\uc.ps1" script eval --file "$t\ui2.cs" 2>&1 | Out-Null
Start-Sleep -Milliseconds 3000
Add-Content $log ("shot: " + ((& "$t\shot.ps1" 'ny2_title') | Out-String).Trim())
Start-Sleep -Milliseconds 1700
Add-Content $log ("shot: " + ((& "$t\shot.ps1" 'ny2_title_b') | Out-String).Trim())
& "$t\uc.ps1" editor.playmode stop 2>&1 | Out-Null
Add-Content $log ("done " + (Get-Date -Format 'HH:mm:ss'))
