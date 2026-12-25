using System.Reflection;
using UnityEngine;
var gc = Pawtchwork.GameController.I;
var bf = BindingFlags.NonPublic | BindingFlags.Instance;
if (gc.HeldCat != null) typeof(Pawtchwork.GameController).GetMethod("CancelDrag", bf).Invoke(gc, null);
"dropped"
