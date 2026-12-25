from PIL import Image, ImageDraw, ImageFilter
import random, math
S = 2048
def tiles(scale=1.0):
    im = Image.new('RGB', (S, S), '#0E8F8C')
    d = ImageDraw.Draw(im)
    rnd = random.Random(7)
    n = 6; g = S / n; gap = g * 0.07
    teal = ['#19B5A8', '#22C3B3', '#14A79F', '#2BCDBD', '#1CB0B6']
    pop = {(0, 1): '#FFD23F', (5, 0): '#FF8FA3', (1, 5): '#FF8FA3', (4, 5): '#FFD23F', (5, 3): '#8CB8FF', (0, 4): '#C7A6F7'}
    for y in range(n):
        for x in range(n):
            c = pop.get((x, y), rnd.choice(teal))
            x0, y0 = x * g + gap, y * g + gap
            d.rounded_rectangle([x0, y0, x0 + g - 2 * gap, y0 + g - 2 * gap], radius=g * 0.18, fill=c)
            # top highlight
            d.rounded_rectangle([x0 + g * 0.1, y0 + g * 0.08, x0 + g - 2 * gap - g * 0.1, y0 + g * 0.2], radius=g * 0.06, fill=tuple(min(255, int(v * 1.12 + 14)) for v in Image.new('RGB', (1, 1), c).getpixel((0, 0))))
    # soft centre glow
    glow = Image.new('L', (S, S), 0)
    ImageDraw.Draw(glow).ellipse([S * 0.1, S * 0.1, S * 0.9, S * 0.9], fill=150)
    glow = glow.filter(ImageFilter.GaussianBlur(S * 0.12))
    im = Image.composite(Image.new('RGB', (S, S), '#FFF6C9'), im, glow.point(lambda v: int(v * 0.55)))
    # vignette
    vg = Image.new('L', (S, S), 0)
    ImageDraw.Draw(vg).ellipse([-S * 0.15, -S * 0.15, S * 1.15, S * 1.15], fill=255)
    vg = vg.filter(ImageFilter.GaussianBlur(S * 0.1))
    im = Image.composite(im, Image.new('RGB', (S, S), '#0B5F66'), vg)
    return im

