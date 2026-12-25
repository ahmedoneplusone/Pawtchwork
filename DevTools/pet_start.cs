using System.Reflection;
using UnityEngine;
using Pawtchwork;
// press and hold the first waiting cat (or arg "placed": the first cat on the quilt) through the controller's own
// touch handlers, stroking a little, for the number of seconds in arg.txt (e.g. "6" or "6 placed")
var gc = GameController.I;
string[] a = System.IO.File.ReadAllText(@"D:\Unity\_pawtools\arg.txt").Trim().Split(' ');
float hold = float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture);
bool wantPlaced = a.Length > 1 && a[1] == "placed";
CatView cat = null;
foreach (var c in gc.Cats) if (c.Placed == wantPlaced && !c.Held) { cat = c; break; }
string r;
if (cat == null) r = "no cat";
else
{
    var bf = BindingFlags.NonPublic | BindingFlags.Instance;
    var press = typeof(GameController).GetMethod("OnPress", bf);
    var move = typeof(GameController).GetMethod("OnMove", bf);
    var release = typeof(GameController).GetMethod("OnRelease", bf);
    Vector3 s3 = gc.Cam.WorldToScreenPoint(cat.Position);
    Vector2 sp = new Vector2(s3.x, s3.y);
    System.Collections.IEnumerator Run()
    {
        press.Invoke(gc, new object[] { sp });
        float t = 0f;
        while (t < hold)
        {
            t += Time.unscaledDeltaTime;
            move.Invoke(gc, new object[] { sp + new Vector2(Mathf.Sin(t * 3f) * 12f, 0f) });
            yield return null;
        }
        release.Invoke(gc, new object[] { sp });
    }
    gc.StartCoroutine(Run());
    r = "petting " + cat.name + " at " + sp + " for " + hold;
}
r
