using UnityEngine;
using Pawtchwork;
// a close look at four members of the cast: arg.txt = "first [shape] [toys]" (first coat index; shape default I3; toys 1 = each brings its toy)
var a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
int first = int.Parse(a[0]);
string shape = a.Length > 1 ? a[1] : "I3";
bool toys = a.Length > 2 && a[2] == "1";
var cats = new CatDef[4];
for (int i = 0; i < 4; i++)
{
    int coat = (first + i) % 14;
    cats[i] = new CatDef { name = LevelData.CastNames[coat], coat = coat, shape = shape, solAnchor = new Vector2Int(i, 1), solRot = 0, wishes = new Wish[0] };
    if (toys) cats[i].Toy(0, -2);
}
string[] rows = toys ? new[] { "....", "....", "....", "...." } : new[] { "....", "....", "...." };
var def = new LevelDef { id = "4-1", title = "The Cast", chapter = 4, paws = 0, tip = "", rows = rows, cats = cats };
LevelData.All[30] = def;
GameController.I.StartLevel(30);
"cast of four from " + first
