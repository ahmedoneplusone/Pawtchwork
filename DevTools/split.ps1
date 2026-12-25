param([string]$src, [string]$outDir, [int]$chunkMB = 12)
New-Item -ItemType Directory -Force $outDir | Out-Null
Get-ChildItem $outDir -Filter "*.part*" -ErrorAction SilentlyContinue | Remove-Item -Force
$name = [IO.Path]::GetFileName($src)
$size = $chunkMB * 1024 * 1024
$fs = [IO.File]::OpenRead($src)
$buf = New-Object byte[] $size
$i = 0
try {
  while (($n = $fs.Read($buf, 0, $size)) -gt 0) {
    $p = Join-Path $outDir ("{0}.part{1:D2}" -f $name, $i)
    $o = [IO.File]::Create($p); $o.Write($buf, 0, $n); $o.Close()
    $i++
  }
} finally { $fs.Close() }
$h = (Get-FileHash -Algorithm SHA256 $src).Hash.ToLower()
Set-Content -Path (Join-Path $outDir "$name.sha256") -Value $h
"$i parts, sha256 $h"
Get-ChildItem $outDir | ForEach-Object { $_.FullName }
