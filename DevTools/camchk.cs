using UnityEngine;
using Pawtchwork;
// What the in-level camera is allowed to fill: the editor's own numbers, then the same sum for Ahmed's phone
// (1080x2337 with a 138 px notch), which the editor cannot simulate.
var ui = GameUI.I;
float hud = ui.HudBottomViewport(), bot = ui.SafeBottomViewport();
string here = string.Format("editor {0}x{1} safe {2}  hudBottom {3:0.000} -> vmax.y {4:0.000}  vmin.y {5:0.000}",
    Screen.width, Screen.height, Screen.safeArea, hud, hud - 0.022f, bot + 0.012f);
// the phone: scaleFactor = (w/1080)^0.5 * (h/1920)^0.5 when width/height <= 0.7
float w = 1080f, h = 2337f, notch = 138f;
float scale = Mathf.Sqrt(w / 1080f) * Mathf.Sqrt(h / 1920f);
float phoneHud = ((h - notch) - GameUI.HudDepth * scale) / h;
string phone = string.Format("phone {0}x{1} notch {2}  scale {3:0.000}  hudBottom {4:0.000} -> vmax.y {5:0.000} (was 0.862, quilt dropped {6:0} px)",
    w, h, notch, scale, phoneHud, phoneHud - 0.022f, (0.862f - (phoneHud - 0.022f)) * h);
here + "\n" + phone
