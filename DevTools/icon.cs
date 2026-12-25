using UnityEngine;
using Pawtchwork;
using System.Reflection;
// icon photo studio. arg.txt:
//   "setup:<coat>:<toyKind>:<levelIndex>:<eye>"  put a 3x3 quilt with one big corner-shaped cat and its plush in place of that level and start it
//   "pose:<pitch>:<dist>:<yaw>:<dx>:<dz>"         put the cat on the quilt, hide the screen furniture and aim the camera
//   "show"                                        bring the screen furniture back
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
var p = a.Split(':');
string r = a;
var gc = GameController.I;
var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
if (p[0] == "setup")
{
    int coat = int.Parse(p[1]); var toy = (ToyKind)System.Enum.Parse(typeof(ToyKind), p[2]); int idx = int.Parse(p[3]);
    float eye = float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture);
    var who = Cast.Of(coat);
    who.eyeSize = eye; who.sparkle = 1f; who.lid = 0f; who.lidTilt = 0f; who.lowerLid = 0f; who.brow = 0f; who.restL = Vector2.zero; who.restR = Vector2.zero;
    bool small = p.Length > 5 && (p[5] == "L3" || p[5] == "I2");
    var hero = p.Length > 5 && p[5] == "I2"
        ? new CatDef { name = who.name, coat = coat, shape = "I2", solAnchor = new Vector2Int(0, 0), solRot = 0, wishes = new Wish[0] }.Toy(1, 0, toy)
        : small
        ? new CatDef { name = who.name, coat = coat, shape = "L3", solAnchor = new Vector2Int(0, 0), solRot = 0, wishes = new Wish[0] }.Toy(1, 1, toy)
        : new CatDef { name = who.name, coat = coat, shape = "V5", solAnchor = new Vector2Int(1, 0), solRot = 0, wishes = new Wish[0] }.Toy(0, 1, toy);
    var extra = new CatDef { name = "x", coat = (coat + 5) % 14, shape = "M1", solAnchor = new Vector2Int(2, 2), solRot = 0, wishes = new Wish[0] };
    var def = new LevelDef { id = LevelData.All[idx].id, title = "", tip = "", chapter = LevelData.All[idx].chapter, paws = 0, rows = small ? new[] { ".s", ".." } : new[] { ".ss", "..s", "..." }, cats = new[] { hero } };
    LevelData.All[idx] = def;
    SaveData.FullGame = true;
    Time.timeScale = 1f;
    gc.StartLevel(idx);
    r += " started " + def.id;
}
else if (p[0] == "pose")
{
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    float pitch = float.Parse(p[1], ci), dist = float.Parse(p[2], ci), yaw = float.Parse(p[3], ci), dx = float.Parse(p[4], ci), dz = float.Parse(p[5], ci);
    var cats = gc.Cats;
    var cv = cats[0];
    if (!cv.Placed)
    {
        var place = typeof(GameController).GetMethod("PlaceInstant", bf);
        place.Invoke(gc, new object[] { cv, cv.Def.solAnchor, cv.Def.solRot });
    }
    foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
    foreach (var t in Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsSortMode.None)) t.gameObject.SetActive(false);
    cv.ShowBubbles(false);
    var cam = Camera.main;
    Vector3 centre = cv.transform.TransformPoint(new Vector3(dx, 0.15f, 1f + dz));
    var rot = Quaternion.Euler(pitch, yaw, 0f);
    cam.transform.rotation = rot;
    cam.transform.position = centre - rot * Vector3.forward * dist;
    r += " placed=" + cv.Placed + " centre " + centre + " scale " + cv.transform.lossyScale.x;
}
else if (p[0] == "show")
{
    foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = true;
}
r
