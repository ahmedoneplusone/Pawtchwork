using UnityEngine;
using Pawtchwork;
// test of the new reactions. arg.txt: "love" (put the cat with a friend wish down, then pretend its friend is in the hand),
// "no" (that cat says no), "dizzy", "free" (let go)
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
var gc = GameController.I;
var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var cats = gc.Cats;
CatView lover = null; int friend = -1;
foreach (var c in cats) foreach (var w in c.Def.wishes) if (w.type == WishType.Friend && lover == null) { lover = c; friend = w.other; }
string r = a + " lover " + (lover != null ? lover.Def.name : "none") + " friend " + friend;
var heldF = typeof(GameController).GetField("_held", fl);
if (lover != null)
{
    if (a == "love")
    {
        if (!lover.Placed) typeof(GameController).GetMethod("Place", fl).Invoke(gc, new object[] { lover, lover.Def.solAnchor, lover.Def.solRot, false });
        heldF.SetValue(gc, cats[friend]);
    }
    else if (a == "no") { heldF.SetValue(gc, null); lover.SayNo(); }
    else if (a == "dizzy") { heldF.SetValue(gc, null); lover.React(Act.Dizzy, lover.HeadWorld); }
    else if (a == "free") heldF.SetValue(gc, null);
    // look straight down at the cat
    var cam = Camera.main; cam.fieldOfView = 24f;
    Quaternion rot = Quaternion.Euler(70f, 0f, 0f);
    Vector3 focus = lover.HeadWorld; focus.y = 0.2f;
    cam.transform.rotation = rot; cam.transform.position = focus - rot * Vector3.forward * (1.6f / (Mathf.Tan(12f * Mathf.Deg2Rad) * cam.aspect));
}
r
