using System.Reflection;
using UnityEngine;
using Pawtchwork;
// what renders on a cat's head (names and sizes), to frame portraits on the head itself
var headField = typeof(CatView).GetField("_head", BindingFlags.NonPublic | BindingFlags.Instance);
string r = "";
foreach (int c in new[] { 0, 8 })
{
    var go = new GameObject("Probe_" + c);
    var cv = go.AddComponent<CatView>();
    cv.Init(new CatDef { name = Cast.All[c].name, coat = c, shape = "L3" }, 0);
    cv.Teleport(new Vector3(600f, 0f, 600f), 0, 1f);
    var head = (Transform)headField.GetValue(cv);
    r += Cast.All[c].name + ": ";
    foreach (var rd in head.GetComponentsInChildren<Renderer>(true))
        r += rd.name + "(" + rd.GetType().Name.Replace("Renderer", "") + " " + rd.bounds.size.x.ToString("F2") + "x" + rd.bounds.size.z.ToString("F2") + (rd.transform == head ? " HEAD" : "") + ") ";
    r += " || ";
    Object.Destroy(go);
}
r
