# Nyatto wordmark: puffy letters cut from the teal quilt-tile mosaic; the app icon's tuxedo cat peeks over the final "o"
# (head behind the letter, paws over its top edge), so all six letters stay readable.
# The cat layers (cat/head.png, cat/blink.png, cat/paws.png) come from Tools/Icon/Cute/logo_cat.py.
# Needs Pillow, numpy and scipy. Usage: python logo.py [outdir]  ->  Logo.png, LogoBlink.png, LogoBlinkBox.txt
# (copy those three into Assets/Pawtchwork/Resources/Art). LOGO_WAY=candy gives the many-coloured version.
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage as ndi

SS = 2                                   # supersample
import os
FONT = os.environ.get('LOGO_FONT', 'Fredoka-Bold.ttf')
if not os.path.exists(FONT):
    # run from Tools/Logo inside the project: use the game's own copy of the font
    FONT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Pawtchwork', 'Resources', 'Fonts', os.path.basename(FONT))
FATTEN = float(os.environ.get('LOGO_FAT', '5.5'))      # grow the glyphs (final px) for a chunkier, puffier weight
FS = 330 * SS                            # font size (work px)
INK = (58, 33, 24)                       # same ink as the icon
TEALS = ['#19B5A8', '#22C3B3', '#14A79F', '#2BCDBD', '#1CB0B6']
GROUT = '#0F9993'
SIDE_TEAL = (10, 108, 120)
POPS = ['#FFD23F', '#FF8FA3', '#8CB8FF', '#C7A6F7']
FUR, FUR_L, FUR_D, CREAM, PINK = '#FF9A3C', '#FFB55E', '#E2701F', '#FFF1DC', '#FF8FA3'
SIDE_FUR = (196, 92, 24)
TILE_HI = os.environ.get('LOGO_TILEHI', '0') == '1'   # little highlight strip on every tile
GLOSS = float(os.environ.get('LOGO_GLOSS', '0.25'))       # top-lit band on every stroke (0 = off)
LIFT = float(os.environ.get('LOGO_LIFT', '0.22'))         # lighter towards the top of each letter
TILE_DIV = float(os.environ.get('LOGO_TILEDIV', '2.8'))  # tiles per x-height
O = 9 * SS                               # ink outline
D = 30 * SS                              # extrusion depth
B = 15 * SS                              # sticker border
CW, CH = 2300 * SS, 900 * SS             # work canvas (cropped at the end)


def hexrgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def lighten(c, k=1.12, add=14):
    return tuple(min(255, int(v * k + add)) for v in c)


def dilate(a, r):
    """a: float mask 0..1 -> mask grown by r px with a soft edge"""
    dist = ndi.distance_transform_edt(a < 0.5)
    return np.clip(r + 0.5 - dist, 0.0, 1.0)


def place(img, anchor, X, Y, theta, scale, resample=Image.BICUBIC):
    """rotate (theta degrees, clockwise on screen) and scale img about anchor, put the anchor at canvas (X, Y).
    returns (cropped image, (x0, y0))"""
    w, h = img.size
    t = math.radians(theta); c, s = math.cos(t), math.sin(t)
    xs, ys = [], []
    for px, py in ((0, 0), (w, 0), (w, h), (0, h)):
        dx, dy = (px - anchor[0]) * scale, (py - anchor[1]) * scale
        xs.append(X + c * dx - s * dy); ys.append(Y + s * dx + c * dy)
    x0, y0 = int(math.floor(min(xs))) - 2, int(math.floor(min(ys))) - 2
    x1, y1 = int(math.ceil(max(xs))) + 2, int(math.ceil(max(ys))) + 2
    Xl, Yl = X - x0, Y - y0
    a = c / scale; b = s / scale; c0 = -(c * Xl + s * Yl) / scale + anchor[0]
    d = -s / scale; e = c / scale; f = (s * Xl - c * Yl) / scale + anchor[1]
    out = img.transform((x1 - x0, y1 - y0), Image.AFFINE, (a, b, c0, d, e, f), resample=resample)
    return out, (x0, y0)


