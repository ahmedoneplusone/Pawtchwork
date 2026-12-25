# Move files the game no longer uses out of the Unity project (so they are not built into the game), keeping them,
# with their .meta files and the same folder layout, in D:\Unity\Pawtchwork_unused. To bring one back, copy it
# (and its .meta) to the same path under the project again.
$proj = 'D:\Unity\Pawtchwork'
$keep = 'D:\Unity\Pawtchwork_unused'
$rel = @(
  'Assets\Pawtchwork\Scripts\CutRig.cs',
  'Assets\Pawtchwork\Scripts\Editor\PawCutImport.cs',
  'Assets\Pawtchwork\Resources\Shaders\PawCut.shader',
  'Assets\Pawtchwork\Resources\Shaders\PawCutCat.hlsl',
  'Assets\Pawtchwork\Resources\Cut',
  'Assets\Pawtchwork\Resources\Audio\Sfx\star_01.wav',
  'Assets\Pawtchwork\Resources\Audio\Sfx\star_02.wav',
  'Assets\Pawtchwork\Resources\Audio\Sfx\star_03.wav',
  'Assets\Pawtchwork\Resources\Audio\Sfx\wish_01.wav',
  'Assets\Pawtchwork\Resources\Audio\Sfx\wish_02.wav',
  'Assets\Pawtchwork\Resources\Audio\Sfx\start_01.wav',
  'Assets\Pawtchwork\Resources\Audio\Sfx\hint_01.wav',
  'Assets\Pawtchwork\Resources\Audio\Music\clear.ogg'
)
$moved = 0; $bytes = 0
foreach ($r in $rel) {
  $src = Join-Path $proj $r
  if (-not (Test-Path $src)) { "missing $r"; continue }
  $dst = Join-Path $keep $r
  New-Item -ItemType Directory -Force -Path (Split-Path $dst) | Out-Null
  $bytes += (Get-ChildItem $src -Recurse -File | Measure-Object Length -Sum).Sum
  Move-Item $src $dst -Force
  if (Test-Path "$src.meta") { Move-Item "$src.meta" "$dst.meta" -Force }
  $moved++
}
@"
Files taken out of the Meowsaic game build on 13 Nov 2026 (not used by the game any more). Kept here in case they are
needed again: copy a file or folder back to the same path under D:\Unity\Pawtchwork, together with its .meta file.

- Assets\Pawtchwork\Scripts\CutRig.cs, Scripts\Editor\PawCutImport.cs, Resources\Shaders\PawCut.shader, PawCutCat.hlsl,
  Resources\Cut (60 painted pictures): the 2D cut-out cats, replaced by the 3D cats.
- Resources\Audio\Sfx\star_0x, wish_0x, start_01, hint_01: the synthetic "Ah!" / "woo-hoo" / "hmm?" voices, replaced by
  real cat sounds.
- Resources\Audio\Music\clear.ogg: the old win loop; after a win the game now plays only the short win jingle.
"@ | Set-Content (Join-Path $keep 'README.txt')
"moved $moved items, {0:N0} KB" -f ($bytes / 1024)
