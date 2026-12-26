"""Meowsaic icon compositions (6 options)."""
import math, sys, os, random
from svgkit import COMMON_DEFS, OUT, smooth, f, vol_filter, cutout, mirror
from cat import Cat, paw, COATS
from toys import fish, heart_plush, quilt, light_overlay, PATTERNS
from render import render, doc

GRAIN = '<rect width="1024" height="1024" filter="url(#grain)" opacity="0.10" style="mix-blend-mode:soft-light"/>'
BODY_PTS = [(0, 0.12), (0.30, 0.2), (0.43, 0.34), (0.47, 0.55), (0.48, 0.85), (0.5, 1.2), (0, 1.25)]


def body_shape(cat, pts=BODY_PTS):
    return smooth(cat.P(mirror(pts)))


def body_cut(cat, extra_fill=""):
    d = body_shape(cat)
    return cutout(f"vol{cat.uid}", f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(cat.ow*2)}"/>',
                  f'<path d="{d}" fill="{cat.c["base"]}"/>{extra_fill}')


def paw_cut(cat, x, y, r, ang, coat=None, toes=True, beans=False, line=None):
    c = coat or cat.c
    fl, ol, det = paw(x, y, r, ang, c, cat.uid, toes=toes, beans=beans, ow=cat.ow, line=line)
    return cutout(f"volS{cat.uid}", ol, fl, drop="dropS", fuzz="fuzzS") + det


def arm(cat, sx, sy, px, py, t, paw_coat=None, line=None):
    """Front leg from a shoulder hidden under the head down onto the plush, paw on top."""
    c = cat.c
    ow = cat.ow
    ang = math.degrees(math.atan2(py - sy, px - sx))
    line_d = f"M{f(sx)},{f(sy)} L{f(px)},{f(py)}"
    pc = paw_coat or c
    fl, ol, det = paw(px, py, t * 0.6, ang, pc, cat.uid, ow=ow, line=line)
    g = cutout(f"volS{cat.uid}",
               f'<path d="{line_d}" stroke="{OUT}" stroke-width="{f(t+ow*2)}" stroke-linecap="round" fill="none"/>{ol}',
               f'<path d="{line_d}" stroke="{c["base"]}" stroke-width="{f(t)}" stroke-linecap="round" fill="none"/>{fl}',
               drop="dropS", fuzz="fuzzS")
    return g + det


def ao_under_head(cat, op=0.35, dy=0.33, rx=0.36, ry=0.08):
    x, y = cat.pt(0, dy)
    return (f'<ellipse cx="{f(x)}" cy="{f(y)}" rx="{f(cat.W*rx)}" ry="{f(cat.W*ry)}" fill="#2a0f1e" opacity="{op}" '
            f'filter="url(#b24)"/>')


def confetti(seed, n, area, cols):
    r = random.Random(seed)
    s = ""
    x0, y0, x1, y1 = area
    for i in range(n):
        x, y = r.uniform(x0, x1), r.uniform(y0, y1)
        col = r.choice(cols)
        if r.random() < 0.55:
            w, h, a = r.uniform(16, 26), r.uniform(8, 12), r.uniform(0, 180)
            s += f'<rect x="{f(x-w/2)}" y="{f(y-h/2)}" width="{f(w)}" height="{f(h)}" rx="3" fill="{col}" transform="rotate({f(a)} {f(x)} {f(y)})"/>'
        else:
            s += f'<circle cx="{f(x)}" cy="{f(y)}" r="{f(r.uniform(6,10))}" fill="{col}"/>'
    return f'<g filter="url(#dropS)">{s}</g>'


def grid_cells(cols, rows, pal, pats, sun=()):
    cells = {}
    for r in range(rows):
        for c in range(cols):
            cells[(c, r)] = (pal[(c * 2 + r) % len(pal)], pats[(c + r * 2) % len(pats)], (c, r) in sun)
    return cells


