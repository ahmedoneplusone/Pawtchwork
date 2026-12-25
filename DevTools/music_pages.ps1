$out = "D:\Unity\_pawtools\music\pages"
New-Item -ItemType Directory -Force $out | Out-Null
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36"
$slugs = @("cozy-puzzle-title", "cozy-puzzle-stage-select", "cozy-puzzle-in-game-1", "cozy-puzzle-in-game-2", "cozy-puzzle-in-game-3", "cozy-puzzle-jingle-result",
  "apple-cider", "hot-springs-town", "hush-hamlet", "bossa-town", "homely-arcade", "happy-clappy-loop", "4-music-box-tracks", "happy-lullaby-song17", "lullaby-0",
  "ukulele-forest-beginning-loop-and-end", "catmint", "morning-sky", "good-morning", "puppy-playing-in-the-garden", "mama-hedgehogs-theme", "little-journey",
  "candy-day", "bright-eyes", "happy-melody", "catsong", "loop-town", "feel-good-island", "seaside-village", "honey-bear", "meadow-thoughts", "forget-me-not", "bluebonnet")
foreach ($s in $slugs) {
  $f = Join-Path $out "$s.html"
  try { Invoke-WebRequest -Uri "https://opengameart.org/content/$s" -UserAgent $ua -OutFile $f -TimeoutSec 40 -UseBasicParsing; "{0} {1}" -f (Get-Item $f).Length, $s }
  catch { "ERR $s $($_.Exception.Message)" }
  Start-Sleep -Milliseconds 400
}
Compress-Archive -Force -Path "$out\*.html" -DestinationPath "D:\Unity\_pawtools\music\pages.zip"
"zipped"
