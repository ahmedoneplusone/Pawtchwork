using Pawtchwork;
using UnityEngine;
using System.Reflection;
// the creator, as a player would use it: pick the tortie look, type "Luna", Done
var ui = GameUI.I;
if (Object.FindAnyObjectByType<TMPro.TMP_InputField>(FindObjectsInactive.Include) == null) ui.ShowOwnCat(true);
var input = Object.FindAnyObjectByType<TMPro.TMP_InputField>(FindObjectsInactive.Include);
input.text = "Luna";
var f = BindingFlags.NonPublic | BindingFlags.Instance;
typeof(GameUI).GetMethod("PickOwnCoat", f).Invoke(ui, new object[] { 10, true });
typeof(GameUI).GetMethod("SaveOwnCat", f).Invoke(ui, null);
"own " + SaveData.OwnName + " coat " + SaveData.OwnCoat + " born " + SaveData.OwnBorn