# ---------------------------------------------------------------- A
def opt_fish_hug():
    """A: ginger tabby on its back hugging a big fish plush under its chin, teal quilt."""
    from parts import sparkle
    cat = Cat("a", 512, 418, 560, coat="ginger", eyes="green", mouth="open")
    fd, fsvg = fish("a", 502, 786, 760, rot=-6)
    cells = grid_cells(5, 5, ["#2fb3ad", "#49c6b4", "#2399a6", "#6dd6c4", "#1f8e9e", "#3dbfae"],
                       [None, "dots", "ging", None, "stripe", "cross"], sun=((0, 0),))
    bg = quilt("a", cells, 300, -130, -95, seam="#17707a")
    ld, lov = light_overlay(warm="#fff4cf", strength=0.5, vign="#0b2a3a", vstrength=0.5)
    arms = arm(cat, 512 + 205, 590, 512 + 150, 708, 108) + arm(cat, 512 - 205, 590, 512 - 150, 722, 108)
    sp = sparkle(120, 150, 30) + sparkle(905, 120, 22) + sparkle(940, 400, 15, op=0.8)
    defs = COMMON_DEFS + PATTERNS + cat.defs() + fd + ld
    return doc(defs, bg + body_cut(cat) + fsvg + arms + ao_under_head(cat, 0.3) + cat.silhouette() + cat.ears_inner() +
               cat.fur(op=0.3) + cat.stripes() + cat.muzzle() + cat.face() + sp + lov + GRAIN)


# ---------------------------------------------------------------- B
def opt_straw_peek():
    """B: Biscuit, the black cat in his straw hat, peeking over the quilt in warm light."""
    from parts import straw_hat, sparkle
    cat = Cat("b", 512, 548, 600, coat="black", eyes="green", mouth="w", rim=("#ffb066", 0.8), blush=0.45)
    hd, hsvg = straw_hat("b", 512, 300, 470, rot=-7)
    back = grid_cells(5, 5, ["#ffb85c", "#ff9a6a", "#ffcf73", "#ff8f8a", "#ffc061"], [None, "dots", "ging", "stripe", None])
    bg = quilt("bb", back, 290, -120, -150, seam="#e8704f", blur=8)
    rays = ""
    for a in (-8, 6, 20, 34):
        p1 = (1300 * math.cos(math.radians(a)) - 60, 1300 * math.sin(math.radians(a)) - 60)
        p2 = (1300 * math.cos(math.radians(a + 6)) - 60, 1300 * math.sin(math.radians(a + 6)) - 60)
        rays += f'<path d="M-60,-60 L{f(p1[0])},{f(p1[1])} L{f(p2[0])},{f(p2[1])}Z" fill="#fff7d6" opacity="0.18"/>'
    front = {}
    pal = ["#2fb3ad", "#ff7fae", "#ffc93d", "#a98bf0", "#5fb4f5"]
    pats = ["ging", "dots", None, "cross", "stripe"]
    for i in range(5):
        front[(i, 0)] = (pal[i], pats[i], False)
        front[(i, 1)] = (pal[(i + 2) % 5], pats[(i + 3) % 5], False)
    band = quilt("bf", front, 260, -138, 748, seam="#7a3b2e", gap=10, rad=22, area=(-60, 748, 1144, 400))
    band_shadow = '<rect x="-20" y="728" width="1064" height="60" fill="#3a1206" opacity="0.35" filter="url(#b14)"/>'
    paws = (paw_cut(cat, 512 - 182, 776, 82, 90, line="#9a8ca8") + paw_cut(cat, 512 + 182, 776, 82, 90, line="#9a8ca8"))
    sp = sparkle(860, 170, 34) + sparkle(905, 250, 18) + sparkle(150, 300, 22, op=0.8)
    defs = COMMON_DEFS + PATTERNS + cat.defs() + hd
    ld, lov = light_overlay(warm="#fff2c0", strength=0.55, vign="#5a1a10", vstrength=0.4)
    defs += ld
    return doc(defs, bg + rays + cat.silhouette() + cat.ears_inner() + cat.fur(op=0.35) + cat.face() + hsvg +
               band_shadow + band + paws + sp + lov + GRAIN)


