using Pawtchwork;
using UnityEngine;
// scroll the Memory Box to its letters
foreach (var sr in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>())
    if (sr.gameObject.activeInHierarchy && sr.transform.parent.parent.name == "Memories") { Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = 0f; }
"scrolled"
