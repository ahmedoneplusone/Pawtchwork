using UnityEngine;
using Pawtchwork;
// the average colour of each procedural floor texture (to match the Blender floors to the moods they were tuned for)
string Avg(Texture2D t)
{
    var px = t.GetPixels32(); double r = 0, g = 0, b = 0;
    for (int i = 0; i < px.Length; i += 7) { r += px[i].r; g += px[i].g; b += px[i].b; }
    int n = (px.Length + 6) / 7;
    return string.Format("{0:F1} {1:F1} {2:F1}", r / n, g / n, b / n);
}
"honey " + Avg(TexGen.HoneyPlanks) + " | walnut " + Avg(TexGen.DarkPlanks) + " | tatami " + Avg(TexGen.Tatami) + " | grass " + Avg(TexGen.Grass) + " | forest " + Avg(TexGen.ForestFloor) + " | sand " + Avg(TexGen.BeachSand)
