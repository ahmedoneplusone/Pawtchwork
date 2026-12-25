using System.Reflection;
using Pawtchwork;
// arg.txt: "settings" | "about" | "close" | "left:1" / "left:0" | "big:1" / "big:0"
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
var ui = GameUI.I;
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
string r = a;
if (a == "settings") ui.ShowSettings(true);
else if (a == "about") typeof(GameUI).GetMethod("ShowAbout", bf).Invoke(ui, new object[] { true });
else if (a == "close") { ui.CloseOpenPanel(); ui.CloseOpenPanel(); }
else if (a.StartsWith("left:")) { SaveData.LeftHanded = a.EndsWith("1"); typeof(GameUI).GetMethod("ApplyHanded", bf).Invoke(ui, null); }
else if (a.StartsWith("big:")) { SaveData.BigText = a.EndsWith("1"); typeof(GameUI).GetMethod("ApplyTextScale", bf).Invoke(ui, new object[] { true }); }
r + " ok"
