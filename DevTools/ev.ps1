param([string]$file, [int]$last = 40)
# run one C# file in the editor and print the tail of the result
$uc = 'D:\Unity\_pawtools\uc.ps1'
$r = & $uc script eval --file ("D:\Unity\_pawtools\" + $file) 2>&1
$r | Select-Object -Last $last
