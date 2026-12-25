using System.Reflection;
using UnityEngine;
var gc = Pawtchwork.GameController.I;
var t = typeof(Pawtchwork.GameController);
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
if (gc.HeldCat != null) t.GetMethod("CancelDrag", bf).Invoke(gc, null);
var tags = Object.FindObjectsByType<Pawtchwork.WishTag>(FindObjectsSortMode.None);
string r = "tags=" + tags.Length;
foreach (var wt in tags)
{
    if (wt.Cat == null || !wt.gameObject.activeInHierarchy) continue;
    t.GetMethod("ShowWish", bf).Invoke(gc, new object[] { wt });
    r += " shown for " + wt.Cat.name;
    break;
}
r
