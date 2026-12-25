# recompile and print the full result (json) plus the editor state
. $env:TEMP\paw-env.ps1
$r = unity recompile --project-path D:\Unity\Pawtchwork --format json 2>&1
$txt = ($r | Out-String)
if ($txt.Length -gt 6000) { $txt = $txt.Substring(0, 6000) }
$txt
'exit=' + $LASTEXITCODE
