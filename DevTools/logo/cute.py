"""Cuter icon round: bigger heads, bigger eyes, fluffy tufted fur, painted fur strands."""
import math, sys, os, random
from svgkit import COMMON_DEFS, OUT, smooth, f, vol_filter, cutout, mirror
from cat import Cat, paw, COATS
from toys import fish, heart_plush, quilt, light_overlay, PATTERNS
from render import render, doc
from comp import paw_cut, ao_under_head, GRAIN
from piece import centerline, bez, blob, C0, C1, RC
from fur import fluffy, offset_outline, strands, catmull_dense, fringe

CUTE_HEAD = [(0, -0.38), (0.2, -0.372), (0.35, -0.325), (0.45, -0.225), (0.51, -0.085), (0.535, 0.05),
             (0.52, 0.165), (0.46, 0.255), (0.34, 0.322), (0.17, 0.357), (0, 0.366)]
CUTE_EAR = [(0.07, -0.31), (0.16, -0.445), (0.265, -0.555), (0.325, -0.598), (0.365, -0.566), (0.405, -0.425),
            (0.455, -0.245), (0.38, -0.17)]
CUTE_INNER = [(0.15, -0.33), (0.215, -0.44), (0.29, -0.525), (0.325, -0.548), (0.346, -0.52), (0.372, -0.42),
              (0.395, -0.3), (0.29, -0.28)]


def cute_cat(uid, cx, cy, W, **kw):
    kw.setdefault("eye_scale", 1.25)
    kw.setdefault("pupil", 1.0)
    kw.setdefault("eyes2", None)
    kw.setdefault("blush", 0.7)
    hair = kw.pop("hair", 1.0)
    kw.pop("fluff", None)
    c = Cat(uid, cx, cy, W, head_pts=CUTE_HEAD, ear_pts=CUTE_EAR, inner_pts=CUTE_INNER, eye_x=0.215, eye_y=0.03,
            face_dy=0.07, fluff=0.0, ow=W * 0.022, **kw)
    c.hair = hair
    return c


def poly_d(poly):
    return "M" + " L".join(f"{f(x)},{f(y)}" for x, y in poly) + "Z"


