$t = 'D:\Unity\_pawtools'
$p = 'D:\Unity\Pawtchwork'
$log = "$t\build203_log.txt"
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
    if (-not $ok) { Add-Content $log 'EDITOR NOT READY'; Add-Content $log 'BUILDS DONE'; exit }
}
Add-Content $log ("ready " + (Get-Date -Format 'HH:mm:ss'))
$uc = "$t\uc.ps1"
& $uc script eval --timeout 75 --file "$t\version.cs" 2>&1 | Out-File -Append $log
Add-Content $log ("android " + (Get-Date -Format 'HH:mm:ss'))
& $uc script eval --timeout 1500 --file "$t\build_android.cs" 2>&1 | Out-File -Append $log
Add-Content $log ("ios " + (Get-Date -Format 'HH:mm:ss'))
& $uc script eval --timeout 1500 --file "$t\build_ios.cs" 2>&1 | Out-File -Append $log
Add-Content $log ("BUILDS DONE " + (Get-Date -Format 'HH:mm:ss'))
