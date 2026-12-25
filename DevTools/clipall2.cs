using UnityEngine;
using Pawtchwork;
// every level from arg.txt "from to": for every cat with a held plush: both front paws hold it, no part of a holding arm
// goes under or into it, and no hind foot or tummy tail shows through it. Appends to clipall.txt.
var a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
int from = int.Parse(a[0]), to = int.Parse(a[1]);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
int cats = 0, notBoth = 0, clip = 0, feet = 0, tails = 0; float worstAll = -1f;
LevelData.DebugLevel = null;
var load = typeof(GameController).GetMethod("LoadLevel", bf);
var seen = new System.Collections.Generic.HashSet<CatView>();
for (int li = from; li <= to; li++)
{
    load.Invoke(GameController.I, new object[] { li, true });
    foreach (var cv in Object.FindObjectsByType<CatView>(FindObjectsSortMode.None))
    {
        if (!seen.Add(cv)) continue;
        var d = cv.Def;
        if (d == null) continue;
        var toyT = typeof(CatView).GetField("_toy", bf).GetValue(cv) as Transform;
        if (toyT == null || d.toy == ToyKind.Scarf) continue;
        int toyPaw = (int)typeof(CatView).GetField("_toyPaw", bf).GetValue(cv);
        cats++;
        var holds = typeof(CatView).GetField("_holds", bf).GetValue(cv) as bool[];
        var parts = typeof(CatView).GetField("_parts", bf).GetValue(cv);
        var hind = parts.GetType().GetField("pawHind").GetValue(parts) as bool[];
        float lw = (float)parts.GetType().GetField("limbWidth").GetValue(parts);
        float pawScale = (float)parts.GetType().GetField("pawScale").GetValue(parts);
        bool longTail = (bool)parts.GetType().GetField("longTail").GetValue(parts);
        float tailScale = (float)parts.GetType().GetField("tailScale").GetValue(parts);
        var surf = typeof(CatView).GetMethod("ToySurface", bf).Invoke(cv, null);
        var at = surf.GetType().GetMethod("At");
        var over = surf.GetType().GetMethod("Over");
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
        // hind feet and a tummy tail showing through the plush
        float pawH = 0.09f * pawScale;
        bool footBad = false, tailBad = false;
        if (toyPaw >= 0)
        {
            for (int i = 0; i < holds.Length; i++)
            {
                if (!hind[i]) continue;
                float h = (float)at.Invoke(surf, new object[] { pawBase[i] });
                if (h > -1e5f && pawBase[i].y + pawH > h + 0.01f && pawBase[i].y - pawH < h) footBad = true;
            }
            var tail = typeof(CatView).GetField("_tail", bf).GetValue(cv) as Transform;
            if (tail != null && !longTail)
            {
                var mf = tail.GetComponentInChildren<MeshFilter>();
                var tb = mf.sharedMesh.bounds;
                var tp = tail.localPosition; var tr = tail.localRotation;
                Vector3 mid = tp + tr * (tb.center * tailScale);
                float top = tp.y + tb.max.y * tailScale;
                float h = (float)at.Invoke(surf, new object[] { mid });
                if (h > -1e5f && top > h + 0.01f) tailBad = true;
            }
        }
        bool bad = holding < 2 || worst > 0.03f || footBad || tailBad;
        if (holding < 2) notBoth++;
        if (worst > 0.03f) clip++;
        if (footBad) feet++;
        if (tailBad) tails++;
        if (bad) sb.Append(li).Append(' ').Append(d.name).Append('+').Append(d.HasToy ? d.toy.ToString() : "WideFish").Append(' ').Append(d.shape).Append(" holds ").Append(holding).Append('/').Append(front)
                   .Append(" dip ").Append(worst.ToString("F3")).Append(footBad ? " FOOT" : "").Append(tailBad ? " TAIL" : "").Append('\n');
    }
}
string res = "levels " + from + "-" + to + ": plush cats " + cats + ", not both paws " + notBoth + ", arm in plush " + clip + ", foot through " + feet + ", tail through " + tails + ", worst dip " + worstAll.ToString("F3") + "\n" + sb;
System.IO.File.AppendAllText(@"D:\Unity\_pawtools\clipall.txt", res);
res
