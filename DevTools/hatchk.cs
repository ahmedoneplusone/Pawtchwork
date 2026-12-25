using Pawtchwork;
using UnityEngine;
string r = "";
var cam = GameController.I.Cam;
foreach (var cv in GameController.I.Cats)
{
    if (cv.Def.coat != 2 && cv.Def.coat != 4) continue;
    foreach (var t in cv.GetComponentsInChildren<Transform>(true))
    {
        if (t.name != "Hat" && t.name != "Head" && t.name != "Accessory") continue;
        var sp = cam.WorldToScreenPoint(t.position);
        var mr = t.GetComponent<MeshRenderer>();
        r += cv.Def.coat + ":" + t.name + " screen(" + sp.x.ToString("0") + "," + (Screen.height - sp.y).ToString("0") + ") y=" + t.position.y.ToString("0.00") + " up=" + t.up.ToString("0.0") + (mr != null ? " mr=" + mr.enabled + "/" + (mr.sharedMaterial != null ? mr.sharedMaterial.name : "null") : "") + " | ";
    }
}
r
