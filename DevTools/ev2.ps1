param([string]$file = 'show.cs')
# run one C# file in the editor and print everything, errors included
. $env:TEMP\paw-env.ps1
& unity command --project-path D:\Unity\Pawtchwork --caller plugin --skill unity-cli script eval --file ("D:\Unity\_pawtools\" + $file) 2>&1 | Out-String -Width 400
