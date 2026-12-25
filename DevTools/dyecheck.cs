using UnityEngine;
using Pawtchwork;
// every cat with a toy on screen: its coat, its toy, the toy mesh's name, the toy's commonest colour and how far it is from the coat
var sb = new System.Text.StringBuilder();
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
var de = typeof(CatView).GetMethod("MinDeltaE", bf);
foreach (var cv in Object.FindObjectsByType<CatView>(FindObjectsSortMode.None))
{
    var d = cv.Def;
    if (d == null || !d.HasToy) continue;
    var toy = typeof(CatView).GetField("_toy", bf).GetValue(cv) as Transform;
    var m = toy.GetComponent<MeshFilter>().sharedMesh;
    var cols = m.colors;
    var count = new System.Collections.Generic.Dictionary<int, int>();
    int best = 0; Color main = cols.Length > 0 ? cols[0] : Color.clear;
    for (int i = 0; i < cols.Length; i++) { Color32 c = cols[i]; int k = (c.r << 16) | (c.g << 8) | c.b; count.TryGetValue(k, out int n); count[k] = ++n; if (n > best) { best = n; main = cols[i]; } }
    var coat = Palette.Coats[d.coat % Palette.Coats.Length];
    float e = (float)de.Invoke(null, new object[] { main, new Color[] { coat.baseC, coat.belly, coat.mark, coat.mark2 } });
    sb.Append(d.name).Append(" coat ").Append(d.coat).Append(' ').Append(d.toy).Append(" mesh ").Append(m.name).Append(" cols ").Append(cols.Length)
      .Append(" main #").Append(ColorUtility.ToHtmlStringRGB(main)).Append(" x").Append(best).Append(" dE ").Append(e.ToString("F1")).Append('\n');
}
sb.ToString()
