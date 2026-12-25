using UnityEngine;
using Pawtchwork;
// icon render, step 3: cut the hero out. arg.txt: "black" or "white". Freezes time, hides everything that is not the
// hero cat and clears the camera to one flat colour. Two captures (black, white) give the picture and its transparency.
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
var hero = GameController.I.Cats[0];
Time.timeScale = 0f;
int hidden = 0;
foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
    if (r.enabled && !r.transform.IsChildOf(hero.transform)) { r.enabled = false; hidden++; }
var cam = Camera.main;
cam.clearFlags = CameraClearFlags.SolidColor;
cam.backgroundColor = a == "white" ? Color.white : Color.black;
a + " hidden " + hidden
