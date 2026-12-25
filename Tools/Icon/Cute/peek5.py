"""More versions of icon #5: the ginger kitten peeking over the quilt edge."""
import math, sys, os
from svgkit import COMMON_DEFS, OUT, smooth, f, vol_filter, cutout
from cat import Cat, paw
from toys import fish, heart_plush, quilt, light_overlay, PATTERNS
from render import render, doc
from comp import paw_cut, GRAIN
from cute import cute_cat, head_strands


def peek_v(cfg, layer="full", scale=0.62):
    """layer: "full" = the 1024 icon; "bg"/"fg" = Android adaptive layers, the picture at `scale` around the centre
    (the quilt behind runs full bleed in the bg layer; the front quilt band is widened so it still reaches the edges)."""
    from parts import sparkle, yarn, party_hat, straw_hat
    u = cfg["uid"]
    W = cfg.get("W", 640)
    cx = cfg.get("cx", 512)
    cy = cfg.get("cy", 520)
    cats = []
    if cfg.get("duo"):
        d = cfg["duo"]
        k = cute_cat(u + "k", d["cx"], d["cy"], d["W"], coat=d["coat"], eyes=d["eyes"], expr=d.get("expr", "open"),
                     mouth=d.get("mouth", "w"), look=d.get("look", (0, 0)), rot=d.get("rot", 0))
        cats.append((k, d["paws"]))
    cat = cute_cat(u, cx, cy, W, coat=cfg.get("coat", "ginger"), eyes=cfg.get("eyes", "green"), expr=cfg.get("expr", "open"),
                   mouth=cfg.get("mouth", "open"), look=cfg.get("look", (0, 0)), rot=cfg.get("rot", 0),
                   eye_scale=cfg.get("eye_scale", 1.25), pupil=cfg.get("pupil", 1.0), eyes2=cfg.get("eyes2"))
    cats.append((cat, cfg.get("paws", [(cx - 200, 92), (cx + 200, 92)])))
    pal = cfg.get("back", ["#7fd6c8", "#9fe3d0", "#5fbfd6", "#b6ecdf", "#6cc9c0"])
    pats = [None, "dots", "ging", "stripe", "cross"]
    back = {(k_, r): (pal[(k_ * 2 + r) % len(pal)], pats[(k_ + r * 2) % len(pats)], False) for r in range(5) for k_ in range(5)}
    bg = quilt(u + "b", back, 290, -120, -150, seam=cfg.get("seam", "#2a9aa4"), blur=8)
    if layer == "bg":                  # the same quilt drawn straight in layer space, smaller, covering the whole layer
        S = scale
        back_x = {(k_, r): (pal[(k_ * 2 + r) % len(pal)], pats[(k_ + r * 2) % len(pats)], False) for r in range(-2, 7) for k_ in range(-2, 7)}
        bg = quilt(u + "b", back_x, 290 * S, 512 + (-120 - 512) * S, 512 + (-150 - 512) * S, seam=cfg.get("seam", "#2a9aa4"),
                   gap=10 * S, rad=26 * S, blur=4, area=(-200, -200, 1424, 1424))
    fpal = cfg.get("front", ["#ffc93d", "#ff7fae", "#a98bf0", "#ff9a6a", "#5fb4f5"])
    fpats = ["ging", "dots", None, "cross", "stripe"]
    front = {}
    for i in range(5):
        front[(i, 0)] = (fpal[i % len(fpal)], fpats[i], False)
        front[(i, 1)] = (fpal[(i + 2) % len(fpal)], fpats[(i + 3) % 5], False)
    top = cfg.get("edge", 772)
    if layer == "fg":                  # wider and deeper, so after shrinking it still reaches the layer's edges
        for i in range(-3, 8):
            for r in range(3):
                front[(i, r)] = (fpal[(i + 2 * r) % len(fpal)], fpats[(i + 3 * r) % 5], False)
        band = quilt(u + "f", front, 260, -138, top, seam="#7a3b2e", gap=10, rad=22, area=(-1000, top, 3048, 1000))
        band_shadow = f'<rect x="-1000" y="{top-20}" width="3048" height="60" fill="#3a1206" opacity="0.35" filter="url(#b14)"/>'
    else:
        band = quilt(u + "f", front, 260, -138, top, seam="#7a3b2e", gap=10, rad=22, area=(-60, top, 1144, 400))
        band_shadow = f'<rect x="-20" y="{top-20}" width="1064" height="60" fill="#3a1206" opacity="0.35" filter="url(#b14)"/>'
    toy = cfg.get("toy", "fish_side")
    tdefs, tsvg, held = "", "", ""
    if toy == "fish_side":
        tdefs, tsvg = fish(u, 862, top + 46, 290, rot=-16)
    elif toy == "fish_held":
        tdefs, held = fish(u, cx + 10, top + 6, 560, rot=-3)
    elif toy == "heart_side":
        tdefs, tsvg = heart_plush(u, 860, top - 10, 240, rot=12)
    elif toy == "yarn_side":
        yc = cfg.get("yarn", "#ff7fae")
        rgb = [int(yc[i:i + 2], 16) for i in (1, 3, 5)]
        lt = "#" + "".join(f"{int(v + (255 - v) * 0.75):02x}" for v in rgb)
        dk = "#" + "".join(f"{int(v * 0.45):02x}" for v in rgb)
        tdefs, tsvg = yarn(u, 865, top - 6, 92, col=yc, light=lt, shade=dk)
    hdefs, hsvg = "", ""
    if cfg.get("hat") == "party":
        hdefs, hsvg = party_hat(u, cx + 150, cy - 0.37 * W, 0.5 * W, rot=18)
    rays = ""
    for a in (-8, 6, 20, 34):
        p1 = (1300 * math.cos(math.radians(a)) - 60, 1300 * math.sin(math.radians(a)) - 60)
        p2 = (1300 * math.cos(math.radians(a + 6)) - 60, 1300 * math.sin(math.radians(a + 6)) - 60)
        rays += f'<path d="M-60,-60 L{f(p1[0])},{f(p1[1])} L{f(p2[0])},{f(p2[1])}Z" fill="#fff7d6" opacity="0.16"/>'
    sp = "".join(sparkle(x, y, r) for (x, y, r) in cfg.get("sparkles", [(860, 170, 34), (905, 250, 18), (140, 290, 24)]))
    if cfg.get("expr") == "sleep":
        from parts import zz
        sp += zz(800, 230, 46) + zz(860, 160, 30)
    ld, lov = light_overlay(warm=cfg.get("warm", "#fff6d8"), strength=0.5, vign=cfg.get("vign", "#06303a"), vstrength=0.38)
    defs = COMMON_DEFS + PATTERNS + tdefs + hdefs + ld + "".join(c.defs() for c, _ in cats)
    front_svg = ""
    for c, _ in cats:
        front_svg += c.silhouette() + c.ears_inner() + head_strands(c, 21, 90) + c.stripes() + c.muzzle() + c.patches() + c.face()
    front_svg += hsvg + band_shadow + band + held
    for c, pw in cats:
        for (px, r) in pw:
            front_svg += paw_cut(c, px, top + (26 if not held else -2), r, 90)
    front_svg += tsvg + sp
    if layer == "bg":
        fill = f'<rect width="1024" height="1024" fill="{cfg.get("seam", "#2a9aa4")}"/>'
        return doc(defs, fill + bg + rays + lov + GRAIN)
    if layer == "fg":
        return doc(defs, f'<g transform="translate(512 512) scale({scale}) translate(-512 -512)">{front_svg}</g>')
    return doc(defs, bg + rays + front_svg + lov + GRAIN)


