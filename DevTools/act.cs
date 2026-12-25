using UnityEngine;
using Pawtchwork;
using System.Reflection;
// start a move on every cat: arg.txt = "Acts timeScale". Acts is one name or a comma list handed out cat by cat
// ("sig" = the cat's signature move, "none" = nothing).
var a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
float ts = a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 1f;
var names = a[0].Split(',');
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
var t = typeof(CatView);
int n = 0;
string said = "";
foreach (var cv in GameController.I.Cats)
{
    string nm = names[n % names.Length];
    n++;
    if (nm == "none") continue;
    Act act = nm == "sig" ? cv.Who.signature : (Act)System.Enum.Parse(typeof(Act), nm);
    t.GetMethod("StartAct", bf).Invoke(cv, new object[] { act });
    t.GetField("_actTarget", bf).SetValue(cv, cv.HeadWorld + new Vector3(1.2f, 0f, 0.4f));
    t.GetField("_awakeT", bf).SetValue(cv, 8f);
    said += " " + cv.Def.name + ":" + act;
}
Time.timeScale = ts;
"timeScale " + ts + said
