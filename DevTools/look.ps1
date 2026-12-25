param([string]$levels = '31', [string]$prefix = 'lk', [double]$y0 = 0.56, [double]$y1 = 0.94, [int]$w = 760, [int]$wait = 4500, [string]$pre = 'own:1')
# enter play mode, start each level index, capture it and cut out one band (by default the waiting cats)
& D:\Unity\_pawtools\playcaps.ps1 | Out-Null
$steps = @($pre)
foreach ($l in $levels.Split(',')) { $steps += "level:$l"; $steps += 'shot' }
& D:\Unity\_pawtools\seq.ps1 -steps ($steps -join ',') -prefix $prefix -wait $wait -w 432 | Out-Null
$i = 0
foreach ($l in $levels.Split(',')) { $i++; & D:\Unity\_pawtools\crop.ps1 -name ("{0}_{1}_level{2}" -f $prefix, $i, $l) -y0 $y0 -y1 $y1 -w $w }
