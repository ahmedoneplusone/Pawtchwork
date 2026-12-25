using UnityEngine;
using Pawtchwork;
// icon render, step 1 (play mode). arg.txt: "coat,toy,levelIndex,shape,toyX,toyZ[,toy2X,toy2Z]"
// swaps the given level for a one-hero quilt and starts it; icon2.cs then sets the hero down and aims the camera
string[] a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(',');
int coat = int.Parse(a[0]); var toy = (ToyKind)System.Enum.Parse(typeof(ToyKind), a[1]); int idx = int.Parse(a[2]);
string shape = a.Length > 3 ? a[3] : "L3"; int tx = a.Length > 4 ? int.Parse(a[4]) : 1, tz = a.Length > 5 ? int.Parse(a[5]) : 1;
SaveData.FullGame = true;
var who = Cast.All[coat];
who.eyeSize = Mathf.Max(who.eyeSize, 1.5f); who.sparkle = 1f; who.lid = 0f; who.lidTilt = 0f; who.lowerLid = 0f; who.pupil = Mathf.Max(who.pupil, 1.05f); who.blush = 1.3f;
who.restL = new Vector2(0f, 0.04f); who.restR = new Vector2(0f, 0.04f); who.brow = 0f;
var old = LevelData.All[idx];
var hero = new CatDef { name = LevelData.CastNames[coat], coat = coat, shape = shape, solAnchor = new Vector2Int(1, 1), solRot = 0, wishes = new Wish[0], toy = toy, toyCell = new Vector2Int(tx, tz) };
if (a.Length > 7) { hero.hasToy2 = true; hero.toy2Cell = new Vector2Int(int.Parse(a[6]), int.Parse(a[7])); }
var extra = new CatDef { name = LevelData.CastNames[(coat + 3) % 14], coat = (coat + 3) % 14, shape = "L3", solAnchor = new Vector2Int(0, 0), solRot = 0, wishes = new Wish[0] };
LevelData.All[idx] = new LevelDef { id = old.id, title = old.title, chapter = old.chapter, paws = 0, tip = "", rows = new[] { "....", "....", "....", "...." }, cats = new[] { hero, extra } };
Time.timeScale = 1f;
GameController.I.StartLevel(idx);
"started " + old.id + " coat " + coat + " " + who.name + " toy " + toy
