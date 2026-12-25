using System.Reflection;
using Pawtchwork;
// what each cat is doing right now (its current move)
var f = typeof(CatView).GetField("_act", BindingFlags.NonPublic | BindingFlags.Instance);
string r = "";
foreach (var c in GameController.I.Cats) r += c.name.Replace("Cat_", "") + ":" + f.GetValue(c) + (c.Petting ? "(petted)" : "") + " ";
r