class Canvas:
    def __init__(self):
        self.rgb = np.zeros((CH, CW, 3), np.float32)
        self.a = np.zeros((CH, CW), np.float32)
        self.sil = np.zeros((CH, CW), np.float32)

    def over(self, x0, y0, rgb, a):
        h, w = a.shape
        xa, ya = max(0, x0), max(0, y0)
        xb, yb = min(CW, x0 + w), min(CH, y0 + h)
        if xb <= xa or yb <= ya: return
        sa = a[ya - y0:yb - y0, xa - x0:xb - x0]
        sr = rgb[ya - y0:yb - y0, xa - x0:xb - x0] if isinstance(rgb, np.ndarray) else np.array(rgb, np.float32)[None, None, :]
        da = self.a[ya:yb, xa:xb]; dr = self.rgb[ya:yb, xa:xb]
        oa = sa + da * (1 - sa)
        num = sr * sa[..., None] + dr * (da * (1 - sa))[..., None]
        self.rgb[ya:yb, xa:xb] = np.where(oa[..., None] > 1e-5, num / np.maximum(oa, 1e-5)[..., None], 0)
        self.a[ya:yb, xa:xb] = oa

    def mark(self, x0, y0, a):
        h, w = a.shape
        xa, ya = max(0, x0), max(0, y0); xb, yb = min(CW, x0 + w), min(CH, y0 + h)
        self.sil[ya:yb, xa:xb] = np.maximum(self.sil[ya:yb, xa:xb], a[ya - y0:yb - y0, xa - x0:xb - x0])


def bevel(face, rgb, strength=1.0):
    """pillow emboss: light rim on the upper-left edges, soft shade on the lower-right ones"""
    binm = face > 0.5
    dist = ndi.distance_transform_edt(binm)
    blur = ndi.gaussian_filter(face, 5 * SS)
    gy, gx = np.gradient(blur)
    mag = np.sqrt(gx * gx + gy * gy) + 1e-6
    nx, ny = -gx / mag, -gy / mag                      # outward normal
    lx, ly = -0.45, -0.89                              # towards the light (up-left)
    ndl = nx * lx + ny * ly
    edge = np.clip(mag / mag.max() * 3.0, 0, 1)
    def band(lo, hi, soft):
        return np.clip((dist - lo) / soft, 0, 1) * np.clip((hi - dist) / soft, 0, 1)
    hi = band(3.0 * SS, 12 * SS, 2.5 * SS) * np.clip(ndl * 1.5, 0, 1) * edge * 0.62 * strength
    lo = np.clip((20 * SS - dist) / (20 * SS), 0, 1) * np.clip(-ndl * 1.3, 0, 1) * edge * 0.34 * strength
    out = rgb * (1 - lo[..., None]) + np.array([8, 40, 60], np.float32) * lo[..., None]
    out = out * (1 - hi[..., None]) + 255.0 * hi[..., None]
    return out