# ---------------------------------------------------------------- C
def opt_l_piece():
    """C: a long grey tabby lying as an L piece on a 2x2 quilt, asleep in the sunny square, yarn in the last one."""
    from parts import zz, sparkle, yarn
    cat = Cat("c", 281, 318, 420, coat="grey", eyes="blue", expr="sleep", mouth="w", blush=0.6)
    cells = {(0, 0): ("#ffd36b", None, True), (1, 0): ("#b7a2f5", "ging", False),
             (0, 1): ("#8fdcc3", "dots", False), (1, 1): ("#ffb3a1", "cross", False)}
    bg = quilt("c", cells, 462, 50, 50, seam="#6a55c2", gap=20, rad=40)
    glow = '<rect x="40" y="40" width="460" height="460" rx="40" fill="#fff3b0" opacity="0.55" filter="url(#b40)"/>'
    c = cat.c
    path = "M281,372 L281,742 L742,742"
    tw = 262
    bodyclip = (f'<mask id="bodyc" maskUnits="userSpaceOnUse" x="0" y="0" width="1024" height="1024">'
                f'<path d="{path}" stroke="#fff" stroke-width="{tw}" stroke-linecap="round" stroke-linejoin="round" fill="none"/></mask>')
    bands = ""
    for y in (590, 665):
        bands += f'<path d="M130,{y} Q281,{y+34} 432,{y}" stroke="{c["stripe"]}" stroke-width="30" stroke-linecap="round" fill="none"/>'
    for x in (505, 590, 675):
        bands += f'<path d="M{x},591 Q{x+34},742 {x},893" stroke="{c["stripe"]}" stroke-width="30" stroke-linecap="round" fill="none"/>'
    body = cutout("volcb", f'<path d="{path}" stroke="{OUT}" stroke-width="{tw+cat.ow*2}" stroke-linecap="round" stroke-linejoin="round" fill="none"/>',
                  f'<path d="{path}" stroke="{c["base"]}" stroke-width="{tw}" stroke-linecap="round" stroke-linejoin="round" fill="none"/>'
                  f'<g mask="url(#bodyc)"><g filter="url(#b2)" opacity="0.9">{bands}</g></g>'
)
    tail = "M860,690 C930,600 900,520 830,520 C780,520 770,570 800,590"
    tailsvg = cutout("volSc", f'<path d="{tail}" stroke="{OUT}" stroke-width="{80+cat.ow*2}" stroke-linecap="round" fill="none"/>',
                     f'<path d="{tail}" stroke="{c["base"]}" stroke-width="80" stroke-linecap="round" fill="none"/>'
                     f'<path d="M905,610 q-34,-6 -54,16 M880,540 q-26,18 -26,44" stroke="{c["stripe"]}" stroke-width="20" stroke-linecap="round" fill="none"/>',
                     drop="dropS", fuzz="fuzzS")
    feet = paw_cut(cat, 880, 690, 64, 10, beans=True, toes=False) + paw_cut(cat, 880, 800, 64, -10, beans=True, toes=False)
    fp = paw_cut(cat, 230, 506, 52, 90) + paw_cut(cat, 332, 506, 52, 90)
    yd, ys = yarn("c", 760, 250, 120)
    z = zz(470, 175, 42) + zz(520, 118, 27)
    sp = sparkle(80, 330, 22, "#fffbe6") + sparkle(460, 420, 16, "#fffbe6") + sparkle(930, 130, 20, "#fffbe6")
    defs = COMMON_DEFS + PATTERNS + cat.defs() + bodyclip + yd + vol_filter("volcb", 40, 30, c["shade"], 0.42, c["light"], 0.35)
    ld, lov = light_overlay(warm="#fff6d8", strength=0.4, vign="#2a1660", vstrength=0.35)
    defs += ld
    return doc(defs, bg + glow + ys + tailsvg + body + feet + fp + ao_under_head(cat, 0.3, 0.3, 0.3, 0.07) + cat.silhouette() +
               cat.ears_inner() + cat.fur(op=0.25) + cat.stripes() + cat.muzzle() + cat.face() + z + sp + lov + GRAIN)


# ---------------------------------------------------------------- D
def opt_heart_party():
    """D: white kitten in a party hat with heart eyes, hugging a heart plush, purple quilt with confetti."""
    from parts import party_hat, sparkle
    cat = Cat("d", 512, 430, 540, coat="white", eyes="blue", expr="heart", mouth="open", blush=0.7)
    hd_, hsvg = party_hat("d", 512 + 120, 430 - 0.37 * 540, 290, rot=17)
    cells = grid_cells(5, 5, ["#8f6cf2", "#a687ff", "#7b59e3", "#b49bff", "#9a79f7"], ["dots", None, "ging", "cross", "stripe"])
    bg = quilt("d", cells, 300, -130, -95, seam="#5a3cb8")
    conf = confetti(4, 24, (30, 30, 994, 560), ["#ffd23f", "#ff7fae", "#5fd3c0", "#ffffff", "#ff9a5a"])
    hdefs, hrt = heart_plush("d", 506, 862, 420, rot=-6, body="#ff4f7f", light="#ffc2d4", shade="#8c0f3a")
    arms = arm(cat, 512 + 196, 590, 512 + 128, 728, 104) + arm(cat, 512 - 196, 590, 512 - 138, 735, 104)
    sp = sparkle(140, 210, 30) + sparkle(890, 560, 22) + sparkle(110, 600, 16)
    defs = COMMON_DEFS + PATTERNS + cat.defs() + hd_ + hdefs
    ld, lov = light_overlay(warm="#fff0fa", strength=0.45, vign="#1d0b4a", vstrength=0.45)
    defs += ld
    return doc(defs, bg + conf + body_cut(cat) + hrt + arms + ao_under_head(cat) + cat.silhouette() + cat.ears_inner() +
               cat.fur(op=0.25) + cat.face() + hsvg + sp + lov + GRAIN)


