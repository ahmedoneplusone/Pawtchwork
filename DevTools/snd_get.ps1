$ErrorActionPreference = 'Continue'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$ua = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0 Safari/537.36"
$raw = "D:\Unity\_pawtools\snd\raw"
New-Item -ItemType Directory -Force $raw | Out-Null
$log = "D:\Unity\_pawtools\snd\get.log"
"start $(Get-Date)" | Out-File $log
foreach ($line in Get-Content "D:\Unity\_pawtools\snd\fs_pick.txt") {
  if (-not $line.Trim()) { continue }
  $name, $url = $line.Split('|')
  $out = Join-Path $raw "$name.ogg"
  if (Test-Path $out) { continue }
  try { Invoke-WebRequest -Uri $url -UserAgent $ua -OutFile $out -TimeoutSec 60 -UseBasicParsing; "ok $name $((Get-Item $out).Length)" | Out-File $log -Append }
  catch { "ERR $name $($_.Exception.Message)" | Out-File $log -Append }
  Start-Sleep -Milliseconds 300
}
# Kenney CC0 packs: find the zip link on each asset page
$kdir = "D:\Unity\_pawtools\snd\kenney"
New-Item -ItemType Directory -Force $kdir | Out-Null
foreach ($slug in "interface-sounds", "impact-sounds", "music-jingles", "ui-audio") {
  try {
    $page = Invoke-WebRequest -Uri "https://kenney.nl/assets/$slug" -UserAgent $ua -TimeoutSec 60 -UseBasicParsing
    $m = [regex]::Match($page.Content, 'https://kenney\.nl/media/pages/assets/[^"''\s]+\.zip')
    if (-not $m.Success) { $m = [regex]::Match($page.Content, '/media/pages/assets/[^"''\s]+\.zip') }
    if ($m.Success) {
      $zu = $m.Value; if ($zu.StartsWith('/')) { $zu = "https://kenney.nl" + $zu }
      $zf = Join-Path $kdir "$slug.zip"
      Invoke-WebRequest -Uri $zu -UserAgent $ua -OutFile $zf -TimeoutSec 120 -UseBasicParsing
      "ok kenney $slug $zu $((Get-Item $zf).Length)" | Out-File $log -Append
      $dest = Join-Path $kdir $slug
      Expand-Archive -Force $zf $dest
    } else { "ERR kenney $slug no zip link" | Out-File $log -Append }
  } catch { "ERR kenney $slug $($_.Exception.Message)" | Out-File $log -Append }
}
"done $(Get-Date)" | Out-File $log -Append