def head_strands(cat, seed, n=70):
    W, cx, cy = cat.W, cat.cx, cat.cy

    def pick(r):
        while True:
            u, v = r.uniform(-0.5, 0.5), r.uniform(-0.38, 0.35)
            if (u / 0.5) ** 2 + (v / 0.37) ** 2 < 0.9 and not (abs(u) < 0.36 and -0.15 < v < 0.3):
                return cx + u * W, cy + v * W

    def d(x, y):
        dx, dy = x - cx, y - (cy - 0.05 * W)
        L = math.hypot(dx, dy) or 1
        return dx / L, dy / L
    c = cat.c
    return (f'<g clip-path="url(#headclip{cat.uid})">' +
            strands(pick, n, seed, d, length=(W * 0.03, W * 0.06), width=W * 0.0055, col=c["light"], op=0.45) +
            strands(pick, n // 2, seed + 7, d, length=(W * 0.025, W * 0.05), width=W * 0.005, col=c["shade"], op=0.18) + '</g>')


def fluffy_body(cat, shape, tw, uid, seed=5):
    path, at, L = centerline(shape)
    poly = offset_outline(at, lambda t: tw, n=160, cap=20)
    d = poly_d(poly)
    hair = fringe(poly, step=6.5, length=(9, 19), width=6.0, col=c["base"] if False else cat.c["base"], seed=seed + 3,
                  flow=(0.0, 0.25), inset=6)
    c = cat.c
    clip = f'<clipPath id="bc{uid}"><path d="{d}"/></clipPath>'
    marks = ""
    if c.get("tabby"):
        for t in [0.30, 0.40, 0.50, 0.60, 0.70, 0.80]:
            x, y, tx, ty = at(t)
            nx, ny = -ty, tx
            h = tw / 2 + 16
            marks += (f'<path d="M{f(x+nx*h)},{f(y+ny*h)} Q{f(x+tx*30)},{f(y+ty*30)} {f(x-nx*h)},{f(y-ny*h)}" '
                      f'stroke="{c["stripe"]}" stroke-width="30" stroke-linecap="round" fill="none"/>')
    if cat.coat == "calico":
        for (t, col, r, off, sd) in [(0.36, "#f2953a", 120, 70, 3), (0.6, "#3b3338", 95, -60, 5), (0.84, "#f2953a", 105, 55, 8)]:
            x, y, tx, ty = at(t)
            marks += f'<path d="{blob(x+(-ty)*off, y+tx*off, r, sd)}" fill="{col}"/>'
    rr = random.Random(seed)

    def pick(r):
        t = r.uniform(0.18, 1.0)
        x, y, tx, ty = at(t)
        o = r.uniform(-tw / 2 + 8, tw / 2 - 8)
        return x - ty * o, y + tx * o

    def dirf(x, y):
        best = None
        for i in range(41):
            t = i / 40
            px, py, tx, ty = at(t)
            dd = (px - x) ** 2 + (py - y) ** 2
            if best is None or dd < best[0]:
                best = (dd, tx, ty)
        return best[1], best[2]
    fur = (strands(pick, 120, seed + 1, dirf, length=(16, 30), width=2.8, col=c["light"], op=0.42) +
           strands(pick, 60, seed + 2, dirf, length=(14, 26), width=2.6, col=c["shade"], op=0.16))
    body = cutout(f"volb{uid}", f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(cat.ow*2)}" stroke-linejoin="round"/>',
                  f'<path d="{d}" fill="{c["base"]}"/>{hair}<g clip-path="url(#bc{uid})"><g filter="url(#b2)" opacity="0.9">{marks}</g>{fur}</g>',
                  fuzz="fuzzS")
    return clip, body, at


def fluffy_tail(cat, q, uid, base_w=84, seed=9, tip=None):
    c = cat.c

    def at(t):
        if t <= 0.5:
            return bez(q[0], q[1], q[2], q[3], t * 2)
        return bez(q[3], q[4], q[5], q[6], (t - 0.5) * 2)
    wf = lambda t: base_w * (1.0 + 0.22 * math.sin(math.pi * min(1, t * 1.3))) * (1 - 0.18 * t)
    poly = offset_outline(at, wf, n=90, cap=14)
    d = poly_d(poly)
    hair = fringe(poly, step=6.0, length=(8, 17), width=5.5, col=c["base"], seed=seed + 1, flow=(0.0, 0.0), inset=5)
    tipsvg = ""
    if tip:
        tipsvg = f'<g clip-path="url(#tc{uid})"><circle cx="{f(q[6][0])}" cy="{f(q[6][1])}" r="{base_w*1.0}" fill="{tip}"/></g>'
    marks = ""
    if c.get("tabby"):
        for t in (0.15, 0.32, 0.5):
            x, y, dx, dy = at(t)
            nx, ny = -dy, dx
            marks += (f'<path d="M{f(x+nx*60)},{f(y+ny*60)} Q{f(x+dx*14)},{f(y+dy*14)} {f(x-nx*60)},{f(y-ny*60)}" '
                      f'stroke="{c["stripe"]}" stroke-width="22" stroke-linecap="round" fill="none"/>')
    clip = f'<clipPath id="tc{uid}"><path d="{d}"/></clipPath>'
    svg = cutout(f"volS{cat.uid}", f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(cat.ow*2)}" stroke-linejoin="round"/>',
                 f'<path d="{d}" fill="{c["base"]}"/>{hair}<g clip-path="url(#tc{uid})"><g filter="url(#b2)" opacity="0.9">{marks}</g></g>{tipsvg}',
                 drop="dropS", fuzz="fuzzS")
    return clip, svg


