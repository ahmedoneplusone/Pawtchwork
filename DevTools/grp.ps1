param([string]$firsts = '0,4,8,12', [string]$shape = 'I3', [int]$toys = 0, [string]$prefix = 'grp', [int]$wait = 4500)
# full-size captures of the cast, four at a time
foreach ($f in $firsts.Split(',')) {
    & D:\Unity\_pawtools\castgo.ps1 -first ([int]$f) -shape $shape -toys $toys -shot ($prefix + $f) -w 540 -wait $wait | Select-Object -Last 1
}
