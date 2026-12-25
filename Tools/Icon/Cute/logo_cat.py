"""The icon's tuxedo cat (T06) as layers for the Nyatto title logo: head, blinking head and the two paws, on transparent 1024 canvases.
The logo script (Tools/Logo/nyatto_logo.py) puts the head behind the last letter "o" and the paws over its top, so the cat peeks over
the "o" the way it peeks over the quilt in the app icon."""
import os, sys
from svgkit import COMMON_DEFS
from toys import PATTERNS
from render import render, doc
from comp import paw_cut
from cute import cute_cat, head_strands

CX, CY, W = 512, 470, 640
PAW_DX, PAW_Y, PAW_R = 200, CY + 278, 92


def cat(uid, expr="open", look=(-0.25, 0.25)):
    c = cute_cat(uid, CX, CY, W, coat="tux", eyes="teal", expr=expr, mouth="o", look=look, pupil=1.28)
    c.whisk = float(os.environ.get("LOGO_WHISK", "0.72"))
    return c


def main(out):
    os.makedirs(out, exist_ok=True)
    jobs = []
    for name, expr in (("head", "open"), ("blink", "sleep")):
        c = cat("lc" + name, expr)
        body = c.silhouette() + c.ears_inner() + head_strands(c, 21, 90) + c.stripes() + c.muzzle() + c.patches() + c.face()
        jobs.append((doc(COMMON_DEFS + PATTERNS + c.defs(), body), os.path.join(out, name + ".png"), 1024))
    c = cat("lcp")
    paws = paw_cut(c, CX - PAW_DX, PAW_Y, PAW_R, 90) + paw_cut(c, CX + PAW_DX, PAW_Y, PAW_R, 90)
    jobs.append((doc(COMMON_DEFS + PATTERNS + c.defs(), paws), os.path.join(out, "paws.png"), 1024))
    for j in jobs:                      # one page per layer (a long page sometimes leaves a dark band in blurs)
        render([j])


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "logo_cat"))
    print("ok")
