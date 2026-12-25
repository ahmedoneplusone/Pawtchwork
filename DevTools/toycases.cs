using UnityEngine;
using Pawtchwork;
// every cat holding a plush, in every level and daily: which way it holds it (as CatView.BuildToy decides)
var sb = new System.Text.StringBuilder();
var count = new System.Collections.Generic.Dictionary<string, int>();
var lists = new[] { LevelData.All, LevelData.Daily };
for (int li = 0; li < 2; li++)
{
    var list = lists[li];
    for (int k = 0; k < list.Length; k++)
    {
        var L = list[k];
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
            Vector2Int fwd = body.Length > 1 ? body[0] - body[1] : new Vector2Int(0, 1);
            bool byHead = near == 0;
            bool byChest = body.Length > 1 && Mathf.Abs(body[1].x - d.toyCell.x) + Mathf.Abs(body[1].y - d.toyCell.y) == 1
                           && ((d.toyCell - body[1]).x * fwd.x + (d.toyCell - body[1]).y * fwd.y) == 0;
            bool above = byHead && !byChest && d.toyCell - body[0] == fwd;
            string kind;
            if (d.hasToy2) { int at = far >= 0 ? far : near; kind = (at >= 0 && at <= 1) ? "two-front" : "two-back"; }
            else if (above) kind = "pillow";
            else if (byChest) kind = "chest";
            else if (byHead) kind = "head";
            else kind = "tucked";
            if (body.Length == 1) kind += "-single";
            count[kind] = count.TryGetValue(kind, out int n) ? n + 1 : 1;
            sb.Append(kind).Append(' ').Append(li == 0 ? k : 1000 + k).Append(' ').Append(L.id).Append(' ').Append(d.name).Append('+').Append(d.toy)
              .Append(' ').Append(d.shape).Append(" n").Append(body.Length).Append(" near").Append(near).Append(" far").Append(far).Append('\n');
        }
    }
}
var head = new System.Text.StringBuilder();
foreach (var kv in count) head.Append(kv.Key).Append('=').Append(kv.Value).Append("  ");
System.IO.File.WriteAllText(@"D:\Unity\_pawtools\toycases.txt", head + "\n" + sb);
head.ToString()
