using UnityEngine;
using UnityEngine.UI;
using Pawtchwork;
// arg.txt: "<lang> <scroll 0..1>" (e.g. "ja 0" = Japanese, scrolled to the end) or "close"
string[] a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
string r;
if (a[0] == "close") { GameUI.I.ShowAlbum(false); Loc.Choose("en"); r = "closed"; }
else
{
    Loc.Choose(a[0]);
    GameUI.I.ShowAlbum(true);
    float pos = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 1f;
    r = "album " + Loc.Current.code;
    foreach (var sr in Object.FindObjectsByType<ScrollRect>())
        if (sr.gameObject.activeInHierarchy && sr.transform.parent != null && sr.transform.parent.name == "Card")
        { Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = pos; r += " scrolled to " + pos; }
}
r
