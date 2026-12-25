param([string]$name, [int]$wait = 0)
if ($wait -gt 0) { Start-Sleep -Milliseconds $wait }
$out = "D:\Unity\Pawtchwork\Screenshots\$name.png"
& D:\Unity\_pawtools\uc.ps1 capture game_view --result-only -- --source screen --width 1080 --height 1920 --output-path "Screenshots/$name.png" | Out-Null
if (Test-Path $out) { "saved $out" } else { "FAILED $name" }
