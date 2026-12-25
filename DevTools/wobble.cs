using System.Collections;
using System.Reflection;
using UnityEngine;
var gc = Pawtchwork.GameController.I;
var t = typeof(Pawtchwork.GameController);
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
var upd = t.GetMethod("UpdateDrag", bf);
var ct = typeof(Pawtchwork.CatView);
var lagF = ct.GetField("_lag", bf);
var log = new System.Text.StringBuilder();
IEnumerator Run()
{
    for (int f = 0; f < 40; f++)
    {
        float u = f / 39f;
        Vector2 p = Vector2.Lerp(new Vector2(170, 760), new Vector2(900, 760), Mathf.SmoothStep(0f, 1f, u));
        upd.Invoke(gc, new object[] { p });
        if (f == 20) ScreenCapture.CaptureScreenshot(@"D:\Unity\Pawtchwork\Screenshots\wob_mid.png");
        if (gc.HeldCat != null) log.Append(((Vector3)lagF.GetValue(gc.HeldCat)).x.ToString("0.00") + " ");
        yield return null;
    }
    for (int f = 0; f < 30; f++)
    {
        if (f == 3) ScreenCapture.CaptureScreenshot(@"D:\Unity\Pawtchwork\Screenshots\wob_stop.png");
        if (gc.HeldCat != null) log.Append("|" + ((Vector3)lagF.GetValue(gc.HeldCat)).x.ToString("0.00"));
        yield return null;
    }
    System.IO.File.WriteAllText(@"D:\Unity\_pawtools\wob_log.txt", log.ToString());
}
gc.StartCoroutine(Run());
"started"
