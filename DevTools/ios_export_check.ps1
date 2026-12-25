# 1. switch the editor to Android and recompile (the iCloud post-build script must compile there too)
# 2. export the iOS Xcode project and check the iCloud entitlement and the native plugin made it in
$t = 'D:\Unity\_pawtools'
$p = 'D:\Unity\Pawtchwork'
$log = "$t\ios_export_check_log.txt"
. $env:TEMP\paw-env.ps1
function Ready { $j = unity status --project-path $p --format json 2>$null | Out-String; return ($j -match '"state":\s*"ready"') }
Set-Content $log ("start " + (Get-Date -Format 'HH:mm:ss'))
Add-Content $log ((& "$t\ev2.ps1" -file to_android.cs) | Out-String).Trim()
for ($i = 0; $i -lt 60; $i++) { Start-Sleep -Seconds 5; if (Ready) { break } }
$r = unity recompile --project-path $p 2>&1 | Out-String
Add-Content $log ("recompile on android:`n" + $r.Trim())
for ($i = 0; $i -lt 24; $i++) { Start-Sleep -Seconds 5; if (Ready) { break } }
Remove-Item "$t\build_ios.txt" -ErrorAction SilentlyContinue
& "$t\uc.ps1" script eval --timeout 1500 --file "$t\build_ios.cs" 2>&1 | Out-Null
Add-Content $log ("ios export: " + (Get-Content "$t\build_ios.txt" -ErrorAction SilentlyContinue))
$x = "$p\Builds\iOS\Pawtchwork"
Add-Content $log ("entitlements file: " + (Test-Path "$x\Unity-iPhone\Nyatto.entitlements"))
if (Test-Path "$x\Unity-iPhone\Nyatto.entitlements") { Add-Content $log (Get-Content "$x\Unity-iPhone\Nyatto.entitlements" -Raw) }
$pbx = Get-Content "$x\Unity-iPhone.xcodeproj\project.pbxproj" -Raw
Add-Content $log ("CODE_SIGN_ENTITLEMENTS lines: " + ([regex]::Matches($pbx, 'CODE_SIGN_ENTITLEMENTS = [^;]+;') | ForEach-Object { $_.Value } | Select-Object -Unique) -join ' | ')
Add-Content $log ("plugin in project: " + ($pbx.Contains('PawICloud.mm')) + " file: " + (Test-Path "$x\Libraries\Plugins\iOS\PawICloud.mm"))
Add-Content $log ("done " + (Get-Date -Format 'HH:mm:ss'))
