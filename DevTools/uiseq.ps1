param([string]$steps)
# Runs ui2.cs once per step: "arg|arg|shot:name:waitms|sleep:ms" (steps separated by |)
Set-Location D:\Unity\_pawtools
foreach ($s in $steps.Split('|')) {
    if ($s.StartsWith('shot:')) { $p = $s.Split(':'); & .\shot.ps1 $p[1] ([int]$p[2]); continue }
    if ($s.StartsWith('sleep:')) { Start-Sleep -Milliseconds ([int]$s.Substring(6)); continue }
    if ($s.StartsWith('cs:')) { $r = & .\ev2.ps1 $s.Substring(3) | Out-String; ($r -split "`n" | Where-Object { $_ -match '^result:' }) -join ' '; continue }
    Set-Content arg.txt $s
    $r = & .\ev2.ps1 ui2.cs | Out-String
    ($r -split "`n" | Where-Object { $_ -match '^result:|"severity":"error"' }) -join ' '
}