def cute_piece(cfg):
    """L/J piece like the chosen icon, but with a bigger head, bigger eyes and fluffy fur."""
    from parts import zz, sparkle, yarn, straw_hat, party_hat, star_plush
    from piece import kitten
    u = cfg["uid"]
    shape = cfg.get("shape", "J")
    hx = C0 if shape == "L" else C1
    fx = C1 if shape == "L" else C0
    W = cfg.get("W", 470)
    cat = cute_cat(u, hx, 330, W, coat=cfg["coat"], eyes=cfg.get("eyes", "green"), expr=cfg.get("expr", "open"),
                   mouth=cfg.get("mouth", "open"), look=cfg.get("look", (0, 0)), rim=cfg.get("rim"))
    c = cat.c
    pal = cfg["cells"]
    pats = cfg.get("pats", [None, "dots", "cross", "ging"])
    hc, fc = ((0, 0), (1, 0)) if shape == "L" else ((1, 0), (0, 0))
    bc1, bc2 = ((0, 1), (1, 1)) if shape == "L" else ((1, 1), (0, 1))
    cells = {hc: (pal[0], pats[0], True), bc1: (pal[1], pats[1], False), bc2: (pal[2], pats[2], False), fc: (pal[3], pats[3], False)}
    bg = quilt(u, cells, 462, 50, 50, seam=cfg["seam"], gap=20, rad=40)
    gx = 40 if shape == "L" else 524
    glow = f'<rect x="{gx}" y="40" width="460" height="460" rx="40" fill="{cfg.get("glow", "#fff3b0")}" opacity="0.6" filter="url(#b40)"/>'
    tw = cfg.get("tw", 300)
    bclip, body, at = fluffy_body(cat, shape, tw, u)
    ex, ey, etx, ety = at(1.0)
    dirx = 1 if shape == "L" else -1
    feet = (paw_cut(cat, ex + dirx * 150, ey - 64, 70, 0 if dirx > 0 else 180, beans=True, toes=False) +
            paw_cut(cat, ex + dirx * 150, ey + 64, 70, 0 if dirx > 0 else 180, beans=True, toes=False))
    tx0, ty0 = ex + dirx * 60, ey - 120
    q = [(tx0, ty0), (tx0 + dirx * 40, ty0 - 110), (tx0 - dirx * 40, ty0 - 200), (tx0 - dirx * 120, ty0 - 170),
         (tx0 - dirx * 170, ty0 - 150), (tx0 - dirx * 150, ty0 - 100), (tx0 - dirx * 118, ty0 - 105)]
    tclip, tail = fluffy_tail(cat, q, u, tip=cfg.get("tail_tip"))
    fp = (paw_cut(cat, hx - 56, 540, 58, 90) + paw_cut(cat, hx + 56, 540, 58, 90))
    toy = cfg.get("toy", "fish")
    tdefs, tsvg = "", ""
    if toy == "yarn":
        tdefs, tsvg = yarn(u, fx + 10, 245, 125, col=cfg.get("toy_col", "#ff7fae"), light=cfg.get("toy_light", "#ffe0ee"),
                           shade=cfg.get("toy_shade", "#8c1450"))
    elif toy == "fish":
        tdefs, tsvg = fish(u, fx + (-10 if shape == "J" else 10), 262, 420, rot=24 if shape == "J" else -24)
    elif toy == "heart":
        tdefs, tsvg = heart_plush(u, fx, 270, 320, rot=-8 if shape == "J" else 8)
    elif toy == "kitten":
        tdefs, tsvg = kitten(u + "k", fx, 238, 280, coat=cfg.get("kit_coat", "white"), eyes=cfg.get("kit_eyes", "blue"),
                             look=(0.85 if shape == "J" else -0.85, 0.15))
    hdefs, hsvg = "", ""
    if cfg.get("hat") == "straw":
        hdefs, hsvg = straw_hat(u, hx + 4, 150, 380, rot=-8)
    deco = ""
    if cfg.get("expr") == "sleep":
        zx = hx - 210 if shape == "J" else hx + 210
        deco += zz(zx, 180, 44) + zz(zx + (-52 if shape == "J" else 52), 120, 28)
    for (x, y, r) in [(80, 330, 22), (470, 440, 16), (930, 120, 20)]:
        if shape == "J":
            x = 1024 - x
        deco += sparkle(x, y, r, "#fffbe6")
    ld, lov = light_overlay(warm=cfg.get("warm", "#fff6d8"), strength=0.4, vign=cfg.get("vign", "#06303a"), vstrength=0.32)
    defs = (COMMON_DEFS + PATTERNS + cat.defs() + bclip + tclip + tdefs + hdefs + ld +
            vol_filter(f"volb{u}", 40, 30, c["shade"], 0.38, c["light"], 0.4, rim=cfg.get("rim")))
    bgfill = f'<rect width="1024" height="1024" fill="{cfg["seam"]}"/>'
    return doc(defs, bgfill + bg + glow + tsvg + tail + body + feet + fp + ao_under_head(cat, 0.28, 0.31, 0.32, 0.07) +
               cat.silhouette() + cat.ears_inner() + head_strands(cat, 11) + cat.stripes() + cat.muzzle() + cat.patches() +
               cat.face() + hsvg + deco + lov + GRAIN)


