using Pawtchwork;
using UnityEngine;
using System.Reflection;
// a house rule saying no: put a waiting cat's head on the wet towel (12-3) and ask the game why it may not lie there
var gc = GameController.I;
var f = BindingFlags.NonPublic | BindingFlags.Instance;
CatView cat = null;
foreach (var cv in gc.Cats) if (!cv.Placed && cv.BodyCount >= 3) { cat = cv; break; }
var b = gc.Board;
// find an anchor and turn where the squares are free but the head lands on a wet square
string found = "none";
for (int r = 0; r < 4 && found == "none"; r++)
    for (int x = 0; x < b.W && found == "none"; x++)
        for (int z = 0; z < b.H && found == "none"; z++)
        {
            var cells = cat.CurrentCells(new Vector2Int(x, z), r);
            var why = (Board.Rule)typeof(GameController).GetMethod("RuleOnly", f).Invoke(gc, new object[] { cells, cat.Index, cat.BodyCount });
            if (why != Board.Rule.None) { found = cat.Def.name + " at " + x + "," + z + " turn " + r + ": " + why; GameUI.I.Toast(GameUI.RuleText(why)); }
        }
found
