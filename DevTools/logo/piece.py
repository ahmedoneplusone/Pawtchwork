"""Variants of the 'L-piece' icon: a long cat lying across quilt squares like a puzzle piece."""
import math, sys, os
from svgkit import COMMON_DEFS, OUT, smooth, f, vol_filter, cutout, mirror
from cat import Cat, paw, COATS
from toys import fish, heart_plush, quilt, light_overlay, PATTERNS
from render import render, doc
from comp import paw_cut, ao_under_head, GRAIN

C0, C1 = 281, 743          # cell centres on the 2x2 quilt (x and y)
TW = 262                   # body width
RC = 170                   # centre-line radius of the body's bend


def centerline(shape):
    """Return (path_d, sampler) for the body centre line. sampler(t in 0..1) -> (x, y, tx, ty)."""
    if shape == "L":
        x0, x1, sweep = C0, C1, 0
        ax = C0 + RC
    else:
        x0, x1, sweep = C1, C0, 1
        ax = C1 - RC
    y0, yb = 372, C1
    d = f"M{x0},{y0} L{x0},{yb-RC} A{RC},{RC} 0 0 {sweep} {ax},{yb} L{x1},{yb}"
    l1 = (yb - RC) - y0
    l2 = math.pi * RC / 2
    l3 = abs(x1 - ax)
    L = l1 + l2 + l3
    sgn = 1 if shape == "L" else -1

    def at(t):
        s = t * L
        if s <= l1:
            return x0, y0 + s, 0.0, 1.0
        s -= l1
        if s <= l2:
            a = s / RC  # 0..pi/2
            cx, cy = x0 + sgn * RC, yb - RC
            x = cx - sgn * RC * math.cos(a)
            y = cy + RC * math.sin(a)
            return x, y, sgn * math.sin(a), math.cos(a)
        s -= l2
        return ax + sgn * s, yb, float(sgn), 0.0
    return d, at, L


def bez(p0, p1, p2, p3, t):
    mt = 1 - t
    x = mt**3*p0[0] + 3*mt*mt*t*p1[0] + 3*mt*t*t*p2[0] + t**3*p3[0]
    y = mt**3*p0[1] + 3*mt*mt*t*p1[1] + 3*mt*t*t*p2[1] + t**3*p3[1]
    dx = 3*mt*mt*(p1[0]-p0[0]) + 6*mt*t*(p2[0]-p1[0]) + 3*t*t*(p3[0]-p2[0])
    dy = 3*mt*mt*(p1[1]-p0[1]) + 6*mt*t*(p2[1]-p1[1]) + 3*t*t*(p3[1]-p2[1])
    n = math.hypot(dx, dy) or 1
    return x, y, dx / n, dy / n


def blob(cx, cy, r, seed, n=9):
    import random
    rr = random.Random(seed)
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n + rr.uniform(-0.2, 0.2)
        k = rr.uniform(0.72, 1.18)
        pts.append((cx + math.cos(a) * r * k, cy + math.sin(a) * r * k * 0.85))
    return smooth(pts)


def kitten(uid, cx, cy, W, coat="white", eyes="blue", look=(-0.8, 0.1)):
    """A one-square kitten: head over a little loaf body with paws tucked in front."""
    k = Cat(uid, cx, cy, W, coat=coat, eyes=eyes, mouth="w", blush=0.7, look=look, eye_scale=1.12)
    c = k.c
    body = smooth([(cx - W * 0.42, cy + W * 0.2), (cx - W * 0.46, cy + W * 0.5), (cx - W * 0.3, cy + W * 0.66),
                   (cx, cy + W * 0.7), (cx + W * 0.3, cy + W * 0.66), (cx + W * 0.46, cy + W * 0.5), (cx + W * 0.42, cy + W * 0.2)])
    bsvg = cutout(f"vol{uid}", f'<path d="{body}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(k.ow*2)}"/>',
                  f'<path d="{body}" fill="{c["base"]}"/>')
    paws = paw_cut(k, cx - W * 0.16, cy + W * 0.6, W * 0.11, 90) + paw_cut(k, cx + W * 0.16, cy + W * 0.6, W * 0.11, 90)
    tail = f"M{f(cx+W*0.4)},{f(cy+W*0.6)} C{f(cx+W*0.62)},{f(cy+W*0.62)} {f(cx+W*0.62)},{f(cy+W*0.3)} {f(cx+W*0.5)},{f(cy+W*0.22)}"
    tsvg = cutout(f"volS{uid}", f'<path d="{tail}" stroke="{OUT}" stroke-width="{f(W*0.14+k.ow*2)}" stroke-linecap="round" fill="none"/>',
                  f'<path d="{tail}" stroke="{c["base"]}" stroke-width="{f(W*0.14)}" stroke-linecap="round" fill="none"/>',
                  drop="dropS", fuzz="fuzzS")
    svg = (tsvg + bsvg + ao_under_head(k, 0.25, 0.32, 0.3, 0.06) + paws + k.silhouette() + k.ears_inner() + k.fur(op=0.2) +
           k.stripes() + k.muzzle() + k.face())
    return k.defs(), svg


