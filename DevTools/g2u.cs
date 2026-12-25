using Pawtchwork;
using UnityEngine;
using System.Reflection;
// the toast a moment later (still up, not hidden by the title reload?)
var f = BindingFlags.NonPublic | BindingFlags.Instance;
var toast = (RectTransform)typeof(GameUI).GetField("_toast", f).GetValue(GameUI.I);
var tt = (TMPro.TMP_Text)typeof(GameUI).GetField("_toastText", f).GetValue(GameUI.I);
"toast active " + toast.gameObject.activeInHierarchy + " text '" + tt.text + "' t " + Time.realtimeSinceStartup.ToString("0.0")
