using UnityEngine;
using Pawtchwork;
// hide the tip bubble and the wish card for a clean capture
foreach (var n in new[] { "Tip", "WishCard" }) { var g = GameObject.Find(n); if (g != null) g.SetActive(false); }
"tips hidden"
