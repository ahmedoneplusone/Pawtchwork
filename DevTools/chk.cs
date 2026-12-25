using Pawtchwork;
var t = typeof(GameController);
string r = "Undo:" + (t.GetMethod("Undo") != null) + " SetPetting:" + (typeof(CatView).GetMethod("SetPetting") != null) + " Purr:" + (typeof(Haptics).GetMethod("Purr") != null);
Loc.Choose("de");
r += " de:" + Loc.T("Press and hold me to pet me!");
Loc.Choose("en");
r