def add_piece(cv, face_img, rgb_img, pos, side_rgb, depth=D, outline=O, bevel_k=1.0, gloss=True):
    """face_img: 'L' mask, rgb_img: 'RGB' texture (both already placed), pos: canvas (x0, y0)"""
    m = depth + outline + 6
    face = np.pad(np.asarray(face_img, np.float32) / 255.0, m)
    rgb = np.pad(np.asarray(rgb_img, np.float32), ((m, m), (m, m), (0, 0)), mode='edge')
    x0, y0 = pos[0] - m, pos[1] - m
    side = face.copy()
    if depth > 0:
        # sweep the face downwards
        side = ndi.maximum_filter1d(face, size=depth + 1, axis=0, origin=depth // 2)
        side = np.maximum(side, face)
    dark_outer = dilate(side, outline)
    dark_face = dilate(face, outline)
    cv.over(x0, y0, INK, dark_outer)
    if depth > 0:
        # side wall: a little lighter towards the bottom edge so it reads as a rounded lip
        sr = np.zeros(face.shape + (3,), np.float32) + np.array(side_rgb, np.float32)
        cv.over(x0, y0, sr, side)
        cv.over(x0, y0, INK, dark_face)
    if LIFT > 0 and gloss:
        ys = np.where(face.max(axis=1) > 0.5)[0]
        if len(ys):
            t = np.clip((np.arange(face.shape[0]) - ys[0]) / max(1, ys[-1] - ys[0]), 0, 1)[:, None, None]
            rgb = rgb * (1 - LIFT * (1 - t)) + 255.0 * LIFT * (1 - t) * 0.9 - rgb * 0.10 * t * LIFT * 2
    if GLOSS > 0 and gloss:
        g = int(22 * SS)
        shifted = np.zeros_like(face); shifted[g:] = face[:-g]
        gl = ndi.gaussian_filter(face * (1 - shifted), 1.5 * SS) * face * GLOSS
        rgb = rgb * (1 - gl[..., None]) + 255.0 * gl[..., None]
    cv.over(x0, y0, bevel(face, rgb, bevel_k), face)
    cv.mark(x0, y0, dark_outer)


# ------------------------------------------------------------------ mosaic letters
def tile_texture(w, h, mask, ts, rnd, origin=(0, 0), pops=1, pal=None):
    """teal mosaic covering (w, h); mask ('L') says where the glyph is, so pops land on whole tiles"""
    tiles_c, grout_c = (pal[0], pal[1]) if pal else ([hexrgb(t) for t in TEALS], hexrgb(GROUT))
    im = Image.new('RGB', (w, h), grout_c)
    d = ImageDraw.Draw(im)
    gap = ts * 0.06
    ma = np.asarray(mask, np.float32) / 255.0
    cells = []
    nx = int(math.ceil((w - origin[0]) / ts)) + 2
    ny = int(math.ceil((h - origin[1]) / ts)) + 2
    for j in range(-2, ny):
        for i in range(-2, nx):
            x0 = origin[0] + i * ts; y0 = origin[1] + j * ts
            xa, ya, xb, yb = int(max(0, x0)), int(max(0, y0)), int(min(w, x0 + ts)), int(min(h, y0 + ts))
            cov = float(ma[ya:yb, xa:xb].mean()) if xb > xa and yb > ya and (xb - xa) * (yb - ya) > 0.6 * ts * ts else 0.0
            cells.append((i, j, x0, y0, cov))
    full = [c for c in cells if c[4] > 0.93]
    rnd.shuffle(full)
    popset = {(c[0], c[1]): None for c in full[:pops]}
    for i, j, x0, y0, cov in cells:
        col = rnd.choice(tiles_c)
        if (i, j) in popset:
            col = hexrgb(POP_CYCLE.pop(0)); POP_CYCLE.append('#%02X%02X%02X' % col)
        d.rounded_rectangle([x0 + gap, y0 + gap, x0 + ts - gap, y0 + ts - gap], radius=ts * 0.2, fill=col)
        if TILE_HI:
            d.rounded_rectangle([x0 + ts * 0.14, y0 + ts * 0.11, x0 + ts * 0.86, y0 + ts * 0.25], radius=ts * 0.07, fill=lighten(col, 1.1, 16))
    return im


POP_CYCLE = list(POPS)


def mix(c, d, t): return tuple(int(c[i] + (d[i] - c[i]) * t) for i in range(3))


def palette(base):
    """tile shades, grout and side wall for one base colour"""
    b = hexrgb(base) if isinstance(base, str) else base
    tiles = [mix(b, (255, 255, 255), t) if t >= 0 else mix(b, (0, 40, 60), -t) for t in (0.0, 0.10, -0.07, 0.17, -0.03)]
    return tiles, mix(b, (0, 50, 70), 0.24), mix(b, (10, 30, 70), 0.50)


FAT_OF = {'M': 1.0, 'e': 0.45, 'o': 0.9, 'w': 1.0, 's': 0.6, 'a': 0.6, 'c': 0.85, 'N': 1.0, 'y': 0.75, 't': 0.8}


def glyph(ch, scale_hint=1.0):
    ft = ImageFont.truetype(FONT, int(FS * scale_hint))
    fat = FATTEN * FAT_OF.get(ch, 1.0)
    x0, y0, x1, y1 = ft.getbbox(ch, anchor='ls')
    P = 8 + int(fat * SS) + 2
    w, h = (x1 - x0) + 2 * P, (y1 - y0) + 2 * P
    m = Image.new('L', (w, h), 0)
    ImageDraw.Draw(m).text((P - x0, P - y0), ch, font=ft, fill=255, anchor='ls')
    if fat > 0:
        m = Image.fromarray((dilate(np.asarray(m, np.float32) / 255.0, fat * SS) * 255).astype(np.uint8), 'L')
    # metrics relative to the local image: baseline y, bbox centre
    return m, dict(base=P - y0, cx=w / 2.0, cy=h / 2.0, adv=ft.getlength(ch), left=x0, right=x1, top=y0, bottom=y1, P=P)


# ------------------------------------------------------------------ the cat
def cat_head(u, blink=False):
    """the icon's marmalade tile-cat head; u = half width unit in work px. returns RGBA, centre at image centre"""
    S = int(u * 2.6)
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    ink = INK
    cx, cy = S / 2, S * 0.54
    def Pt(x, y): return (cx + x * u, cy + y * u)
    ow = u * 0.075
    def poly(pts, fill, grow=0, dd=None):
        dd = dd or d
        pts = [Pt(*p) for p in pts]
        if grow:
            dd.line(pts + [pts[0]], fill=fill, width=int(grow * 2), joint='curve')
            for p in pts: dd.ellipse([p[0] - grow, p[1] - grow, p[0] + grow, p[1] + grow], fill=fill)
        dd.polygon(pts, fill=fill)
    # a round face, so the head reads as the "o" of Nyatto; ears stand up like an ascender
    earL = [(-0.84, -0.12), (-0.8, -1.04), (-0.16, -0.72)]
    earR = [(0.84, -0.12), (0.8, -1.04), (0.16, -0.72)]
    box = [Pt(-0.9, 0)[0], Pt(0, -0.77)[1], Pt(0.9, 0)[0], Pt(0, 0.85)[1]]
    for e in (earL, earR): poly(e, ink, ow * 1.6)
    d.ellipse([box[0] - ow, box[1] - ow, box[2] + ow, box[3] + ow], fill=ink)
    for e in (earL, earR): poly(e, FUR, ow * 0.5)
    for s in (-1, 1): poly([(s * 0.72, -0.46), (s * 0.72, -0.86), (s * 0.42, -0.68)], PINK, ow * 0.3)
    d.ellipse(box, fill=FUR)
    mask = Image.new('L', (S, S), 0)
    ImageDraw.Draw(mask).ellipse(box, fill=255)
    lay = Image.new('RGBA', (S, S), (0, 0, 0, 0)); ld = ImageDraw.Draw(lay)
    ld.ellipse([Pt(-0.78, 0)[0], Pt(0, 0.12)[1], Pt(0.78, 0)[0], Pt(0, 1.25)[1]], fill=CREAM)
    ld.ellipse([Pt(-0.6, 0)[0], Pt(0, -0.69)[1], Pt(0.6, 0)[0], Pt(0, -0.5)[1]], fill=FUR_L)
    for x, hh in ((-0.22, 0.26), (0, 0.34), (0.22, 0.26)):
        ld.rounded_rectangle([Pt(x - 0.055, 0)[0], Pt(0, -0.74)[1], Pt(x + 0.055, 0)[0], Pt(0, -0.74 + hh)[1]], radius=u * 0.055, fill=FUR_D)
    for s in (-1, 1):
        for y in (0.1, 0.27):
            xs = sorted([Pt(s * 0.92, 0)[0], Pt(s * 0.66, 0)[0]])
            ld.rounded_rectangle([xs[0], Pt(0, y - 0.045)[1], xs[1], Pt(0, y + 0.045)[1]], radius=u * 0.045, fill=FUR_D)
    im.paste(lay, (0, 0), Image.composite(lay.split()[3], Image.new('L', (S, S), 0), mask))
    d = ImageDraw.Draw(im)
    for s in (-1, 1):
        ex, ey, r = s * 0.42, 0.0, 0.25
        if blink:
            wv = max(2, int(u * 0.06))
            d.arc([Pt(ex - r * 0.85, 0)[0], Pt(0, ey - r * 0.75)[1], Pt(ex + r * 0.85, 0)[0], Pt(0, ey + r * 0.55)[1]], 15, 165, fill=ink, width=wv)
        else:
            d.ellipse([Pt(ex - r, 0)[0], Pt(0, ey - r * 1.08)[1], Pt(ex + r, 0)[0], Pt(0, ey + r * 1.08)[1]], fill=ink)
            d.ellipse([Pt(ex - r * 0.8, 0)[0], Pt(0, ey - r * 0.75)[1], Pt(ex + r * 0.8, 0)[0], Pt(0, ey + r * 0.98)[1]], fill='#5B3A8C')
            d.ellipse([Pt(ex - r * 0.62, 0)[0], Pt(0, ey - r * 0.3)[1], Pt(ex + r * 0.62, 0)[0], Pt(0, ey + r * 0.95)[1]], fill='#7FD6C2')
            d.ellipse([Pt(ex - r * 0.5, 0)[0], Pt(0, ey - r * 0.6)[1], Pt(ex + r * 0.5, 0)[0], Pt(0, ey + r * 0.55)[1]], fill=ink)
            d.ellipse([Pt(ex - r * 0.62, 0)[0], Pt(0, ey - r * 0.8)[1], Pt(ex - r * 0.02, 0)[0], Pt(0, ey - r * 0.2)[1]], fill='white')
            d.ellipse([Pt(ex + r * 0.18, 0)[0], Pt(0, ey + r * 0.3)[1], Pt(ex + r * 0.48, 0)[0], Pt(0, ey + r * 0.6)[1]], fill='white')
        d.ellipse([Pt(s * 0.66 - 0.13, 0)[0], Pt(0, 0.32)[1], Pt(s * 0.66 + 0.13, 0)[0], Pt(0, 0.48)[1]], fill='#FFB3BF')
    poly([(-0.075, 0.3), (0.075, 0.3), (0, 0.39)], PINK, u * 0.025)
    wv = max(2, int(u * 0.05))
    for s in (-1, 1):
        bx = sorted([Pt(0, 0)[0], Pt(s * 0.2, 0)[0]])
        d.arc([bx[0], Pt(0, 0.3)[1], bx[1], Pt(0, 0.54)[1]], 0, 180, fill=ink, width=wv)
    d.line([Pt(0, 0.39), Pt(0, 0.43)], fill=ink, width=wv)
    return im, (cx, cy)


def cat_body(bw, bh):
    """the stem of the i: a long marmalade cat body. returns (mask, rgb), anchor = bottom centre"""
    P = 8
    w, h = int(bw + 2 * P), int(bh + 2 * P)
    m = Image.new('L', (w, h), 0)
    box = [P, P, P + bw, P + bh]
    ImageDraw.Draw(m).rounded_rectangle(box, radius=bw * 0.42, fill=255)
    rgb = Image.new('RGB', (w, h), FUR)
    d = ImageDraw.Draw(rgb)
    # cream tummy
    d.ellipse([P + bw * 0.2, P + bh * 0.34, P + bw * 0.8, P + bh * 1.2], fill=CREAM)
    # tabby stripes hugging both flanks
    for k, y in enumerate((0.36, 0.54, 0.72)):
        for s in (0, 1):
            x0 = P - 4 if s == 0 else P + bw * 0.74
            x1 = P + bw * 0.26 if s == 0 else P + bw + 4
            d.rounded_rectangle([x0, P + bh * y - bw * 0.055, x1, P + bh * y + bw * 0.055], radius=bw * 0.055, fill=FUR_D)
    return m, rgb, (w / 2.0, P + bh)


def star(r):
    S = int(r * 2 + 8)
    m = Image.new('L', (S, S), 0)
    c = S / 2
    k = 0.3
    ImageDraw.Draw(m).polygon([(c, c - r), (c + r * k, c - r * k), (c + r, c), (c + r * k, c + r * k), (c, c + r), (c - r * k, c + r * k), (c - r, c), (c - r * k, c - r * k)], fill=255)
    return m


def loose_tile(ts, col):
    P = 6
    S = int(ts + 2 * P)
    m = Image.new('L', (S, S), 0)
    ImageDraw.Draw(m).rounded_rectangle([P, P, P + ts, P + ts], radius=ts * 0.22, fill=255)
    rgb = Image.new('RGB', (S, S), col)
    ImageDraw.Draw(rgb).rounded_rectangle([P + ts * 0.14, P + ts * 0.12, P + ts * 0.86, P + ts * 0.3], radius=ts * 0.08, fill=lighten(hexrgb(col), 1.08, 22))
    return m, rgb


# ------------------------------------------------------------------ layout
def build(blink=False, seed=int(os.environ.get('LOGO_SEED', '14'))):
    global POP_CYCLE
    POP_CYCLE = list(POPS)
    rnd = random.Random(seed)
    cv = Canvas()
    word = 'Nyatto'
    #          N     y     a     t     t     o
    scale = [1.24, 1.04, 1.02, 1.06, 1.06, 1.06]
    jit =   [-6.0,  5.0, -4.0,  4.0, -5.0,  5.0]
    T = float(os.environ.get('LOGO_TRACK', '-3'))
    track = [T + 4, T, T, T - 6, T + float(os.environ.get('LOGO_TO', '30')), 0]   # extra space after each letter (final px)
    pops =  [2, 1, 1, 1, 2, 1]
    way = os.environ.get('LOGO_WAY', 'aqua')
    if way == 'candy':
        bases = ['#FF7396', '#FFC02E', '#1FC4B4', '#4FA3FF', '#A688F8', '#FF7396']
    elif way == 'cream':
        bases = ['#FFF4E2'] * 6
    elif way == 'aqua':
        bases = ['#27D3C3'] * 6
    else:
        bases = ['#1DBBAE'] * 6
    xh = None
    items = []
    x = 0.0
    for k, ch in enumerate(word):
        m, g = glyph(ch)
        if ch == 'a': xh = -g['top']
        items.append(dict(ch=ch, m=m, g=g, x=x, s=scale[k], jit=jit[k], pops=pops[k], pal=palette(bases[k])))
        adv = g['adv'] * scale[k]
        items[-1]['adv'] = adv
        x += adv + track[k] * SS
    total = x
    X0 = (CW - total) / 2.0
    cxm = CW / 2.0; hw = total / 2.0
    A = 40 * SS
    BASE = CH * 0.74
    def baseline(xc): return BASE - A * (1 - ((xc - cxm) / hw) ** 2)
    def slope(xc): return math.degrees(math.atan(A * 2 * (xc - cxm) / (hw * hw)))
    ts = xh / TILE_DIV

    def pose(it):
        g = it['g']
        gx = X0 + it['x'] + (g['left'] + g['right']) / 2.0 * it['s']        # bbox centre on the canvas
        by = baseline(gx)
        gy = by + (g['top'] + g['bottom']) / 2.0 * it['s']
        return gx, gy, slope(gx) + it['jit']

    # the cat peeks over the "o": its head goes in first, behind every letter; its paws go on last, over the o's top edge
    o_it = items[-1]; og = o_it['g']
    ox, oy, oang = pose(o_it)
    ow_ = (og['right'] - og['left']) * o_it['s']; oh_ = (og['bottom'] - og['top']) * o_it['s']
    cat_dir = os.environ.get('LOGO_CAT', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'cat'))
    head_l = Image.open(os.path.join(cat_dir, 'blink.png' if blink else 'head.png')).convert('RGBA')
    paws_l = Image.open(os.path.join(cat_dir, 'paws.png')).convert('RGBA')
    LAYER_HEAD_W, ANCHOR = 782.0, (512.0, 748.0)                 # head width and the paws' centre line in the layer
    k_cat = float(os.environ.get('LOGO_CATW', '1.75')) * ow_ / LAYER_HEAD_W
    t = math.radians(oang)
    dip = oh_ / 2.0 - float(os.environ.get('LOGO_DIP', '0.16')) * ow_   # the paws sit on the o's top rim
    shift = float(os.environ.get('LOGO_CATDX', '0.06')) * ow_          # a touch right, away from the t
    ax = ox + math.sin(t) * dip + math.cos(t) * shift
    ay = oy - math.cos(t) * dip + math.sin(t) * shift
    cat_ang = oang + float(os.environ.get('LOGO_CATROT', '0'))

    def put_layer(layer, sil=True):
        pl, pos = place(layer, ANCHOR, ax, ay, cat_ang, k_cat)
        arr = np.asarray(pl, np.float32)
        a = arr[..., 3] / 255.0
        cv.over(pos[0], pos[1], arr[..., :3], a)
        if sil: cv.mark(pos[0], pos[1], np.clip((a - 0.45) / 0.3, 0, 1))
        return (pos[0], pos[1], pos[0] + pl.size[0], pos[1] + pl.size[1])

    head_box = put_layer(head_l)

    for k in list(range(len(items)))[::-1]:
        it = items[k]; g = it['g']
        gx, gy, ang = pose(it)
        # tiles line up with the baseline of the letter
        tex = tile_texture(it['m'].size[0], it['m'].size[1], it['m'], ts, rnd, origin=(g['P'] - ts * 0.5 * rnd.random(), g['base'] - ts * 6), pops=it['pops'] if way != 'candy' else 0, pal=it['pal'])
        pm, pos = place(it['m'], (g['cx'], g['cy']), gx, gy, ang, it['s'])
        pt, _ = place(tex, (g['cx'], g['cy']), gx, gy, ang, it['s'])
        add_piece(cv, pm, pt, pos, it['pal'][2] if way != 'cream' else SIDE_TEAL)

    put_layer(paws_l)

    # loose tiles and sparkles
    left = X0; right = X0 + total
    decor = [
        ('tile', left - 6 * SS, baseline(left) - 250 * SS, 58, '#FF8FA3', -18),
        ('tile', left + 86 * SS, baseline(left) - 318 * SS, 40, '#FFD23F', 14),
        ('star', left + 250 * SS, baseline(left + 250 * SS) - 272 * SS, 30, '#FFFFFF', 0),
        ('star', cxm + 40 * SS, baseline(cxm) - 250 * SS, 22, '#FFF3B0', 0),
        ('star', right - 330 * SS, baseline(right) - 330 * SS, 18, '#FFFFFF', 0),
    ]
    for kind, px, py, size, col, rot in decor:
        if size <= 0: continue
        if kind == 'tile':
            m, rgb = loose_tile(size * SS, col)
            pm, pos = place(m, (m.size[0] / 2, m.size[1] / 2), px, py, rot, 1.0)
            pt, _ = place(rgb, (m.size[0] / 2, m.size[1] / 2), px, py, rot, 1.0)
            side = tuple(int(v * 0.68) for v in hexrgb(col))
            add_piece(cv, pm, pt, pos, side, depth=int(D * 0.45), outline=int(O * 0.85), bevel_k=0.7)
        else:
            m = star(size * SS)
            pm, pos = place(m, (m.size[0] / 2, m.size[1] / 2), px, py, 8, 1.0)
            rgb = Image.new('RGB', pm.size, col)
            add_piece(cv, pm, rgb, pos, (0, 0, 0), depth=0, outline=int(O * 0.8), bevel_k=0.0)

    # sticker border + drop shadow under everything
    border = dilate(cv.sil, B)
    shadow = ndi.gaussian_filter(np.roll(border, 14 * SS, axis=0), 9 * SS) * 0.42
    out = Canvas()
    out.over(0, 0, (46, 24, 40), shadow)
    out.over(0, 0, (255, 250, 240), border)
    out.over(0, 0, cv.rgb, cv.a)
    rgba = np.dstack([np.clip(out.rgb, 0, 255), np.clip(out.a, 0, 1) * 255]).astype(np.uint8)
    return Image.fromarray(rgba, 'RGBA'), head_box


