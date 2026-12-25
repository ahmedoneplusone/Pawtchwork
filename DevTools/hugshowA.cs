using UnityEngine;
using Pawtchwork;
// a test quilt: every single plush, hugged at the chest, in all four turns (demo mode: every cat placed)
var lv = new LevelDef { id = "1-1", title = "Hugs", tip = "", chapter = 0, paws = 0, rows = new[] { ".......", ".......", ".......", ".......", ".......", ".......", "......." }, cats = new[] {
    new CatDef { name = LevelData.CastNames[8], coat = 8, shape = "I2", solAnchor = new Vector2Int(3, 4), solRot = 0, wishes = new Wish[0], toy = ToyKind.Sock, toyCell = new Vector2Int(1, 0) },
    new CatDef { name = LevelData.CastNames[2], coat = 2, shape = "I2", solAnchor = new Vector2Int(5, 3), solRot = 1, wishes = new Wish[0], toy = ToyKind.Cushion, toyCell = new Vector2Int(-1, 0) },
    new CatDef { name = LevelData.CastNames[5], coat = 5, shape = "I2", solAnchor = new Vector2Int(5, 1), solRot = 2, wishes = new Wish[0], toy = ToyKind.Book, toyCell = new Vector2Int(1, 0) },
    new CatDef { name = LevelData.CastNames[7], coat = 7, shape = "I2", solAnchor = new Vector2Int(4, 6), solRot = 3, wishes = new Wish[0], toy = ToyKind.Doughnut, toyCell = new Vector2Int(-1, 0) },
    new CatDef { name = LevelData.CastNames[10], coat = 10, shape = "I2", solAnchor = new Vector2Int(0, 0), solRot = 0, wishes = new Wish[0], toy = ToyKind.Slipper, toyCell = new Vector2Int(1, 0) },
    new CatDef { name = LevelData.CastNames[11], coat = 11, shape = "I2", solAnchor = new Vector2Int(0, 4), solRot = 1, wishes = new Wish[0], toy = ToyKind.Fish, toyCell = new Vector2Int(-1, 0) },
    new CatDef { name = LevelData.CastNames[0], coat = 0, shape = "I2", solAnchor = new Vector2Int(1, 6), solRot = 2, wishes = new Wish[0], toy = ToyKind.Teddy, toyCell = new Vector2Int(1, 0) },
    new CatDef { name = LevelData.CastNames[9], coat = 9, shape = "I2", solAnchor = new Vector2Int(1, 2), solRot = 3, wishes = new Wish[0], toy = ToyKind.Bunny, toyCell = new Vector2Int(-1, 0) },
    new CatDef { name = LevelData.CastNames[12], coat = 12, shape = "I2", solAnchor = new Vector2Int(4, 2), solRot = 0, wishes = new Wish[0], toy = ToyKind.Rock, toyCell = new Vector2Int(1, 0) },
    new CatDef { name = LevelData.CastNames[6], coat = 6, shape = "I2", solAnchor = new Vector2Int(2, 3), solRot = 1, wishes = new Wish[0], toy = ToyKind.Mouse, toyCell = new Vector2Int(-1, 0) },
    new CatDef { name = LevelData.CastNames[4], coat = 4, shape = "I2", solAnchor = new Vector2Int(3, 2), solRot = 2, wishes = new Wish[0], toy = ToyKind.Blanket, toyCell = new Vector2Int(1, 0) },
    new CatDef { name = LevelData.CastNames[1], coat = 1, shape = "I2", solAnchor = new Vector2Int(6, 5), solRot = 3, wishes = new Wish[0], toy = ToyKind.NightLight, toyCell = new Vector2Int(-1, 0) },
    new CatDef { name = LevelData.CastNames[3], coat = 3, shape = "I2", solAnchor = new Vector2Int(2, 0), solRot = 0, wishes = new Wish[0], toy = ToyKind.YarnBall, toyCell = new Vector2Int(1, 0) } } };
LevelData.DebugLevel = lv;
typeof(GameController).GetMethod("LoadLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(GameController.I, new object[] { 0, true });
"hugs " + lv.cats.Length
