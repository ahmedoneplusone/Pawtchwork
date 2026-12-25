param([int]$first = 0, [string]$acts = 'sig', [int]$toys = 0, [string]$ts = '0.4', [int]$n = 6, [string]$prefix = 'ac', [string]$crop = '60,1000,960,760', [int]$cols = 3, [int]$w = 620)
# four cats up close, each making one move, as a strip
& D:\Unity\_pawtools\castgo.ps1 -first $first -toys $toys -wait 2600 | Out-Null
& D:\Unity\_pawtools\actstrip.ps1 -act $acts -ts $ts -n $n -crop $crop -cols $cols -w $w -prefix $prefix