def cute_peek(cfg):
    """Close-up: a fluffy kitten peeking over the edge of the quilt, paws on the edge, toy beside it."""
    from parts import sparkle, party_hat, straw_hat
    u = cfg["uid"]
    W = cfg.get("W", 640)
    cy = cfg.get("cy", 520)
    cat = cute_cat(u, 512, cy, W, coat=cfg["coat"], eyes=cfg.get("eyes", "green"), expr=cfg.get("expr", "open"),
                   mouth=cfg.get("mouth", "open"), look=cfg.get("look", (0, 0)), rim=cfg.get("rim"), fluff=0.026)
    back = {}
    pal = cfg["back"]
    pats = [None, "dots", "ging", "stripe", "cross"]
    for r in range(5):
        for k in range(5):
            back[(k, r)] = (pal[(k * 2 + r) % len(pal)], pats[(k + r * 2) % len(pats)], False)
    bg = quilt(u + "b", back, 290, -120, -150, seam=cfg["seam"], blur=8)
    front = {}
    fpal = cfg["front"]
    fpats = ["ging", "dots", None, "cross", "stripe"]
    for i in range(5):
        front[(i, 0)] = (fpal[i % len(fpal)], fpats[i], False)
        front[(i, 1)] = (fpal[(i + 2) % len(fpal)], fpats[(i + 3) % 5], False)
    top = cfg.get("edge", 772)
    band = quilt(u + "f", front, 260, -138, top, seam=cfg.get("band_seam", "#7a3b2e"), gap=10, rad=22, area=(-60, top, 1144, 400))
    band_shadow = f'<rect x="-20" y="{top-20}" width="1064" height="60" fill="#3a1206" opacity="0.35" filter="url(#b14)"/>'
    pl = cfg.get("paw_line")
    pc = cfg.get("paw_coat")
    paws = paw_cut(cat, 512 - 200, top + 26, 92, 90, coat=pc, line=pl) + paw_cut(cat, 512 + 200, top + 26, 92, 90, coat=pc, line=pl)
    toy = cfg.get("toy")
    tdefs, tsvg = "", ""
    if toy == "fish":
        tdefs, tsvg = fish(u, 862, top + 46, 290, rot=-16)
    elif toy == "heart":
        tdefs, tsvg = heart_plush(u, 805, top - 40, 230, rot=12)
    hdefs, hsvg = "", ""
    if cfg.get("hat") == "party":
        hdefs, hsvg = party_hat(u, 512 + 150, cy - 0.37 * W, 0.5 * W, rot=18)
    elif cfg.get("hat") == "straw":
        hdefs, hsvg = straw_hat(u, 512, cy - 0.40 * W, 0.8 * W, rot=-7)
    rays = ""
    for a in (-8, 6, 20, 34):
        p1 = (1300 * math.cos(math.radians(a)) - 60, 1300 * math.sin(math.radians(a)) - 60)
        p2 = (1300 * math.cos(math.radians(a + 6)) - 60, 1300 * math.sin(math.radians(a + 6)) - 60)
        rays += f'<path d="M-60,-60 L{f(p1[0])},{f(p1[1])} L{f(p2[0])},{f(p2[1])}Z" fill="#fff7d6" opacity="0.16"/>'
    sp = sparkle(860, 170, 34) + sparkle(905, 250, 18) + sparkle(140, 290, 24, op=0.85)
    ld, lov = light_overlay(warm=cfg.get("warm", "#fff2c0"), strength=0.5, vign=cfg.get("vign", "#5a1a10"), vstrength=0.38)
    defs = COMMON_DEFS + PATTERNS + cat.defs() + tdefs + hdefs + ld
    return doc(defs, bg + rays + cat.silhouette() + cat.ears_inner() + head_strands(cat, 21, 90) + cat.stripes() + cat.muzzle() +
               cat.patches() + cat.face() + hsvg + band_shadow + band + paws + tsvg + sp + lov + GRAIN)