# ---------------------------------------------------------------- E
def opt_night_nap():
    """E: tuxedo cat asleep in a night cap, hugging a star plush, moonlit navy quilt."""
    from parts import night_cap, star_plush, zz, sparkle
    cat = Cat("e", 512, 440, 560, coat="tux", eyes="yellow", expr="sleep", mouth="w", blush=0.6, rim=("#9fc4ff", 0.6))
    cap_d, cap = night_cap("e", 496, 440 - 0.38 * 560, 430, rot=-6)
    cells = grid_cells(5, 5, ["#26386f", "#2f4486", "#21305f", "#34509a", "#2a3d78"], ["dots", None, "ging", "cross", "stripe"])
    bg = quilt("e", cells, 300, -130, -95, seam="#141f45", stitch="#c9d6ff")
    moon = ('<circle cx="120" cy="120" r="300" fill="#bcd4ff" opacity="0.30" filter="url(#b40)"/>'
            '<path d="M-80,-80 L640,1100 L1100,1100 L240,-80Z" fill="#cfe0ff" opacity="0.10"/>')
    stars = "".join(sparkle(x, y, r, "#fff6c8", 0.9) for (x, y, r) in [(880, 330, 24), (940, 560, 14), (80, 520, 18), (800, 70, 14), (60, 80, 16)])
    sd, star = star_plush("e", 512, 862, 540, rot=-8)
    c = cat.c
    blaze = f'<path d="{smooth(cat.P([(-0.2,0.3),(0.2,0.3),(0.26,0.8),(0,1.0),(-0.26,0.8)]))}" fill="#fbf7f2" filter="url(#b8)"/>'
    white = dict(c); white["base"] = "#fbf7f2"
    arms = (arm(cat, 512 + 200, 590, 512 + 140, 724, 104, paw_coat=white) +
            arm(cat, 512 - 200, 590, 512 - 140, 730, 104, paw_coat=white))
    z = zz(175, 300, 50) + zz(120, 225, 34) + zz(80, 168, 22)
    defs = COMMON_DEFS + PATTERNS + cat.defs() + cap_d + sd
    ld, lov = light_overlay(warm="#d6e4ff", strength=0.35, vign="#050a20", vstrength=0.55)
    defs += ld
    return doc(defs, bg + moon + stars + body_cut(cat, blaze) + star + arms + ao_under_head(cat) + cat.silhouette() +
               cat.ears_inner() + cat.patches() + cat.fur(op=0.3) + cat.face() + cap + z + lov + GRAIN)