V = {
    "V0_original": dict(uid="v0"),
    "V1_tilt": dict(uid="v1", rot=-10, cx=520, look=(0.2, -0.1), paws=[(312, 92), (712, 92)]),
    "V2_happy": dict(uid="v2", expr="happy"),
    "V3_wink_blep": dict(uid="v3", expr="wink", mouth="tongue"),
    "V4_hug_fish": dict(uid="v4", toy="fish_held", paws=[(512 - 130, 86), (512 + 120, 86)], look=(0, 0.4)),
    "V5_close": dict(uid="v5", W=740, cy=560, paws=[(512 - 230, 104), (512 + 230, 104)], edge=800, toy="fish_side"),
    "V6_heart_pink": dict(uid="v6", toy="heart_side", look=(0.6, 0.3),
                          back=["#ffc2d6", "#ffd6e4", "#ffb0c8", "#ffe0ea", "#ffa8c2"], seam="#f07aa0",
                          front=["#5fd3c0", "#ffc93d", "#a98bf0", "#5fb4f5", "#ff9a6a"], vign="#5a1040", warm="#fff0f6"),
    "V7_yarn_lilac": dict(uid="v7", toy="yarn_side", look=(0.8, 0.5),
                          back=["#c9b6ff", "#d8ccff", "#b49bff", "#e2d8ff", "#bfaaff"], seam="#8f6cf2",
                          front=["#ffc93d", "#5fd3c0", "#ff9a6a", "#ff7fae", "#5fb4f5"], vign="#2a1660", warm="#fff0fa"),
    "V8_sunny": dict(uid="v8", look=(0.0, -0.5), mouth="open",
                     back=["#ffd36b", "#ffe08a", "#ffc061", "#ffeaa8", "#ffcf73"], seam="#f0a03a",
                     front=["#2fb3ad", "#ff7fae", "#a98bf0", "#5fb4f5", "#ff9a6a"], vign="#6a3000", warm="#fff8d0"),
    "V9_duo": dict(uid="v9", cx=352, cy=556, W=520, toy="none", look=(0.6, 0.1), rot=-4, paws=[(352 - 140, 80), (352 + 140, 80)],
                   duo=dict(cx=760, cy=600, W=410, coat="white", eyes="blue", look=(-0.7, 0.1), rot=7,
                            paws=[(760 - 100, 66), (760 + 105, 66)]),
                   sparkles=[(900, 150, 30), (950, 230, 16), (120, 230, 22)]),
}

