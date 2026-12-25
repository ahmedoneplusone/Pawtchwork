using UnityEngine;
using Pawtchwork;
// every arm holding a plush: how far the arm (forearm pieces, with their thickness and arch) dips under the plush's top
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
float worstAll = 0f;
foreach (var cv in Object.FindObjectsByType<CatView>(FindObjectsSortMode.None))
{
    var d = cv.Def;
    if (d == null) continue;
    var holds = typeof(CatView).GetField("_holds", bf).GetValue(cv) as bool[];
    if (holds == null) continue;
    bool any = false; foreach (var h in holds) any |= h;
    if (!any) continue;
    var surf = typeof(CatView).GetMethod("ToySurface", bf).Invoke(cv, null);
    var at = surf.GetType().GetMethod("At");
    var elbow = typeof(CatView).GetField("_elbow", bf).GetValue(cv) as Vector3[];
    var wrist = typeof(CatView).GetField("_wrist", bf).GetValue(cv) as Vector3[];
    var fore2 = typeof(CatView).GetField("_fore2", bf).GetValue(cv) as Transform[];
    var pawBase = typeof(CatView).GetField("_pawBase", bf).GetValue(cv) as Vector3[];
    var parts = typeof(CatView).GetField("_parts", bf).GetValue(cv);
    float lw = (float)parts.GetType().GetField("limbWidth").GetValue(parts);
    sb.Append(d.name).Append('+').Append(d.toy);
    for (int i = 0; i < holds.Length; i++)
    {
        if (!holds[i]) continue;
        var pts = new System.Collections.Generic.List<Vector3> { elbow[i] };
        if (fore2[i] != null) pts.Add(wrist[i]);
        pts.Add(pawBase[i]);
        float worst = -1f;
        for (int s = 0; s + 1 < pts.Count; s++)
        {
            Vector3 a = pts[s], b = pts[s + 1];
            for (int k = 1; k < 10; k++)
            {
                float t = k / 10f;
                if (s + 1 == pts.Count - 1 && t > 0.8f) continue;      // the paw itself rests a little into the plush
                Vector3 q = Vector3.Lerp(a, b, t);
                float h = (float)at.Invoke(surf, new object[] { q });
                if (h < -1e5f) continue;
                float bottom = q.y + 0.1f * lw * Mathf.Sin(Mathf.PI * t) - Mathf.Lerp(0.13f, 0.105f, t) * lw;
                worst = Mathf.Max(worst, h - bottom);
            }
        }
        sb.Append(" | paw").Append(i).Append(fore2[i] != null ? " bent" : " straight").Append(" dip ").Append(worst.ToString("F3"));
        worstAll = Mathf.Max(worstAll, worst);
    }
    sb.Append('\n');
}
"worst " + worstAll.ToString("F3") + "\n" + sb
