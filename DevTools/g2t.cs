using Pawtchwork;
using UnityEngine;
using System.Reflection;
// save the own cat again through the creator and report the toast right away
var ui = GameUI.I;
var f = BindingFlags.NonPublic | BindingFlags.Instance;
ui.ShowOwnCat(true);
var input = Object.FindAnyObjectByType<TMPro.TMP_InputField>(FindObjectsInactive.Include);
input.text = "Luna";
typeof(GameUI).GetMethod("PickOwnCoat", f).Invoke(ui, new object[] { 10, true });
typeof(GameUI).GetMethod("SaveOwnCat", f).Invoke(ui, null);
var toast = (RectTransform)typeof(GameUI).GetField("_toast", f).GetValue(ui);
var tt = (TMPro.TMP_Text)typeof(GameUI).GetField("_toastText", f).GetValue(ui);
"toast active " + toast.gameObject.activeInHierarchy + " text '" + tt.text + "'"