LILAC = dict(toy="yarn_side", back=["#c9b6ff", "#d8ccff", "#b49bff", "#e2d8ff", "#bfaaff"], seam="#8f6cf2",
             front=["#ffc93d", "#5fd3c0", "#ff9a6a", "#ff7fae", "#5fb4f5"], vign="#2a1660", warm="#fff0fa")


def g(uid, **kw):
    d = dict(LILAC); d.update(uid=uid); d.update(kw)
    return d


G = {
    "G01_ginger_look": g("g1", coat="ginger", eyes="green", look=(0.8, 0.5)),
    "G02_grey_happy": g("g2", coat="grey", eyes="blue", expr="happy", mouth="open", yarn="#ffc93d"),
    "G03_white_hearts": g("g3", coat="white", eyes="blue", expr="heart", mouth="open"),
    "G04_biscuit_wink": g("g4", coat="black", eyes="green", expr="wink", mouth="tongue", yarn="#5fd3c0"),
    "G05_calico_wow": g("g5", coat="calico", eyes="amber", mouth="o", pupil=1.28, look=(0.3, 0.2), yarn="#5fb4f5"),
    "G06_cream_sleepy": g("g6", coat="cream", eyes="teal", expr="sleep", mouth="w", yarn="#a98bf0"),
    "G07_tux_smile": g("g7", coat="tux", eyes="yellow", look=(0.0, -0.4), yarn="#ff9a6a"),
    "G08_grey_blep": g("g8", coat="grey", eyes="green", mouth="tongue", look=(0.6, 0.4)),
    "G09_ginger_happy_blep": g("g9", coat="ginger", eyes="green", expr="happy", mouth="tongue", yarn="#5fd3c0"),
    "G10_calico_hearts": g("g10", coat="calico", eyes="amber", expr="heart", mouth="open", yarn="#ffc93d"),
}

