param([string]$zip = 'src.zip')
# unpack source files, then recompile and print errors
& D:\Unity\_pawtools\insrc.ps1 -zip $zip
& D:\Unity\_pawtools\rc.ps1
