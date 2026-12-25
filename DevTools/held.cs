using UnityEngine;
using Pawtchwork;
// pick Pudding up and carry her up and to the side (to look at a carried cat)
CatView p = null;
foreach (var c in GameController.I.Cats) if (c.Def.coat == 14) p = c;
if (p == null) return "no Pudding";
p.SetHeld(true);
p.SetGrab(p.HeadWorld);
p.DragTo(p.Position + new Vector3(-1.2f, 1.1f, -0.4f));
"held " + p.Def.name
