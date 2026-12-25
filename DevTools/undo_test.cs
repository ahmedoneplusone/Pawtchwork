using Pawtchwork;
// arg.txt: "hint", "undo" or "state"
var gc = GameController.I;
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
if (a == "hint") gc.Hint();
else if (a == "undo") gc.Undo();
string r = a + " -> ";
foreach (var c in gc.Cats) r += c.name.Replace("Cat_", "") + (c.Placed ? "@" + c.Anchor + "r" + c.Rot : "~r" + c.Rot) + " ";
r + "| paws " + gc.Board.pawsLeft + " | canUndo " + gc.CanUndo + " | state " + gc.Current
