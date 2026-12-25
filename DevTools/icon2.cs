using UnityEngine;
using Pawtchwork;
// icon render, step 2. arg2.txt: "pitch,fov,span,dx,dz" (span = how many squares the picture is wide)
string[] a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg2.txt").Trim().Split(',');
float pitch = float.Parse(a[0]), fov = float.Parse(a[1]), span = float.Parse(a[2]), dx = float.Parse(a[3]), dz = float.Parse(a[4]);
var gc = GameController.I;
var fl = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var cats = gc.Cats;
string r = "cats " + cats.Count;
var hero = cats[0];
if (!hero.Placed)
{
    typeof(GameController).GetMethod("Place", fl).Invoke(gc, new object[] { hero, hero.Def.solAnchor, hero.Def.solRot, false });
    r += " placed";
}
for (int i = 1; i < cats.Count; i++) cats[i].gameObject.SetActive(false);
hero.ShowBubbles(false);
var aw = typeof(CatView).GetField("_awakeT", fl); if (aw != null) aw.SetValue(hero, 300f); else r += " (no _awakeT)";
foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.renderMode != RenderMode.WorldSpace) c.enabled = false;
foreach (var t in hero.GetComponentsInChildren<TMPro.TMP_Text>(true)) t.gameObject.SetActive(false);
var cam = Camera.main;
// the 2x2 block the hero and its plush fill: squares (1,1)..(2,2) of a 4x4 quilt = the middle of the quilt
Vector3 focus = new Vector3(dx, 0.15f, dz);
cam.fieldOfView = fov;
Quaternion rot = Quaternion.Euler(pitch, 0f, 0f);
// the picture is the square in the middle of a portrait screen: its width is the screen's width
float dist = (span * 0.5f) / (Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * cam.aspect);
cam.transform.rotation = rot;
cam.transform.position = focus - rot * Vector3.forward * dist;
r + " cam " + cam.transform.position + " hero " + hero.transform.position + " screen " + Screen.width + "x" + Screen.height