# ---------------------------------------------------------------- F
def opt_patchwork():
    """F: a patchwork plush cat face, the Meowsaic mark, on warm yellow."""
    from parts import sparkle
    cat = Cat("f", 512, 600, 700, coat="cream", eyes="amber", mouth="open", blush=0.65)
    W = cat.W
    seams = [[(0.05, -0.75), (-0.02, -0.16)], [(-0.7, -0.08), (-0.02, -0.16), (0.7, -0.05)],
             [(-0.36, -0.12), (-0.5, 0.45)], [(0.36, -0.1), (0.5, 0.45)]]
    patches = [
        ("#ff9f4a", "stripe", [(-0.8, -0.8), (0.05, -0.8), (-0.02, -0.16), (-0.8, -0.07)]),
        ("#46c2b2", "dots", [(0.05, -0.8), (0.8, -0.8), (0.8, -0.04), (-0.02, -0.16)]),
        ("#ff86b0", "ging", [(-0.8, -0.07), (-0.36, -0.12), (-0.5, 0.6), (-0.8, 0.6)]),
        ("#a98bf0", "cross", [(0.36, -0.1), (0.8, -0.04), (0.8, 0.6), (0.5, 0.6)]),
        ("#ffd25e", "dots", [(-0.36, -0.12), (-0.02, -0.16), (0.36, -0.1), (0.5, 0.6), (-0.5, 0.6)]),
    ]
    pp = ""
    for col, pat, pts in patches:
        d = "M" + " L".join(f"{f(x)},{f(y)}" for x, y in cat.P(pts)) + "Z"
        pp += f'<path d="{d}" fill="{col}"/><path d="{d}" fill="url(#{pat})"/>'
    sd = ""
    for s in seams:
        d = "M" + " L".join(f"{f(x)},{f(y)}" for x, y in cat.P(s))
        sd += (f'<path d="{d}" stroke="#5a2a10" stroke-width="{f(W*0.02)}" fill="none" opacity="0.35" stroke-linejoin="round"/>'
               f'<path d="{d}" stroke="#fff7e6" stroke-width="{f(W*0.012)}" fill="none" stroke-dasharray="{f(W*0.03)} {f(W*0.022)}" '
               f'stroke-linecap="round" stroke-linejoin="round"/>')
    er, el, ir, il = cat.ear_ds()
    hdp = cat.head_d()
    clip = f'<clipPath id="pwc"><path d="{er}"/><path d="{el}"/><path d="{hdp}"/></clipPath>'
    outline = "".join(f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(cat.ow*2)}" stroke-linejoin="round"/>' for d in (er, el, hdp))
    head = cutout("volf", outline, f'<g clip-path="url(#pwc)">{pp}</g>')
    face_pts = [(0.0, -0.1), (0.2, -0.085), (0.34, 0.03), (0.37, 0.17), (0.25, 0.3), (0.0, 0.345), (-0.25, 0.3),
                (-0.37, 0.17), (-0.34, 0.03), (-0.2, -0.085)]
    face_patch = smooth(cat.P(face_pts))
    inner = smooth(cat.P([(x * 0.9, y * 0.9 + 0.02) for x, y in face_pts]))
    fpatch = (cutout("volSf", f'<path d="{face_patch}" fill="#5a2a10" stroke="#5a2a10" stroke-width="{f(W*0.012)}" opacity="0.35"/>',
                     f'<path d="{face_patch}" fill="#fff4e6"/>', drop=None, fuzz="fuzzS") +
              f'<path d="{inner}" fill="none" stroke="#f0b27a" stroke-width="{f(W*0.01)}" stroke-dasharray="{f(W*0.028)} {f(W*0.02)}" stroke-linecap="round"/>')
    btn = ""
    for (x, y, col) in [(-0.3, -0.42, "#ffffff"), (0.33, -0.36, "#ffd25e")]:
        bx, by = cat.pt(x, y)
        btn += (f'<g filter="url(#dropS)"><circle cx="{f(bx)}" cy="{f(by)}" r="{f(W*0.045)}" fill="{OUT}"/>'
                f'<circle cx="{f(bx)}" cy="{f(by)}" r="{f(W*0.036)}" fill="{col}"/>'
                f'<circle cx="{f(bx-W*0.012)}" cy="{f(by-W*0.01)}" r="{f(W*0.008)}" fill="{OUT}"/><circle cx="{f(bx+W*0.012)}" cy="{f(by+W*0.01)}" r="{f(W*0.008)}" fill="{OUT}"/></g>')
    bg = ('<radialGradient id="ybg" cx="40%" cy="30%" r="80%"><stop offset="0" stop-color="#ffe27a"/><stop offset="1" stop-color="#ffaf2e"/></radialGradient>'
          '<rect width="1024" height="1024" fill="url(#ybg)"/><rect width="1024" height="1024" fill="url(#paws)"/>')
    sp = sparkle(150, 170, 34) + sparkle(880, 150, 26) + sparkle(905, 880, 20) + sparkle(110, 850, 16)
    defs = (COMMON_DEFS + PATTERNS + cat.defs() + clip + vol_filter("volf", W * 0.05, W * 0.045, "#5a2008", 0.5, "#fff2d0", 0.55))
    ld, lov = light_overlay(warm="#fffbe6", strength=0.35, vign="#7a3200", vstrength=0.35)
    defs += ld
    return doc(defs, bg + head + f'<g clip-path="url(#pwc)">{sd}</g>' + fpatch + cat.face() + sp + lov + GRAIN)


OPTS = {"A_fish_hug": opt_fish_hug, "B_straw_peek": opt_straw_peek, "C_l_piece": opt_l_piece,
        "D_heart_party": opt_heart_party, "E_night_nap": opt_night_nap, "F_patchwork": opt_patchwork}

if __name__ == "__main__":
    which = sys.argv[1:] or list(OPTS)
    here = os.path.dirname(os.path.abspath(__file__))
    os.makedirs(os.path.join(here, "out"), exist_ok=True)
    render([(OPTS[k](), os.path.join(here, "out", f"{k}.png"), 1024) for k in which])
    print("ok", which)
