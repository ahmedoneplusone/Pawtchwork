using System.Reflection;
using UnityEngine;
var gc = Pawtchwork.GameController.I;
var a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
int k = int.Parse(a[0]); float sx = float.Parse(a[1]); float sy = float.Parse(a[2]);
var t = typeof(Pawtchwork.GameController);
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
var cv = gc.Cats[k];
var cam = Camera.main;
string res = "";
if (gc.HeldCat == null)
{
    Vector2 sp = cam.WorldToScreenPoint(cv.Position);
    t.GetField("_pressedCat", bf).SetValue(gc, cv);
    t.GetField("_pressPos", bf).SetValue(gc, sp);
    t.GetMethod("BeginDrag", bf).Invoke(gc, new object[] { cv, sp });
    res += "began ";
}
t.GetMethod("UpdateDrag", bf).Invoke(gc, new object[] { new Vector2(sx, sy) });
res + "held=" + (gc.HeldCat != null ? gc.HeldCat.name : "none") + " valid=" + t.GetField("_previewValid", bf).GetValue(gc)
