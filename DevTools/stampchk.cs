using UnityEngine;
using Pawtchwork;
// which baked light stamps load (Resources/Light), with their sizes
var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "window", "plant", "lattice", "marumado", "cabinwindow", "fireplace", "firering", "lantern", "canopy_a", "canopy_b" })
    sb.Append(n).Append('=').Append(LightStamps.Has(n) ? "ok" : "MISSING").Append(' ');
var ta = Resources.Load<TextAsset>("Light/window");
sb.Append(" | window bytes ").Append(ta == null ? -1 : ta.bytes.Length);
sb.ToString()
