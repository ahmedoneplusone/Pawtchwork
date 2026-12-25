$out = "D:\Unity\_pawtools\music\search"
New-Item -ItemType Directory -Force $out | Out-Null
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36"
$pages = @{}
foreach ($c in "upbeat", "comedy", "romantic", "world", "misc", "scoring", "electronic") { $pages["freepd_$c"] = "https://freepd.com/$c.php" }
foreach ($k in "cute", "cozy", "lullaby", "music box", "ukulele", "happy piano", "relaxing", "cheerful") {
  $q = [uri]::EscapeDataString($k)
  $pages["oga_" + ($k -replace ' ', '_')] = "https://opengameart.org/art-search-advanced?keys=$q&field_art_type_tid%5B%5D=12&field_art_licenses_tid%5B%5D=4&sort_by=count&sort_order=DESC&items_per_page=48"
}
foreach ($k in $pages.Keys) {
  $f = Join-Path $out "$k.html"
  try { Invoke-WebRequest -Uri $pages[$k] -UserAgent $ua -OutFile $f -TimeoutSec 40 -UseBasicParsing; "{0} {1}" -f (Get-Item $f).Length, $k }
  catch { "ERR $k $($_.Exception.Message)" }
  Start-Sleep -Milliseconds 500
}
