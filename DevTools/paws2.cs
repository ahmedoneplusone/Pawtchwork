using UnityEngine;
using UnityEngine.UI;
using Pawtchwork;
// the Helping Paws badge with two paws, one spent, then a tap on it (its tip)
GameUI.I.SetPaws(2, 2);
GameUI.I.SetPaws(1, 2);
var b = GameObject.Find("Paws");
if (b != null && b.GetComponent<Button>() != null) b.GetComponent<Button>().onClick.Invoke();
"badge " + (b != null ? b.GetComponent<RectTransform>().sizeDelta.ToString() : "missing")
