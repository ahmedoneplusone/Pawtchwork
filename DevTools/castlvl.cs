using UnityEngine;
using Pawtchwork;
// a look-book level: the whole cast, three squares each, waiting below a 7 x 6 quilt. It replaces slot 39 for this session only.
var cats = new CatDef[14];
for (int i = 0; i < 14; i++)
    cats[i] = new CatDef { name = LevelData.CastNames[i], coat = i, shape = "I3", solAnchor = new Vector2Int(i % 7, i < 7 ? 4 : 1), solRot = 0, wishes = new Wish[0] };
var def = new LevelDef { id = "4-10", title = "The Cast", chapter = 4, paws = 0, tip = "", rows = new[] { ".......", ".......", ".......", ".......", ".......", "......." }, cats = cats };
LevelData.All[39] = def;
GameController.I.StartLevel(39);
"cast level started"
