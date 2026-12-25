param([string]$outDir = "D:\Unity\_pawtools\snd\search")
New-Item -ItemType Directory -Force $outDir | Out-Null
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36"
$queries = @("meow", "kitten meow", "cat meow", "cat trill", "cat chirp", "cat purr", "purring", "kitten", "cat happy", "cat mrrp")
$i = 0
foreach ($q in $queries) {
  foreach ($page in 1, 2) {
    $u = "https://freesound.org/search/?q=" + [uri]::EscapeDataString($q) + "&f=license:%22Creative+Commons+0%22&s=Rating+(highest+first)&page=$page"
    $f = Join-Path $outDir ("{0:D2}_{1}_p{2}.html" -f $i, ($q -replace ' ', '_'), $page)
    try {
      Invoke-WebRequest -Uri $u -UserAgent $ua -OutFile $f -TimeoutSec 30 -UseBasicParsing
      "{0} {1}" -f (Get-Item $f).Length, $f
    } catch { "ERR $q p$page : $($_.Exception.Message)" }
    Start-Sleep -Milliseconds 700
  }
  $i++
}
