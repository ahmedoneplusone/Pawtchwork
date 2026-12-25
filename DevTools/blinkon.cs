using UnityEngine;
var logo = GameObject.Find("Logo");
if (logo == null) return "no logo";
var b = logo.transform.Find("Blink");
if (b == null) return "no blink child";
// hold the eyes shut so a capture can check the patch lines up (the title's own timer would reopen them)
var ui = Pawtchwork.GameUI.I;
var f = typeof(Pawtchwork.GameUI).GetField("_logoBlinkTimer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var f2 = typeof(Pawtchwork.GameUI).GetField("_logoBlinkT", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
f.SetValue(ui, 9999f); f2.SetValue(ui, -1f);
b.gameObject.SetActive(true);
var rt = (RectTransform)b;
var lr = (RectTransform)logo.transform;
return "blink on; logo rect " + lr.rect.size + " at " + lr.anchoredPosition + "; blink rect " + rt.rect.size + " verts wave=" + (logo.GetComponent<Pawtchwork.UiWave>() != null);
