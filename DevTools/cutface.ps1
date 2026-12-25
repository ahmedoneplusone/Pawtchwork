$p = 'D:\Unity\Pawtchwork\Assets\Pawtchwork\Scripts\TexGen.cs'
$t = [IO.File]::ReadAllText($p)
$a = $t.IndexOf('        // a little front-facing portrait of a coat')
$b = $t.IndexOf('        // ------------------------------------------------------------------ UI icons')
if ($a -gt 0 -and $b -gt $a) {
    [IO.File]::WriteAllText($p, $t.Substring(0, $a) + $t.Substring($b))
    "cut " + ($b - $a) + " chars"
} else { "markers not found: $a $b" }
(Select-String -Path $p -Pattern 'CatFace|_faces').Line
