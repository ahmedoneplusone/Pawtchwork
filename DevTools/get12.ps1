$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36"
$m = "D:\Unity\_pawtools\music\dl"; New-Item -ItemType Directory -Force $m | Out-Null
$f = "D:\Unity\_pawtools\fonts"; New-Item -ItemType Directory -Force $f | Out-Null
$log = "D:\Unity\_pawtools\get12.log"
"start $(Get-Date)" | Out-File $log
$items = @(
  @("$m\cozy_title.ogg", "https://opengameart.org/sites/default/files/cozy_puzzle_title_bpm95_0.ogg"),
  @("$m\cozy_ingame3.ogg", "https://opengameart.org/sites/default/files/cozy_puzzle_in-game_3_bpm108_0.ogg"),
  @("$m\cozy_ingame1.ogg", "https://opengameart.org/sites/default/files/cozy_puzzle_in-game_1_bpm118_0.ogg"),
  @("$m\bluebonnet_looped.ogg", "https://opengameart.org/sites/default/files/bluebonnet_in_b_major_looped_0.ogg"),
  @("$m\cozy_jingles.zip", "https://opengameart.org/sites/default/files/ogg_cozy_puzzle_jingle_result.zip"),
  @("$f\LilitaOne-Regular.ttf", "https://raw.githubusercontent.com/google/fonts/main/ofl/lilitaone/LilitaOne-Regular.ttf"),
  @("$f\Fredoka.zip", "https://fonts.google.com/download?family=Fredoka")
)
foreach ($it in $items) {
  try {
    Invoke-WebRequest -Uri $it[1] -UserAgent $ua -OutFile $it[0] -TimeoutSec 120 -UseBasicParsing
    "ok $((Get-Item $it[0]).Length) $($it[0])" | Out-File $log -Append
  } catch { "ERR $($it[1]) $($_.Exception.Message)" | Out-File $log -Append }
}
try { Expand-Archive -Force "$m\cozy_jingles.zip" "$m\jingles"; "jingles unzipped" | Out-File $log -Append } catch { "ERR unzip jingles $($_.Exception.Message)" | Out-File $log -Append }
try { Expand-Archive -Force "$f\Fredoka.zip" "$f\Fredoka"; "fredoka unzipped" | Out-File $log -Append } catch { "ERR unzip fredoka $($_.Exception.Message)" | Out-File $log -Append }
Get-ChildItem -Recurse $m, $f -File | ForEach-Object { "{0}`t{1}" -f $_.Length, $_.FullName } | Out-File $log -Append
"done $(Get-Date)" | Out-File $log -Append
