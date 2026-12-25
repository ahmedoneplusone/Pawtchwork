using Pawtchwork;
using UnityEngine;
using System.Reflection;
// a kitten dropped on the bare blanket: ask the game whether it may lie there and show what it says
var gc = GameController.I;
var f = BindingFlags.NonPublic | BindingFlags.Instance;
CatView kit = null;
foreach (var cv in gc.Cats) if (cv.Def.top && !cv.Placed) { kit = cv; break; }
if (kit == null) return "no waiting kitten";
var b = gc.Board;
string said = "no free square";
for (int x = 0; x < b.W && said == "no free square"; x++)
    for (int z = 0; z < b.H && said == "no free square"; z++)
    {
        if (!b.Free(new Vector2Int(x, z)) || b.occ[x, z] >= 0) continue;
        var cells = kit.CurrentCells(new Vector2Int(x, z), kit.Rot);
        var args = new object[] { cells, kit.Index, -1 };
        var why = typeof(GameController).GetMethod("CanPlaceTop", f).Invoke(gc, args);
        var text = (string)typeof(GameController).GetMethod("PileText", f).Invoke(gc, new object[] { why, kit });
        GameUI.I.Toast(text);
        said = kit.Def.name + " at " + x + "," + z + ": " + why + " -> " + text;
    }
said
