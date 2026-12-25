using UnityEngine;
using Pawtchwork;
// every two-square toy: the cat's body squares (head first), the toy's two squares
var sb = new System.Text.StringBuilder();
var lists = new[] { LevelData.All, LevelData.Daily };
for (int li = 0; li < 2; li++)
{
    var list = lists[li];
    for (int k = 0; k < list.Length; k++)
    {
        var L = list[k];
        foreach (var d in L.cats)
        {
            if (!d.HasToy || !d.hasToy2) continue;
            var body = Shapes.Cells[d.shape];
            sb.Append(li == 0 ? k : 1000 + k).Append(' ').Append(L.id).Append(' ').Append(d.name).Append('+').Append(d.toy).Append(' ').Append(d.shape).Append(" body");
            foreach (var c in body) sb.Append(' ').Append(c.x).Append(',').Append(c.y);
            sb.Append(" toy ").Append(d.toyCell.x).Append(',').Append(d.toyCell.y).Append(" toy2 ").Append(d.toy2Cell.x).Append(',').Append(d.toy2Cell.y).Append('\n');
        }
    }
}
System.IO.File.WriteAllText(@"D:\Unity\_pawtools\toy2cells.txt", sb.ToString());
sb.ToString()
