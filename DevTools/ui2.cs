using UnityEngine;
using Pawtchwork;
// arg.txt: "lang:xx" (choose a language), "langs" (language list), "daily" (calendar), "map", "mapend", "title", "settings", "closeall"
string a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim();
Time.timeScale = 1f;
string r = a;
if (a.StartsWith("lang:")) { Loc.Choose(a.Substring(5)); r += " -> " + Loc.Current.code; GameUI.I.SendMessage("RefreshTitle", SendMessageOptions.DontRequireReceiver); }
else if (a == "langs") GameUI.I.SendMessage("ShowLanguages", true);
else if (a == "daily") GameUI.I.ShowDaily(true);
else if (a == "unlock") GameUI.I.ShowUnlock(true);
else if (a == "buy") Shop.Buy((ok, m) => { });
else if (a.StartsWith("own:")) { SaveData.FullGame = a == "own:1"; }
else if (a.StartsWith("level:")) GameController.I.StartLevel(int.Parse(a.Substring(6)));
else if (a == "title") GameController.I.GoToTitle();
else if (a == "settings") GameUI.I.ShowSettings(true);
else if (a == "show") GameUI.I.ShowCatShow(true);
else if (a == "studio") GameUI.I.ShowStudio(true);
else if (a == "home") GameController.I.GoHome();
else if (a == "homeleave") GameController.I.LeaveHome();
else if (a == "decor") GameUI.I.ShowDecor(true);
else if (a == "decorclose") GameUI.I.ShowDecor(false);
else if (a.StartsWith("homestars:")) { HomeDecor.StarsOverride = int.Parse(a.Substring(10)); r += " stars " + HomeDecor.Stars; }
else if (a == "studiostart") GameController.I.StartStudio();
else if (a == "photo") GameController.I.StudioPhoto();
else if (a == "pause") GameController.I.Pause();
else if (a == "leavestudio") GameController.I.LeaveStudio();
else if (a == "state") r += " -> " + GameController.I.Current + " level " + GameController.I.LevelIndex + " studio " + GameController.I.IsStudio + " home " + GameController.I.HomeView + " timeScale " + Time.timeScale;
else if (a == "resume") GameController.I.Resume();
else if (a.StartsWith("studioset:")) { var p = a.Substring(10).Split(':'); SaveData.StudioPlace = int.Parse(p[0]); SaveData.StudioTime = int.Parse(p[1]); var l = new System.Collections.Generic.List<int>(); foreach (var s in p[2].Split(',')) l.Add(int.Parse(s)); SaveData.SetStudioCats(l); r += " -> " + GameController.StudioPlace + "/" + GameController.StudioTime + " cats " + l.Count; }
else if (a == "showclose") GameUI.I.ShowCatShow(false);
else if (a == "showplay") GameController.I.StartShow();
else if (a.StartsWith("showfake:")) { int w0 = GameController.ShowWeek(System.DateTime.Now); var st = a.Substring(9).Split(','); for (int i = 0; i < st.Length; i++) SaveData.MarkShow(w0 - 1 - i, int.Parse(st[i])); r += " marked " + st.Length; }
else if (a == "showreset") { int w0 = GameController.ShowWeek(System.DateTime.Now); for (int i = 0; i <= w0; i++) PlayerPrefs.DeleteKey("paw.show." + i); }
else if (a == "closeall") { GameUI.I.ShowSettings(false); GameUI.I.ShowDaily(false); GameUI.I.ShowUnlock(false); GameUI.I.ShowOwnCat(false); GameUI.I.ShowCatShow(false); }
else if (a == "map" || a == "mapend" || a == "maptop")
{
    GameController.I.GoToLevelSelect();
    foreach (var sr in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>())
        if (a != "map" && sr.gameObject.activeInHierarchy) { Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = a == "mapend" ? 0f : 1f; r += " scrolled " + sr.name; }
}
r
