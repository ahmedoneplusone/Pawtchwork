using System.Reflection;
using UnityEngine;
var gc = Pawtchwork.GameController.I;
var h = gc.HeldCat;
if (h == null) return "none held";
var ct = typeof(Pawtchwork.CatView);
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
"lag=" + ct.GetField("_lag", bf).GetValue(h) + " droop=" + ct.GetField("_droop", bf).GetValue(h) + " pos=" + ct.GetField("_pos", bf).GetValue(h) + " frame=" + Time.frameCount
