param([string]$places = 'bedroom beach picnic tatami cabin camp', [int]$wait = 1500)
# render the props of the given places in Blender (props.py) and put the pictures into the game's Resources/Env
$w = 'D:\Unity\_pawtools\blender\work'
Set-Content "$w\place.txt" $places
Remove-Item "$w\only.txt" -ErrorAction SilentlyContinue
& D:\Unity\_pawtools\bl.ps1 -step run -script props.py -wait $wait | Out-Null
Select-String -Path "$w\log.txt" -Pattern '^prop|FAILED|^failed|^rendered|Traceback|Error:' | ForEach-Object { $_.Line }
Remove-Item "$w\place.txt" -ErrorAction SilentlyContinue
foreach ($p in $places.Split(' ')) {
    $d = "D:\Unity\Pawtchwork\Assets\Pawtchwork\Resources\Env\$p"
    if (-not (Test-Path "$w\out\$p\sizes.txt")) { "no pictures for $p"; continue }
    New-Item -ItemType Directory -Force -Path $d | Out-Null
    Copy-Item "$w\out\$p\*.png" $d -Force
    (Get-Content "$w\out\$p\sizes.txt") | Where-Object { $_.Trim() -ne '' } | Group-Object { ($_ -split ' ')[0] } | ForEach-Object { $_.Group[-1] } | Set-Content "$d\sizes.txt"
    "$p : " + (Get-ChildItem "$d\*.png").Count + " pictures"
}
