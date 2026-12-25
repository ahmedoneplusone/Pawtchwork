using Pawtchwork;
using UnityEngine;
// house rules test quilts (chapter 12 visuals): arg7.txt = box | bottle | tide | wind | futon | warm | sparks | off
string rule = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg7.txt").Trim();
CatDef C(int coat, string shape, int ax, int az, int rot, params Wish[] w) => new CatDef { name = LevelData.CastNames[coat], coat = coat, shape = shape, solAnchor = new Vector2Int(ax, az), solRot = rot, wishes = w };
Wish W(WishType t) => new Wish(t);
LevelDef L(Place p, string[] rows, string[] marks, params CatDef[] cats) => new LevelDef { id = "T-" + rule, title = "Test " + rule, chapter = 12, paws = 0, tip = "", rows = rows, cats = cats, marks = marks, place = (int)p };
string[] four = { "....", "....", "....", "...." };
LevelDef def = null;
switch (rule)
{
    case "box": def = L(Place.Den, four, new[] { "AA..", "AA..", "....", "...." }, C(0, "O4", 0, 2, 0, W(WishType.Box)), C(5, "O4", 2, 2, 0), C(2, "I4", 1, 1, 1), C(9, "I4", 1, 0, 1)); break;
    case "bottle": def = L(Place.Bedroom, four, new[] { "....", "....", ".oo.", "...." }, C(3, "I4", 1, 1, 1), C(4, "I4", 1, 0, 1), C(6, "I4", 1, 2, 1), C(7, "I4", 1, 3, 1)); break;
    case "tide": def = L(Place.Beach, four, new[] { "wwww", ".w..", "....", "...." }, C(0, "I4", 0, 2, 2), C(1, "I4", 1, 2, 2), C(2, "I4", 2, 2, 2), C(3, "I4", 3, 2, 2)); break;
    case "wind": def = L(Place.Picnic, new[] { ".....", ".....", ".....", "....." }, new[] { "v...v", ".....", ".....", "v...v" }, C(0, "I5", 2, 0, 1), C(8, "I5", 2, 1, 1), C(10, "I5", 2, 2, 1), C(12, "I5", 2, 3, 1)); break;
    case "futon": def = L(Place.Tatami, four, new[] { "1122", "1122", "1122", "1122" }, C(0, "O4", 0, 0, 0), C(4, "O4", 0, 2, 0), C(6, "I4", 2, 1, 0), C(7, "I4", 3, 1, 0)); break;
    case "warm": def = L(Place.Cabin, four, new[] { ".hh.", "....", "....", "...." }, C(0, "I4", 1, 3, 1, W(WishType.Warm)), C(1, "I4", 1, 2, 1, W(WishType.Cool)), C(2, "I4", 1, 1, 1), C(3, "I4", 1, 0, 1)); break;
    case "sparks": def = L(Place.Campfire, four, new[] { "..kk", "...k", "....", "...." }, C(0, "I4", 1, 3, 1), C(1, "I4", 1, 2, 1), C(2, "I4", 1, 1, 1), C(3, "I4", 1, 0, 1)); break;
    case "pile": def = L(Place.Den, four, null, C(0, "I4", 1, 0, 1), C(5, "I4", 1, 1, 1), C(2, "I4", 1, 2, 1), C(9, "I4", 1, 3, 1),
        C(0, "M1", 2, 0, 0, new Wish(WishType.Friend, 0)).Kit(0).Top(), C(5, "I2", 1, 1, 1, new Wish(WishType.Friend, 1)).Kit(1).Top()); break;
}
LevelData.DebugLevel = def;
if (def != null) GameController.I.StartLevel(2);
"debug level " + (def != null ? def.id : "off")
