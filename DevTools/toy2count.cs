using UnityEngine;
using Pawtchwork;
// every two-square toy (scarf, long fish) and every single plush: is it beside the chest/head (paws can hold it)
// or beside the hips/tail?
int front2 = 0, back2 = 0, front1 = 0, back1 = 0, wide = 0;
var sb = new System.Text.StringBuilder();
var lists = new[] { LevelData.All, LevelData.Daily };
foreach (var list in lists)
for (int li = 0; li < list.Length; li++)
{
    var L = list[li];
    foreach (var d in L.cats)
    {
        if (!d.HasToy) continue;
        var body = Shapes.Cells[d.shape];
        int near = -1, far = -1;
        for (int i = 0; i < body.Length; i++)
        {
            var c = body[i];
            if (Mathf.Abs(c.x - d.toyCell.x) + Mathf.Abs(c.y - d.toyCell.y) == 1) { if (near < 0) near = i; far = i; }
        }
        bool front = near >= 0 && near <= 1;
        if (d.hasToy2) { if (front) front2++; else { back2++; sb.Append(L.id).Append(':').Append(d.coat).Append(' ').Append(d.toy).Append(" near").Append(near).Append(" far").Append(far).Append(" | "); } }
        else { if (front) front1++; else { back1++; sb.Append(L.id).Append(':').Append(d.coat).Append(' ').Append(d.toy).Append(" @").Append(near).Append(" | "); } }
    }
}
"two-square front " + front2 + " back " + back2 + "; single front " + front1 + " back " + back1 + "\n" + sb.ToString()