def piece_icon(cfg, layer="full", scale=0.54):
    from parts import zz, sparkle, yarn, straw_hat, party_hat, night_cap, star_plush
    u = cfg["uid"]
    shape = cfg.get("shape", "L")
    hx = C0 if shape == "L" else C1
    fx = C1 if shape == "L" else C0           # free cell x (top row)
    cat = Cat(u, hx, 318, 420, coat=cfg["coat"], eyes=cfg.get("eyes", "blue"), expr=cfg.get("expr", "sleep"),
              mouth=cfg.get("mouth", "w"), blush=cfg.get("blush", 0.6), look=cfg.get("look", (0, 0)),
              rim=cfg.get("rim"))
    c = cat.c
    pal = cfg["cells"]            # head, bottom-under-head, bottom-other, free
    pats = cfg.get("pats", [None, "dots", "cross", "ging"])
    hc, fc = (0, 0) if shape == "L" else (1, 0), (1, 0) if shape == "L" else (0, 0)
    bc1, bc2 = (0, 1) if shape == "L" else (1, 1), (1, 1) if shape == "L" else (0, 1)
    cells = {hc: (pal[0], pats[0], cfg.get("sun", True)), bc1: (pal[1], pats[1], False),
             bc2: (pal[2], pats[2], False), fc: (pal[3], pats[3], False)}
    bg = quilt(u, cells, 462, 50, 50, seam=cfg["seam"], gap=20, rad=40, stitch=cfg.get("stitch", "#fff7e6"))
    glow = ""
    if cfg.get("sun", True):
        gx = 40 if shape == "L" else 524
        glow = f'<rect x="{gx}" y="40" width="460" height="460" rx="40" fill="{cfg.get("glow", "#fff3b0")}" opacity="0.55" filter="url(#b40)"/>'
    path, at, L = centerline(shape)
    mask = (f'<mask id="bm{u}" maskUnits="userSpaceOnUse" x="0" y="0" width="1024" height="1024">'
            f'<path d="{path}" stroke="#fff" stroke-width="{TW}" stroke-linecap="round" stroke-linejoin="round" fill="none"/></mask>')
    marks = ""
    if c.get("tabby"):
        for t in [0.30, 0.40, 0.50, 0.60, 0.70, 0.80]:
            x, y, tx, ty = at(t)
            nx, ny = -ty, tx
            h = TW / 2 + 12
            marks += (f'<path d="M{f(x+nx*h)},{f(y+ny*h)} Q{f(x+tx*30)},{f(y+ty*30)} {f(x-nx*h)},{f(y-ny*h)}" '
                      f'stroke="{c["stripe"]}" stroke-width="30" stroke-linecap="round" fill="none"/>')
    if cfg["coat"] == "calico":
        for (t, col, r, off, sd) in [(0.36, "#f2953a", 120, 70, 3), (0.6, "#3b3338", 95, -60, 5), (0.84, "#f2953a", 105, 55, 8)]:
            x, y, tx, ty = at(t)
            marks += f'<path d="{blob(x+(-ty)*off, y+tx*off, r, sd)}" fill="{col}"/>'
    if cfg["coat"] == "tux":
        pass
    body = cutout(f"volb{u}", f'<path d="{path}" stroke="{OUT}" stroke-width="{TW+cat.ow*2}" stroke-linecap="round" stroke-linejoin="round" fill="none"/>',
                  f'<path d="{path}" stroke="{c["base"]}" stroke-width="{TW}" stroke-linecap="round" stroke-linejoin="round" fill="none"/>'
                  f'<g mask="url(#bm{u})"><g filter="url(#b2)" opacity="0.92">{marks}</g></g>')
    # hind end: feet showing beans and a tail curling up toward the free square
    ex, ey, etx, ety = at(1.0)
    dirx = 1 if shape == "L" else -1
    feet_coat = cfg.get("feet_coat") or c
    feet = (paw_cut(cat, ex + dirx * 140, ey - 58, 64, 0 if dirx > 0 else 180, coat=feet_coat, beans=True, toes=False) +
            paw_cut(cat, ex + dirx * 140, ey + 58, 64, 0 if dirx > 0 else 180, coat=feet_coat, beans=True, toes=False))
    tx0, ty0 = ex + dirx * 60, ey - 110
    q = [(tx0, ty0), (tx0 + dirx * 40, ty0 - 110), (tx0 - dirx * 40, ty0 - 200), (tx0 - dirx * 120, ty0 - 170),
         (tx0 - dirx * 170, ty0 - 150), (tx0 - dirx * 150, ty0 - 100), (tx0 - dirx * 118, ty0 - 105)]
    tail = (f"M{f(q[0][0])},{f(q[0][1])} C{f(q[1][0])},{f(q[1][1])} {f(q[2][0])},{f(q[2][1])} {f(q[3][0])},{f(q[3][1])} "
            f"C{f(q[4][0])},{f(q[4][1])} {f(q[5][0])},{f(q[5][1])} {f(q[6][0])},{f(q[6][1])}")
    tmask = (f'<mask id="tm{u}" maskUnits="userSpaceOnUse" x="0" y="0" width="1024" height="1024">'
             f'<path d="{tail}" stroke="#fff" stroke-width="80" stroke-linecap="round" fill="none"/></mask>')
    tmarks = ""
    if c.get("tabby"):
        for (seg, t) in [(0, 0.3), (0, 0.62), (0, 0.92)]:
            x, y, dx, dy = bez(q[0], q[1], q[2], q[3], t)
            nx, ny = -dy, dx
            tmarks += (f'<path d="M{f(x+nx*50)},{f(y+ny*50)} Q{f(x+dx*14)},{f(y+dy*14)} {f(x-nx*50)},{f(y-ny*50)}" '
                       f'stroke="{c["stripe"]}" stroke-width="20" stroke-linecap="round" fill="none"/>')
        tmarks = f'<g mask="url(#tm{u})"><g filter="url(#b2)" opacity="0.92">{tmarks}</g></g>'
    tcol = cfg.get("tail_tip") or ("#f2953a" if cfg["coat"] == "calico" else None)
    tip = ""
    if tcol:
        tip = (f'<path d="M{f(tx0-dirx*120)},{f(ty0-170)} C{f(tx0-dirx*170)},{f(ty0-150)} {f(tx0-dirx*150)},{f(ty0-100)} {f(tx0-dirx*118)},{f(ty0-105)}" '
               f'stroke="{tcol}" stroke-width="80" stroke-linecap="round" fill="none"/>')
    tailsvg = cutout(f"volS{u}", f'<path d="{tail}" stroke="{OUT}" stroke-width="{80+cat.ow*2}" stroke-linecap="round" fill="none"/>',
                     f'<path d="{tail}" stroke="{c["base"]}" stroke-width="80" stroke-linecap="round" fill="none"/>{tip}{tmarks}',
                     drop="dropS", fuzz="fuzzS")
    fp_coat = cfg.get("paw_coat") or c
    fp = (paw_cut(cat, hx - 51, 506, 52, 90, coat=fp_coat, line=cfg.get("paw_line")) +
          paw_cut(cat, hx + 51, 506, 52, 90, coat=fp_coat, line=cfg.get("paw_line")))
    # toy in the free square
    toy = cfg.get("toy", "yarn")
    tdefs, tsvg = "", ""
    if toy == "yarn":
        tdefs, tsvg = yarn(u, fx + 17, 250, 120, col=cfg.get("toy_col", "#a98bf0"), light=cfg.get("toy_light", "#efe6ff"),
                           shade=cfg.get("toy_shade", "#3e2486"))
    elif toy == "fish":
        tdefs, tsvg = fish(u, fx, 270, 400, rot=-24 if shape == "L" else 24)
    elif toy == "heart":
        tdefs, tsvg = heart_plush(u, fx, 280, 300, rot=8 if shape == "L" else -8)
    elif toy == "star":
        tdefs, tsvg = star_plush(u, fx, 280, 330, rot=10)
    elif toy == "kitten":
        tdefs, tsvg = kitten(u + "k", fx, 238, 270, coat=cfg.get("kit_coat", "white"), eyes=cfg.get("kit_eyes", "blue"),
                             look=(-0.85 if shape == "L" else 0.85, 0.15))
    # hats
    hdefs, hsvg = "", ""
    hat = cfg.get("hat")
    if hat == "straw":
        hdefs, hsvg = straw_hat(u, hx + 4, 140, 360, rot=-8)
    elif hat == "party":
        hdefs, hsvg = party_hat(u, hx + 70, 165, 210, rot=18)
    elif hat == "cap":
        hdefs, hsvg = night_cap(u, hx - 6, 162, 330, rot=-6)
        if shape == "J":
            hsvg = f'<g transform="translate({f(2*(hx-6))},0) scale(-1,1)">{hsvg}</g>'
    extra_face = cat.stripes() + cat.muzzle() + cat.patches()
    deco = ""
    if cfg.get("zz", cfg.get("expr", "sleep") == "sleep"):
        zx = hx + 189 if shape == "L" else hx - 189
        deco += zz(zx, 175, 42) + zz(zx + (50 if shape == "L" else -50), 118, 27)
    for (x, y, r) in cfg.get("sparkles", [(80, 330, 22), (460, 420, 16), (930, 130, 20)]):
        if shape == "J":
            x = 1024 - x
        deco += sparkle(x, y, r, cfg.get("spark_col", "#fffbe6"))
    night = ""
    if cfg.get("night"):
        night = ('<circle cx="900" cy="110" r="300" fill="#bcd4ff" opacity="0.22" filter="url(#b40)"/>')
    ld, lov = light_overlay(warm=cfg.get("warm", "#fff6d8"), strength=cfg.get("light", 0.4), vign=cfg.get("vign", "#2a1660"),
                            vstrength=cfg.get("vstr", 0.35))
    defs = (COMMON_DEFS + PATTERNS + cat.defs() + mask + tmask + tdefs + hdefs + ld +
            vol_filter(f"volb{u}", 40, 30, c["shade"], 0.42, c["light"], 0.35, rim=cfg.get("rim")))
    bgfill = f'<rect width="1024" height="1024" fill="{cfg["seam"]}"/>'
    back = bg + night + glow
    front = (tsvg + tailsvg + body + feet + fp + ao_under_head(cat, 0.3, 0.3, 0.3, 0.07) +
             cat.silhouette() + cat.ears_inner() + cat.fur(op=0.25) + extra_face + cat.face() + hsvg + deco)
    if layer == "full":
        return doc(defs, bgfill + back + front + lov + GRAIN)
    # Android adaptive layers: the whole picture shrunk to `scale` around the centre so round masks keep the ears;
    # the background layer runs full bleed in the seam colour with its own light and vignette.
    sc = f'<g transform="translate(512 512) scale({scale}) translate(-512 -512)">'
    if layer == "bg":
        vg = cfg.get("vign", "#2a1660")
        ov = (f'<radialGradient id="alg" gradientUnits="userSpaceOnUse" cx="360" cy="300" r="520">'
              f'<stop offset="0" stop-color="{cfg.get("warm", "#fff6d8")}" stop-opacity="{cfg.get("light", 0.4)}"/>'
              f'<stop offset="0.6" stop-color="{cfg.get("warm", "#fff6d8")}" stop-opacity="0"/></radialGradient>'
              f'<radialGradient id="avg" gradientUnits="userSpaceOnUse" cx="512" cy="512" r="380">'
              f'<stop offset="0.6" stop-color="{vg}" stop-opacity="0"/><stop offset="1" stop-color="{vg}" stop-opacity="{cfg.get("vstr", 0.35)}"/></radialGradient>')
        return doc(defs + ov, bgfill + sc + back + '</g><rect width="1024" height="1024" fill="url(#alg)"/>'
                   '<rect width="1024" height="1024" fill="url(#avg)"/>' + GRAIN)
    return doc(defs, sc + front + '</g>')