def cat(scale):
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    ink = '#3A2118'; fur = '#FF9A3C'; furL = '#FFB55E'; cream = '#FFF1DC'; pink = '#FF8FA3'
    cx, cy = S / 2, S * 0.54
    u = S * 0.5 * scale          # half-size unit
    def P(x, y): return (cx + x * u, cy + y * u)
    ow = u * 0.06
    def poly(pts, fill, grow=0):
        pts = [P(*p) for p in pts]
        if grow:
            d.line(pts + [pts[0]], fill=fill, width=int(grow * 2), joint='curve')
            for p in pts: d.ellipse([p[0] - grow, p[1] - grow, p[0] + grow, p[1] + grow], fill=fill)
        d.polygon(pts, fill=fill)
    earL = [(-0.86, -0.38), (-0.74, -1.0), (-0.22, -0.66)]
    earR = [(0.86, -0.38), (0.74, -1.0), (0.22, -0.66)]
    # shadow under head
    sh = Image.new('L', (S, S), 0)
    ImageDraw.Draw(sh).rounded_rectangle([P(-0.9, -0.55)[0], P(0, -0.5)[1], P(0.9, 0)[0], P(0, 0.9)[1]], radius=u * 0.5, fill=120)
    sh = sh.filter(ImageFilter.GaussianBlur(u * 0.07))
    im.paste((10, 60, 66, 255), (0, int(u * 0.07)), sh)
    d = ImageDraw.Draw(im)
    # outlines
    for e in (earL, earR): poly(e, ink, ow * 1.6)
    d.rounded_rectangle([P(-0.9, 0)[0] - ow, P(0, -0.72)[1] - ow, P(0.9, 0)[0] + ow, P(0, 0.8)[1] + ow], radius=u * 0.5 + ow, fill=ink)
    # fills
    for e in (earL, earR): poly(e, fur, ow * 0.5)
    for s in (-1, 1): poly([(s * 0.72, -0.5), (s * 0.68, -0.82), (s * 0.42, -0.64)], pink, ow * 0.3)
    d.rounded_rectangle([P(-0.9, 0)[0], P(0, -0.72)[1], P(0.9, 0)[0], P(0, 0.8)[1]], radius=u * 0.5, fill=fur)
    # lighter top sheen + cream muzzle/cheeks
    mask = Image.new('L', (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([P(-0.9, 0)[0], P(0, -0.72)[1], P(0.9, 0)[0], P(0, 0.8)[1]], radius=u * 0.5, fill=255)
    lay = Image.new('RGBA', (S, S), (0, 0, 0, 0)); ld = ImageDraw.Draw(lay)
    ld.ellipse([P(-0.78, 0)[0], P(0, 0.12)[1], P(0.78, 0)[0], P(0, 1.25)[1]], fill=cream)
    ld.ellipse([P(-0.6, 0)[0], P(0, -0.69)[1], P(0.6, 0)[0], P(0, -0.5)[1]], fill=furL)
    # tabby stripes on the forehead
    for x, h in ((-0.22, 0.26), (0, 0.34), (0.22, 0.26)):
        ld.rounded_rectangle([P(x - 0.055, 0)[0], P(0, -0.74)[1], P(x + 0.055, 0)[0], P(0, -0.74 + h)[1]], radius=u * 0.055, fill='#E2701F')
    for s in (-1, 1):
        for y in (0.1, 0.27):
            ld.rounded_rectangle(sorted([P(s * 0.92, 0)[0], P(s * 0.66, 0)[0]])[:1] + [P(0, y - 0.045)[1]] + sorted([P(s * 0.92, 0)[0], P(s * 0.66, 0)[0]])[1:] + [P(0, y + 0.045)[1]], radius=u * 0.045, fill='#E2701F')
    im.paste(lay, (0, 0), Image.composite(lay.split()[3], Image.new('L', (S, S), 0), mask))
    d = ImageDraw.Draw(im)
    # eyes: big, glossy
    for s in (-1, 1):
        ex, ey, r = s * 0.42, 0.0, 0.25
        d.ellipse([P(ex - r, 0)[0], P(0, ey - r * 1.08)[1], P(ex + r, 0)[0], P(0, ey + r * 1.08)[1]], fill=ink)
        d.ellipse([P(ex - r * 0.8, 0)[0], P(0, ey - r * 0.75)[1], P(ex + r * 0.8, 0)[0], P(0, ey + r * 0.98)[1]], fill='#5B3A8C')
        d.ellipse([P(ex - r * 0.62, 0)[0], P(0, ey - r * 0.3)[1], P(ex + r * 0.62, 0)[0], P(0, ey + r * 0.95)[1]], fill='#7FD6C2')
        d.ellipse([P(ex - r * 0.5, 0)[0], P(0, ey - r * 0.6)[1], P(ex + r * 0.5, 0)[0], P(0, ey + r * 0.55)[1]], fill=ink)
        d.ellipse([P(ex - r * 0.62, 0)[0], P(0, ey - r * 0.8)[1], P(ex - r * 0.02, 0)[0], P(0, ey - r * 0.2)[1]], fill='white')
        d.ellipse([P(ex + r * 0.18, 0)[0], P(0, ey + r * 0.3)[1], P(ex + r * 0.48, 0)[0], P(0, ey + r * 0.6)[1]], fill='white')
        # blush
        d.ellipse([P(s * 0.66 - 0.13, 0)[0], P(0, 0.32)[1], P(s * 0.66 + 0.13, 0)[0], P(0, 0.48)[1]], fill='#FFB3BF')
    # nose + mouth
    poly([(-0.075, 0.3), (0.075, 0.3), (0, 0.39)], pink, u * 0.025)
    w = int(u * 0.045)
    for s in (-1, 1):
        box = sorted([P(0, 0)[0], P(s * 0.2, 0)[0]])
        d.arc([box[0], P(0, 0.3)[1], box[1], P(0, 0.54)[1]], 0, 180, fill=ink, width=w)
    d.line([P(0, 0.39), P(0, 0.43)], fill=ink, width=w)
    return im

def spark(d, x, y, r, c='white'):
    d.polygon([(x, y - r), (x + r * 0.25, y - r * 0.25), (x + r, y), (x + r * 0.25, y + r * 0.25), (x, y + r), (x - r * 0.25, y + r * 0.25), (x - r, y), (x - r * 0.25, y - r * 0.25)], fill=c)

bg = tiles()
full = bg.convert('RGBA'); full.alpha_composite(cat(0.80))
d = ImageDraw.Draw(full); spark(d, S * 0.86, S * 0.2, S * 0.07); spark(d, S * 0.13, S * 0.3, S * 0.04, '#FFF3B0')
full.convert('RGB').resize((1024, 1024), Image.LANCZOS).save('AppIcon.png')
bg.resize((1024, 1024), Image.LANCZOS).save('AppIconBackground.png')
cat(0.50).resize((1024, 1024), Image.LANCZOS).save('AppIconForeground.png')
# preview: rounded masks at sizes
pv = Image.new('RGB', (1500, 560), '#222')
ic = Image.open('AppIcon.png')
for i, sz in enumerate((512, 256, 128, 64)):
    m = Image.new('L', (sz, sz), 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, sz, sz], radius=sz * 0.22, fill=255)
    pv.paste(ic.resize((sz, sz), Image.LANCZOS), (20 + [0, 540, 820, 970][i], 20), m)
ad = Image.open('AppIconBackground.png').convert('RGBA'); ad.alpha_composite(Image.open('AppIconForeground.png'))
ad = ad.crop((170, 170, 854, 854)).resize((256, 256), Image.LANCZOS)
m = Image.new('L', (256, 256), 0); ImageDraw.Draw(m).ellipse([0, 0, 256, 256], fill=255)
pv.paste(ad, (1150, 20), m)
pv.save('preview.jpg', quality=90)
