using UnityEngine;
using Pawtchwork;
// a test quilt with every kind of cat on it, placed (demo mode)
var lv = new LevelDef { id = "1-1", title = "Show", tip = "", chapter = 0, paws = 0, rows = new[] { ".......", ".......", ".......", ".......", ".......", ".......", "......." }, cats = new[] {
    new CatDef { name = LevelData.CastNames[3], coat = 3, shape = "T4", solAnchor = new Vector2Int(1, 0), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[14], coat = 14, shape = "I4", solAnchor = new Vector2Int(5, 1), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[2], coat = 2, shape = "O4", solAnchor = new Vector2Int(3, 0), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[8], coat = 8, shape = "P5", solAnchor = new Vector2Int(1, 3), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[0], coat = 0, shape = "L4", solAnchor = new Vector2Int(3, 3), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[1], coat = 1, shape = "I3", solAnchor = new Vector2Int(6, 1), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[4], coat = 4, shape = "S4", solAnchor = new Vector2Int(1, 6), solRot = 1, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[6], coat = 6, shape = "U5", solAnchor = new Vector2Int(5, 4), solRot = 2, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[12], coat = 12, shape = "Z5", solAnchor = new Vector2Int(3, 5), solRot = 3, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[11], coat = 11, shape = "L3", solAnchor = new Vector2Int(5, 5), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[5], coat = 5, shape = "I2", solAnchor = new Vector2Int(0, 1), solRot = 0, wishes = new Wish[0] },
    new CatDef { name = LevelData.CastNames[9], coat = 9, shape = "M1", solAnchor = new Vector2Int(2, 1), solRot = 0, wishes = new Wish[0] } } };
LevelData.DebugLevel = lv;
typeof(GameController).GetMethod("LoadLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(GameController.I, new object[] { 0, true });
"show " + lv.cats.Length
