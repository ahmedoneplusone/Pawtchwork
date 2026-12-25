using UnityEngine;
using Pawtchwork;
// every cat holding a plush in the current level: shape, body squares, plush square, paws and plush placement
var sb = new System.Text.StringBuilder();
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
foreach (var cv in Object.FindObjectsByType<CatView>(FindObjectsSortMode.None))
{
    var d = cv.Def;
    if (d == null || !d.HasToy) continue;
    var body = Shapes.Cells[d.shape];
    sb.Append(d.coat).Append(' ').Append(d.shape).Append(" toy ").Append(d.toy).Append(" at ").Append(d.toyCell).Append(" body");
    foreach (var c in body) sb.Append(' ').Append(c);
    var toy = typeof(CatView).GetField("_toy", bf).GetValue(cv) as Transform;
    var pb = typeof(CatView).GetField("_pawBase", bf).GetValue(cv) as Vector3[];
    var parts = typeof(CatView).GetField("_parts", bf).GetValue(cv);
    var hind = parts.GetType().GetField("pawHind").GetValue(parts) as bool[];
    var pos = parts.GetType().GetField("pawPos").GetValue(parts) as Vector3[];
    if (toy != null) sb.Append(" | toy ").Append(toy.localPosition.ToString("F2")).Append(" s ").Append(toy.localScale.ToString("F2"));
    for (int i = 0; i < pb.Length; i++) sb.Append(" | ").Append(hind[i] ? "H" : "F").Append(pos[i].ToString("F2")).Append("->").Append(pb[i].ToString("F2"));
    sb.Append("\n");
}
sb.ToString()
