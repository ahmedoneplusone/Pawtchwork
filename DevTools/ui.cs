using UnityEngine;
using Pawtchwork;
// open a menu screen: arg.txt = "select" (level list, scrolled to the end), "selecttop", "settings" or "title"
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
Time.timeScale = 1f;
string r = a;
if (a == "title") GameController.I.GoToTitle();
else if (a == "settings") { if (GameController.I.Current != GameController.State.Title) { GameController.I.GoToTitle(); r += " (went to title first: run again)"; } else GameUI.I.ShowSettings(true); }
else
{
    GameController.I.GoToLevelSelect();
    var sr = Object.FindFirstObjectByType<UnityEngine.UI.ScrollRect>();
    if (sr != null) { Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = a == "select" ? 0f : 1f; r += " scrolled"; }
}
r
