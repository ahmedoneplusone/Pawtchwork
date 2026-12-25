param([string]$tag = 'before', [string]$levels = '48,33')
# open Meowsaic in Unity if it is not running (never touches other projects), then capture fur shots
$t = 'D:\Unity\_pawtools'
$p = 'D:\Unity\Pawtchwork'
$log = "$t\furopen_log.txt"
. $env:TEMP\paw-env.ps1
Set-Content $log ("start " + (Get-Date -Format 'HH:mm:ss'))
function Ready {
    $j = unity status --project-path $p --format json 2>$null | Out-String
    return ($j -match '"state":\s*"ready"')
}
if (-not (Ready)) {
    Add-Content $log 'opening Meowsaic in Unity'
    unity open $p *>> $log
    $ok = $false
    for ($i = 0; $i -lt 60; $i++) { Start-Sleep -Seconds 5; if (Ready) { $ok = $true; break } }
    if (-not $ok) { Add-Content $log 'EDITOR NOT READY'; exit }
}
Add-Content $log ("ready " + (Get-Date -Format 'HH:mm:ss'))
& "$t\furcap.ps1" -tag $tag -levels $levels
Add-Content $log ("captured " + (Get-Date -Format 'HH:mm:ss'))
