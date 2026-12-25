using UnityEngine;
using Pawtchwork;
// every level from arg.txt "from to": load it, and for every cat with a plush check that both front paws hold it and that no
// part of a holding arm goes under or into the plush. Appends to clipall.txt.
var a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
int from = int.Parse(a[0]), to = int.Parse(a[1]);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
int cats = 0, notBoth = 0, clip = 0; float worstAll = -1f;
LevelData.DebugLevel = null;
var load = typeof(GameController).GetMethod("LoadLevel", bf);
for (int li = from; li <= to; li++)
{
    load.Invoke(GameController.I, new object[] { li, true });
    foreach (var cv in Object.FindObjectsByType<CatView>(FindObjectsSortMode.None))
    {
        var d = cv.Def;
        if (d == null || !cv.gameObject.activeInHierarchy) continue;
        var toyT = typeof(CatView).GetField("_toy", bf).GetValue(cv) as Transform;
        if (toyT == null || d.toy == ToyKind.Scarf) continue;
        cats++;
        var holds = typeof(CatView).GetField("_holds", bf).GetValue(cv) as bool[];
        var parts = typeof(CatView).GetField("_parts", bf).GetValue(cv);
        var hind = parts.GetType().GetField("pawHind").GetValue(parts) as bool[];
        float lw = (float)parts.GetType().GetField("limbWidth").GetValue(parts);
        var surf = typeof(CatView).GetMethod("ToySurface", bf).Invoke(cv, null);
        var at = surf.GetType().GetMethod("At");
        var root = typeof(CatView).GetField("_limbRoot", bf).GetValue(cv) as Vector3[];
        var elbow = typeof(CatView).GetField("_elbow", bf).GetValue(cv) as Vector3[];
        var fore = typeof(CatView).GetField("_fore", bf).GetValue(cv) as Transform[];
        var pawBase = typeof(CatView).GetField("_pawBase", bf).GetValue(cv) as Vector3[];
        int front = 0, holding = 0;
        for (int i = 0; i < holds.Length; i++) if (!hind[i]) { front++; if (holds[i]) holding++; }
        float worst = -1f;
        for (int i = 0; i < holds.Length; i++)
        {
            if (!holds[i]) continue;
            var pts = new System.Collections.Generic.List<Vector3> { root[i] };
            if (fore[i] != null) pts.Add(elbow[i]);
            pts.Add(pawBase[i]);
            for (int s = 0; s + 1 < pts.Count; s++)
                for (int k = 1; k < 20; k++)
                {
                    float t = k / 20f;
                    if (s == 0 && t < 0.15f) continue;
                    if (s + 1 == pts.Count - 1 && t > 0.85f) continue;
                    Vector3 q = Vector3.Lerp(pts[s], pts[s + 1], t);
                    float h = (float)at.Invoke(surf, new object[] { q });
                    if (h < -1e5f) continue;
                    float bottom = q.y + 0.1f * lw * Mathf.Sin(Mathf.PI * t) - Mathf.Lerp(0.13f, 0.105f, t) * lw;
                    worst = Mathf.Max(worst, h - bottom);
                }
        }
        worstAll = Mathf.Max(worstAll, worst);
        bool bad = holding < 2 || worst > 0.03f;
        if (holding < 2) notBoth++;
        if (worst > 0.03f) clip++;
        if (bad) sb.Append(li).Append(' ').Append(d.name).Append('+').Append(d.toy).Append(' ').Append(d.shape).Append(" holds ").Append(holding).Append('/').Append(front).Append(" dip ").Append(worst.ToString("F3")).Append('\n');
    }
}
string res = "levels " + from + "-" + to + ": plush cats " + cats + ", not both paws " + notBoth + ", arm in plush " + clip + ", worst dip " + worstAll.ToString("F3") + "\n" + sb;
System.IO.File.AppendAllText(@"D:\Unity\_pawtools\clipall.txt", res);
res
