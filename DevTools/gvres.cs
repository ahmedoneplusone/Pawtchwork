using UnityEngine;
using UnityEditor;
// set the Game view to the size in arg.txt ("w h"), e.g. "1800 2000"
var a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\gvres.txt").Trim().Split(' ');
uint w = uint.Parse(a[0]), h = uint.Parse(a[1]);
PlayModeWindow.SetCustomRenderingResolution(w, h, "test" + w + "x" + h);
"game view " + w + "x" + h + " now " + Screen.width + "x" + Screen.height
