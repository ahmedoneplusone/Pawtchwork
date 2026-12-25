using UnityEngine;
using Pawtchwork;
using System.Reflection;
// Nap Studio test: lays the first K waiting cats (K from argf.txt) on the blanket, each in the first spot that fits,
// trying a few start corners so they don't all bunch up top-left.
int k = int.Parse(System.IO.File.ReadAllText(@"D:\Unity\_pawtools\argf.txt").Trim());
var gc = GameController.I;
var flags = BindingFlags.NonPublic | BindingFlags.Instance;
var cats = (System.Collections.Generic.List<CatView>)typeof(GameController).GetField("_cats", flags).GetValue(gc);
var place = typeof(GameController).GetMethod("Place", flags, null, new[] { typeof(CatView), typeof(Vector2Int), typeof(int), typeof(bool) }, null);
var b = gc.Board;
int n = 0;
foreach (var cv in cats)
{
    if (n >= k) break;
    if (cv.Placed) continue;
    bool done = false;
    int start = (n * 7) % (b.W * b.H);
    for (int i = 0; i < b.W * b.H && !done; i++)
    {
        int c = (start + i) % (b.W * b.H);
        var a = new Vector2Int(c % b.W, c / b.W);
        for (int r = 0; r < 4 && !done; r++)
        {
            int rot = (r + n) % 4;
            if (!b.CanPlace(cv.CurrentCells(a, rot), cv.Index, cv.BodyCount)) continue;
            cv.SetRotation(rot);
            place.Invoke(gc, new object[] { cv, a, rot, false });
            done = true; n++;
        }
    }
}
"placed " + n + " of " + cats.Count + " on " + b.W + "x" + b.H
