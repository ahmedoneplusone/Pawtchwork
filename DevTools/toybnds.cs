using UnityEngine;
using Pawtchwork;
// the size of every plush mesh (x across, y up, z along its length), before the cat scales it
var sb = new System.Text.StringBuilder();
foreach (ToyKind k in System.Enum.GetValues(typeof(ToyKind)))
{
    if (k == ToyKind.None) continue;
    var b = ToyFactory.Mesh(k).bounds;
    sb.AppendLine(k + " min=" + b.min.ToString("F2") + " max=" + b.max.ToString("F2"));
}
sb.ToString()
