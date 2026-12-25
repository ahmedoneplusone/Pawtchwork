using UnityEngine;
using Pawtchwork;
// every cat with a plush: how many front paws hold it, and how far any part of a holding arm (shoulder to paw, with its
// thickness and arch) goes under the plush's top (dip > 0.02 = visibly in or under the plush)
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
float worstAll = -1f; int notHolding = 0;
foreach (var cv in Object.FindObjectsByType<CatView>(FindObjectsSortMode.None))
{
    var d = cv.Def;
    if (d == null) continue;
    var toyT = typeof(CatView).GetField("_toy", bf).GetValue(cv) as Transform;
    if (toyT == null) continue;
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
    bool worn = d.toy == ToyKind.Scarf;
    sb.Append(d.name).Append('+').Append(d.HasToy ? d.toy.ToString() : "WideFish").Append(" holds ").Append(holding).Append('/').Append(front);
    if (!worn && holding < 2) { sb.Append(" <<NOT HOLDING WITH BOTH"); notHolding++; }
    for (int i = 0; i < holds.Length; i++)
    {
        if (!holds[i]) continue;
        var pts = new System.Collections.Generic.List<Vector3> { root[i] };
        if (fore[i] != null) pts.Add(elbow[i]);
        pts.Add(pawBase[i]);
        float worst = -1f;
        for (int s = 0; s + 1 < pts.Count; s++)
        {
            Vector3 a = pts[s], b = pts[s + 1];
            for (int k = 1; k < 20; k++)
            {
                float t = k / 20f;
                if (s == 0 && t < 0.15f) continue;                          // where the arm comes out of the chest
                if (s + 1 == pts.Count - 1 && t > 0.85f) continue;           // the paw itself rests a little into the plush
                Vector3 q = Vector3.Lerp(a, b, t);
                float h = (float)at.Invoke(surf, new object[] { q });
                if (h < -1e5f) continue;
                float bottom = q.y + 0.1f * lw * Mathf.Sin(Mathf.PI * t) - Mathf.Lerp(0.13f, 0.105f, t) * lw;
                worst = Mathf.Max(worst, h - bottom);
            }
        }
        sb.Append(" | paw").Append(i).Append(fore[i] != null ? " bent" : " straight").Append(" dip ").Append(worst.ToString("F3"));
        worstAll = Mathf.Max(worstAll, worst);
    }
    sb.Append('\n');
}
"worst " + worstAll.ToString("F3") + "  not holding with both: " + notHolding + "\n" + sb