if __name__ == '__main__':
    outdir = sys.argv[1] if len(sys.argv) > 1 else '.'
    im, hb = build(False)
    bbox = im.getbbox()
    pad = 10 * SS
    box = (max(0, bbox[0] - pad), max(0, bbox[1] - pad), min(CW, bbox[2] + pad), min(CH, bbox[3] + pad))
    box = (box[0] // SS * SS, box[1] // SS * SS, -(-box[2] // SS) * SS, -(-box[3] // SS) * SS)     # multiple of SS
    logo = im.crop(box)
    final = logo.resize((logo.size[0] // SS, logo.size[1] // SS), Image.LANCZOS)
    final.save(f'{outdir}/Logo.png')
    # closed-eye patch: the same picture with the cat blinking, cut to the head's box so the game can lay it on top
    im2, _ = build(True)
    blink = im2.crop(box).resize(final.size, Image.LANCZOS)
    d = np.abs(np.asarray(blink, np.int16) - np.asarray(final, np.int16)).max(axis=2) > 6
    ys, xs = np.nonzero(d)
    pad = 4
    hbx = (max(0, xs.min() - pad), max(0, ys.min() - pad), min(final.size[0], xs.max() + 1 + pad), min(final.size[1], ys.max() + 1 + pad))
    blink.crop(hbx).save(f'{outdir}/LogoBlink.png')
    with open(f'{outdir}/LogoBlinkBox.txt', 'w') as f:
        f.write('%d %d %d %d %d %d\n' % (hbx + final.size))          # x0 y0 x1 y1 (from the top-left), logo width height
    print('logo', final.size, 'blink box', hbx)