VARIANTS = {
    "P1_grey_yarn": dict(uid="p1", coat="grey", eyes="blue", cells=["#ffd36b", "#8fdcc3", "#ffb3a1", "#b7a2f5"],
                         seam="#6a55c2", toy="yarn"),
    "P2_ginger_fish": dict(uid="p2", shape="J", coat="ginger", eyes="green", expr="open", mouth="open", look=(-0.9, -0.1),
                           cells=["#ffe08a", "#7fd6c8", "#5fbfd6", "#9fe3d0"], seam="#1f8a94", toy="fish", zz=False,
                           vign="#06303a", glow="#fff6c4"),
    "P3_biscuit_heart": dict(uid="p3", coat="black", eyes="green", expr="open", mouth="w", look=(0.9, -0.15), hat="straw",
                             cells=["#ffd36b", "#ff9fb0", "#ffc58a", "#ffe0a8"], seam="#e0634a", toy="heart", zz=False,
                             rim=("#ffb066", 0.7), paw_line="#9a8ca8", vign="#5a1a10", sun=True),
    "P4_calico_kitten": dict(uid="p4", coat="calico", eyes="amber", expr="sleep", mouth="w",
                             cells=["#ffe08a", "#ffc2d6", "#c9b6ff", "#9fe0ff"], seam="#e86f9c", toy="kitten",
                             kit_coat="ginger", kit_eyes="green", vign="#5a1040"),
    "P5_tux_night": dict(uid="p5", shape="J", coat="tux", eyes="yellow", expr="sleep", mouth="w", hat="cap",
                         cells=["#3e5aa8", "#2c4385", "#34509a", "#28407e"], seam="#141f45", toy="star",
                         stitch="#c9d6ff", glow="#bcd4ff", warm="#d6e4ff", vign="#050a20", vstr=0.5, night=True,
                         paw_coat=dict(COATS["tux"], base="#fbf7f2"), feet_coat=dict(COATS["tux"], base="#fbf7f2"),
                         rim=("#9fc4ff", 0.6), tail_tip="#fbf7f2"),
    "P6_white_party": dict(uid="p6", coat="white", eyes="blue", expr="heart", mouth="open", hat="party",
                           cells=["#ffe08a", "#a8e6cf", "#ffd0e0", "#d6c8ff"], seam="#8b6cf0", toy="heart", zz=False,
                           blush=0.7),
    "P7_cream_yarn_awake": dict(uid="p7", shape="J", coat="cream", eyes="teal", expr="open", mouth="open", look=(-0.9, -0.2),
                                cells=["#fff0a8", "#ffb3a1", "#ffd36b", "#a8e6cf"], seam="#f08a5d", toy="yarn",
                                toy_col="#ff7fae", toy_light="#ffe0ee", toy_shade="#8c1450", zz=False, vign="#5a1a10"),
    "P8_grey_kitten": dict(uid="p8", coat="grey", eyes="blue", expr="sleep", mouth="w",
                           cells=["#ffd36b", "#8fdcc3", "#ffb3a1", "#b7a2f5"], seam="#6a55c2", toy="kitten",
                           kit_coat="white", kit_eyes="blue"),
    "P9_biscuit_nap": dict(uid="p9", shape="J", coat="black", eyes="green", expr="sleep", mouth="w", hat="straw",
                           cells=["#ffe28a", "#ffb37a", "#ff9f9f", "#ffd0a0"], seam="#f0a03a", toy="yarn",
                           toy_col="#5fd3c0", toy_light="#e0fff7", toy_shade="#0f6a5e", rim=("#ffd27a", 0.7),
                           paw_line="#9a8ca8", vign="#6a3000", glow="#fff8c8"),
    "P10_grey_fish_awake": dict(uid="p10", shape="J", coat="grey", eyes="blue", expr="open", mouth="open", look=(-0.9, -0.15),
                                cells=["#fff0a8", "#a8e6cf", "#8fd3e8", "#ffd0e0"], seam="#3fa7b5", toy="fish", zz=False,
                                vign="#05303a"),
    "P11_ginger_kitten": dict(uid="p11", coat="ginger", eyes="green", expr="sleep", mouth="w",
                              cells=["#ffe08a", "#7fd6c8", "#5fbfd6", "#9fe3d0"], seam="#1f8a94", toy="kitten",
                              kit_coat="white", kit_eyes="blue", vign="#06303a"),
    "P12_calico_star": dict(uid="p12", shape="J", coat="calico", eyes="amber", expr="heart", mouth="open",
                            cells=["#ffe08a", "#c9b6ff", "#ffc2d6", "#9fd8ff"], seam="#7d5ce0", toy="star", zz=False, blush=0.7),
}

if __name__ == "__main__":
    which = sys.argv[1:] or list(VARIANTS)
    here = os.path.dirname(os.path.abspath(__file__))
    os.makedirs(os.path.join(here, "pv"), exist_ok=True)
    render([(piece_icon(VARIANTS[k]), os.path.join(here, "pv", f"{k}.png"), 1024) for k in which])
    print("ok", which)