BGS = {
    "lilac": dict(back=["#c9b6ff", "#d8ccff", "#b49bff", "#e2d8ff", "#bfaaff"], seam="#8f6cf2", vign="#2a1660", warm="#fff0fa"),
    "teal": dict(back=["#7fd6c8", "#9fe3d0", "#5fbfd6", "#b6ecdf", "#6cc9c0"], seam="#2a9aa4", vign="#06303a", warm="#fff6d8"),
    "pink": dict(back=["#ffc2d6", "#ffd6e4", "#ffb0c8", "#ffe0ea", "#ffa8c2"], seam="#f07aa0", vign="#5a1040", warm="#fff0f6"),
    "sunny": dict(back=["#ffd36b", "#ffe08a", "#ffc061", "#ffeaa8", "#ffcf73"], seam="#f0a03a", vign="#6a3000", warm="#fff8d0"),
    "sky": dict(back=["#a8d8ff", "#c4e4ff", "#8fcaff", "#d6ecff", "#9fd2ff"], seam="#4a9ae0", vign="#0a2a5a", warm="#f4fbff"),
    "mint": dict(back=["#b8f0d8", "#cdf6e4", "#9fe8c8", "#dcf9ec", "#aaeccf"], seam="#3fbf8f", vign="#063a28", warm="#f6fff8"),
    "peach": dict(back=["#ffcfb0", "#ffdcc4", "#ffbf9a", "#ffe6d6", "#ffc6a6"], seam="#f08a5d", vign="#5a2010", warm="#fff6ee"),
    "night": dict(back=["#3e5aa8", "#4a68b8", "#344e96", "#5574c4", "#3a56a0"], seam="#1a2a5e", vign="#050a20", warm="#d6e4ff"),
}


def t(uid, bg, **kw):
    d = dict(LILAC); d.update(BGS[bg]); d.update(uid=uid, coat="tux"); d.update(kw)
    return d


T = {
    "T01_lilac_yellow_smile": t("t1", "lilac", eyes="yellow", look=(0.0, -0.4), yarn="#ff9a6a"),
    "T02_teal_green_happy": t("t2", "teal", eyes="green", expr="happy", mouth="open", yarn="#ff7fae"),
    "T03_pink_blue_hearts": t("t3", "pink", eyes="blue", expr="heart", mouth="open", yarn="#5fd3c0"),
    "T04_sunny_amber_wink": t("t4", "sunny", eyes="amber", expr="wink", mouth="tongue", yarn="#5fb4f5"),
    "T05_sky_odd_eyes": t("t5", "sky", eyes="yellow", eyes2="blue", look=(0.0, -0.3), yarn="#ffc93d"),
    "T06_mint_teal_wow": t("t6", "mint", eyes="teal", mouth="o", pupil=1.28, look=(0.3, 0.2), yarn="#ff7fae"),
    "T07_peach_green_blep": t("t7", "peach", eyes="green", mouth="tongue", look=(0.6, 0.4), yarn="#a98bf0"),
    "T08_night_sleepy": t("t8", "night", eyes="yellow", expr="sleep", mouth="w", yarn="#ffc93d",
                          front=["#ffc93d", "#5fd3c0", "#a98bf0", "#ff7fae", "#5fb4f5"]),
    "T09_lilac_blue_look": t("t9", "lilac", eyes="blue", mouth="w", look=(0.9, 0.6), yarn="#5fd3c0"),
    "T10_pink_amber_smile": t("t10", "pink", eyes="amber", mouth="open", look=(-0.3, -0.2), yarn="#ffc93d"),
}

if __name__ == "__main__" and len(sys.argv) > 1 and sys.argv[1] == "T":
    here = os.path.dirname(os.path.abspath(__file__))
    os.makedirs(os.path.join(here, "p7"), exist_ok=True)
    for k in T:   # one page per icon: a long sequence in one page sometimes leaves a dark band in the blur
        render([(peek_v(T[k]), os.path.join(here, "p7", f"{k}.png"), 1024)])
    print("ok", list(T))
    sys.exit()

if __name__ == "__main__" and len(sys.argv) > 1 and sys.argv[1] == "G":
    here = os.path.dirname(os.path.abspath(__file__))
    os.makedirs(os.path.join(here, "p5g"), exist_ok=True)
    render([(peek_v(G[k]), os.path.join(here, "p5g", f"{k}.png"), 1024) for k in G])
    print("ok", list(G))
    sys.exit()

if __name__ == "__main__":
    which = sys.argv[1:] or list(V)
    here = os.path.dirname(os.path.abspath(__file__))
    os.makedirs(os.path.join(here, "p5"), exist_ok=True)
    render([(peek_v(V[k]), os.path.join(here, "p5", f"{k}.png"), 1024) for k in which])
    print("ok", which)
