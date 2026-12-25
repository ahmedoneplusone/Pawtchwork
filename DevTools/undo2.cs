using System.Reflection;
using UnityEngine;
using Pawtchwork;
// tidy one spot through the controller's own tap handler, then undo it; report the board each time
var gc = GameController.I;
var tap = typeof(GameController).GetMethod("HandleTap", BindingFlags.NonPublic | BindingFlags.Instance);
string Board() { int n = 0; for (int x = 0; x < gc.Board.W; x++) for (int z = 0; z < gc.Board.H; z++) if (gc.Board.tidied[x, z]) n++; return "tidied " + n + " paws " + gc.Board.pawsLeft + " canUndo " + gc.CanUndo; }
string r = "start: " + Board();
TapTag clutter = null;
foreach (var t in Object.FindObjectsByType<TapTag>(FindObjectsSortMode.None)) if (t.Kind == TapKind.Clutter && t.gameObject.activeInHierarchy) { clutter = t; break; }
if (clutter == null) r += " | no clutter";
else
{
    tap.Invoke(gc, new object[] { clutter });
    r += " | after tidy: " + Board();
    gc.Undo();
    r += " | after undo: " + Board();
}
r
