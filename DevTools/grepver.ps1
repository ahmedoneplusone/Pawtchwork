param([string]$pattern = '1\.4\.0|bundleVersionCode|buildNumber')
Get-ChildItem -Path 'D:\Unity\Pawtchwork\Assets\Pawtchwork\Scripts' -Recurse -Filter *.cs |
    Select-String -Pattern $pattern |
    ForEach-Object { $_.Filename + ':' + $_.LineNumber + ': ' + $_.Line.Trim() }
