$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36"
$kdir = "D:\Unity\_pawtools\snd\kenney"
New-Item -ItemType Directory -Force $kdir | Out-Null
$log = "D:\Unity\_pawtools\snd\kenney.log"
"start $(Get-Date)" | Out-File $log
foreach ($slug in "interface-sounds", "impact-sounds", "music-jingles", "ui-audio") {
  try {
    $page = Invoke-WebRequest -Uri "https://kenney.nl/assets/$slug" -UserAgent $ua -TimeoutSec 60 -UseBasicParsing -SessionVariable sess
    $m = [regex]::Match($page.Content, "data-download-id='([0-9a-f]+)'")
    if (-not $m.Success) { "ERR $slug no id" | Out-File $log -Append; continue }
    $id = $m.Groups[1].Value
    $j = Invoke-WebRequest -Uri "https://kenney.nl/download-link/$id" -UserAgent $ua -WebSession $sess -Headers @{ Referer = "https://kenney.nl/assets/$slug"; Accept = "application/json" } -TimeoutSec 60 -UseBasicParsing
    $url = ($j.Content | ConvertFrom-Json).url
    if (-not $url) { "ERR $slug no url: $($j.Content)" | Out-File $log -Append; continue }
    $zf = Join-Path $kdir "$slug.zip"
    Invoke-WebRequest -Uri $url -UserAgent $ua -WebSession $sess -OutFile $zf -TimeoutSec 180 -UseBasicParsing
    "ok $slug $((Get-Item $zf).Length) $url" | Out-File $log -Append
    Expand-Archive -Force $zf (Join-Path $kdir $slug)
  } catch { "ERR $slug $($_.Exception.Message)" | Out-File $log -Append }
}
"done $(Get-Date)" | Out-File $log -Append