VARIANTS = {
    "N1_ginger_fish": (cute_piece, dict(uid="n1", shape="J", coat="ginger", eyes="green", expr="open", mouth="open", look=(-0.9, -0.15),
                                        cells=["#ffe08a", "#7fd6c8", "#5fbfd6", "#9fe3d0"], seam="#1f8a94", toy="fish")),
    "N2_ginger_happy": (cute_piece, dict(uid="n2", shape="J", coat="ginger", eyes="green", expr="happy", mouth="open",
                                         cells=["#ffe08a", "#7fd6c8", "#5fbfd6", "#9fe3d0"], seam="#1f8a94", toy="fish")),
    "N3_grey_kitten": (cute_piece, dict(uid="n3", shape="L", coat="grey", eyes="blue", expr="sleep", mouth="w",
                                        cells=["#ffd36b", "#8fdcc3", "#ffb3a1", "#b7a2f5"], seam="#6a55c2", toy="kitten",
                                        vign="#2a1660")),
    "N4_calico_yarn": (cute_piece, dict(uid="n4", shape="J", coat="calico", eyes="amber", expr="open", mouth="open", look=(-0.9, -0.2),
                                        cells=["#ffe08a", "#c9b6ff", "#ffc2d6", "#a8e6cf"], seam="#e86f9c", toy="yarn",
                                        toy_col="#5fd3c0", toy_light="#e0fff7", toy_shade="#0f6a5e", vign="#5a1040",
                                        tail_tip="#f2953a")),
    "N5_peek_ginger": (cute_peek, dict(uid="n5", coat="ginger", eyes="green", mouth="open", toy="fish",
                                       back=["#7fd6c8", "#9fe3d0", "#5fbfd6", "#b6ecdf", "#6cc9c0"], seam="#2a9aa4",
                                       front=["#ffc93d", "#ff7fae", "#a98bf0", "#ff9a6a", "#5fb4f5"], vign="#06303a", warm="#fff6d8")),
    "N6_peek_white_heart": (cute_peek, dict(uid="n6", coat="white", eyes="blue", expr="heart", mouth="open", toy="heart", hat="party",
                                            back=["#c9b6ff", "#b49bff", "#d8ccff", "#a687ff", "#bfaaff"], seam="#8f6cf2",
                                            front=["#5fd3c0", "#ffc93d", "#ff9a6a", "#5fb4f5", "#ff7fae"], vign="#2a1660", warm="#fff0fa")),
    "N7_peek_biscuit": (cute_peek, dict(uid="n7", coat="black", eyes="green", mouth="w", hat="straw", rim=("#ffb066", 0.8),
                                        back=["#ffb85c", "#ff9a6a", "#ffcf73", "#ff8f8a", "#ffc061"], seam="#e8704f",
                                        front=["#2fb3ad", "#ff7fae", "#ffc93d", "#a98bf0", "#5fb4f5"], paw_line="#9a8ca8", cy=548)),
    "N8_ginger_kitten": (cute_piece, dict(uid="n8", shape="L", coat="ginger", eyes="green", expr="sleep", mouth="w",
                                          cells=["#ffe08a", "#7fd6c8", "#5fbfd6", "#9fe3d0"], seam="#1f8a94", toy="kitten",
                                          kit_coat="white", kit_eyes="blue")),
}

if __name__ == "__main__":
    which = sys.argv[1:] or list(VARIANTS)
    here = os.path.dirname(os.path.abspath(__file__))
    os.makedirs(os.path.join(here, "cv"), exist_ok=True)
    render([(VARIANTS[k][0](VARIANTS[k][1]), os.path.join(here, "cv", f"{k}.png"), 1024) for k in which])
    print("ok", which)
