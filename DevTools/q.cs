using System.Reflection;
using UnityEngine;
var gc = Pawtchwork.GameController.I;
var t = typeof(Pawtchwork.GameController);
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "_previewShown", "_previewValid", "_previewAnchor", "_dragging" })
{
    var f = t.GetField(n, bf); sb.Append(n + "=" + (f == null ? "?" : f.GetValue(gc)) + " ");
}
var h = gc.HeldCat;
if (h != null)
{
    var ct = typeof(Pawtchwork.CatView);
    foreach (var f in ct.GetFields(bf))
        if (f.FieldType == typeof(float) || f.FieldType == typeof(bool) || f.FieldType == typeof(Vector3))
            sb.Append(f.Name + "=" + f.GetValue(h) + " ");
}
sb.ToString()
