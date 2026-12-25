using UnityEngine;
using System.Reflection;
using Pawtchwork;
// arg.txt: "place" = put the coached cat (index 1) on the blanket as it is turned; "turn" = tap it; "state" = report
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
var gc = GameController.I;
var cv = gc.Cats.Count > 1 ? gc.Cats[1] : null;
var flags = BindingFlags.Instance | BindingFlags.NonPublic;
string r = a + ": ";
if (cv == null) r += "no cat";
else if (a == "place")
{
    bool done = false;
    for (int x = 0; x < gc.Board.W && !done; x++)
        for (int z = 0; z < gc.Board.H && !done; z++)
        {
            var anchor = new Vector2Int(x, z);
            var cells = cv.CurrentCells(anchor, cv.Rot);
            if (!gc.Board.CanPlace(cells, cv.Index)) continue;
            typeof(GameController).GetMethod("Place", flags).Invoke(gc, new object[] { cv, anchor, cv.Rot, true });
            r += "placed at " + anchor + " rot " + cv.Rot + " (right rot " + cv.Def.solRot + ")";
            done = true;
        }
    if (!done) r += "no room";
}
else if (a == "turn")
{
    typeof(GameController).GetMethod("RotateCat", flags).Invoke(gc, new object[] { cv });
    r += "rot now " + cv.Rot + " (right " + cv.Def.solRot + ")";
}
r += " | coach on cat=" + GameUI.I.CoachOn(cv) + " showing=" + GameUI.I.CoachShowing + " state=" + gc.Current;
r
