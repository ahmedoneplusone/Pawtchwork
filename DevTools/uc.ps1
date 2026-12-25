. $env:TEMP\paw-env.ps1
$p = 'D:\Unity\Pawtchwork'
& unity command --project-path $p --caller plugin --skill unity-cli @args 2>$null
