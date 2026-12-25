using UnityEngine;
using Pawtchwork;
using System.Reflection;
// finish the level with the hint button but pretend no hint was used, to see the bonus chip and the three-star sheet
var gc = GameController.I;
var fl = BindingFlags.Instance | BindingFlags.NonPublic;
var fh = typeof(GameController).GetField("_hintsUsed", fl);
var fb = typeof(GameController).GetField("_bonusLost", fl);
int n = gc.Cats.Count + 4;
for (int i = 0; i < n && gc.Current == GameController.State.Playing; i++) { fh.SetValue(gc, 0); if (fb != null) fb.SetValue(gc, false); gc.Hint(); }
fh.SetValue(gc, 0);
"level=" + gc.Level.id + " state=" + gc.Current + " hints=" + fh.GetValue(gc) + " bonusWish=" + gc.Level.HasBonusWish
