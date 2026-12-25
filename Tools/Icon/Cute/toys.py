"""Plush toys and quilt backgrounds for the icon set."""
import math
from svgkit import smooth, xf, f, OUT, vol_filter, cutout

FISH_BODY = [(-0.5, 0.0), (-0.452, -0.13), (-0.32, -0.205), (-0.1, -0.225), (0.12, -0.19), (0.3, -0.11),
             (0.40, -0.045), (0.425, 0.0), (0.40, 0.045), (0.3, 0.11), (0.12, 0.18), (-0.1, 0.212),
             (-0.32, 0.19), (-0.452, 0.122)]
FISH_TAIL = [(0.33, -0.03), (0.43, -0.15), (0.525, -0.255), (0.565, -0.14), (0.51, 0.0), (0.565, 0.14),
             (0.525, 0.255), (0.43, 0.15), (0.33, 0.03)]
FISH_DORSAL = [(-0.14, -0.19), (-0.05, -0.30), (0.08, -0.325), (0.19, -0.27), (0.24, -0.15)]
FISH_BELLYFIN = [(-0.02, 0.17), (0.04, 0.27), (0.14, 0.275), (0.16, 0.16)]


def fish(uid, cx, cy, L, rot=0.0, body="#4fb2f5", light="#d4f1ff", shade="#123c8a", fin="#ffc83d",
         finshade="#a0520a", ow=None):
    ow = ow or L * 0.018
    P = lambda pts: xf(pts, cx, cy, L, rot)
    bd = smooth(P(FISH_BODY))
    td = smooth(P(FISH_TAIL))
    dd = smooth(P(FISH_DORSAL))
    fd = smooth(P(FISH_BELLYFIN))
    defs = (vol_filter(f"fvol{uid}", L * 0.03, L * 0.028, shade, 0.5, light, 0.6) +
            vol_filter(f"ffvol{uid}", L * 0.015, L * 0.014, finshade, 0.45, "#fff6d0", 0.6) +
            f'<clipPath id="fclip{uid}"><path d="{bd}"/></clipPath>'
            f'<linearGradient id="fbel{uid}" gradientUnits="userSpaceOnUse" x1="{f(P([(0,-0.2)])[0][0])}" y1="{f(P([(0,-0.2)])[0][1])}" '
            f'x2="{f(P([(0,0.21)])[0][0])}" y2="{f(P([(0,0.21)])[0][1])}">'
            f'<stop offset="0" stop-color="{body}"/><stop offset="0.55" stop-color="{body}"/>'
            f'<stop offset="1" stop-color="{light}"/></linearGradient>')
    fins = ""
    for d in (td, dd, fd):
        fins += f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(ow*2)}" stroke-linejoin="round"/>'
    finfill = "".join(f'<path d="{d}" fill="{fin}"/>' for d in (td, dd, fd))
    # fin ribs
    ribs = ""
    for (a, b) in [((0.36, -0.01), (0.50, -0.20)), ((0.37, 0.0), (0.52, -0.06)), ((0.37, 0.0), (0.52, 0.06)),
                   ((0.36, 0.01), (0.50, 0.20)), ((-0.04, -0.2), (0.02, -0.28)), ((0.06, -0.19), (0.12, -0.29))]:
        p = P([a, b])
        ribs += (f'<path d="M{f(p[0][0])},{f(p[0][1])} L{f(p[1][0])},{f(p[1][1])}" stroke="{finshade}" '
                 f'stroke-width="{f(L*0.008)}" stroke-linecap="round" opacity="0.35"/>')
    body_out = f'<path d="{bd}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(ow*2)}" stroke-linejoin="round"/>'
    body_fill = f'<path d="{bd}" fill="url(#fbel{uid})"/>'
    # details clipped to the body
    det = ""
    g = P([(-0.25, -0.15), (-0.205, 0.0), (-0.25, 0.15)])
    det += (f'<path d="M{f(g[0][0])},{f(g[0][1])} Q{f(g[1][0])},{f(g[1][1])} {f(g[2][0])},{f(g[2][1])}" '
            f'stroke="{shade}" stroke-width="{f(L*0.011)}" fill="none" stroke-linecap="round" opacity="0.45"/>')
    for (x, y) in [(-0.06, -0.07), (0.06, -0.07), (0.0, 0.02), (0.12, 0.02), (0.18, -0.06), (0.24, 0.02)]:
        p = P([(x - 0.035, y - 0.03), (x + 0.0, y + 0.02), (x - 0.035, y + 0.06)])
        det += (f'<path d="M{f(p[0][0])},{f(p[0][1])} Q{f(p[1][0])},{f(p[1][1])} {f(p[2][0])},{f(p[2][1])}" '
                f'stroke="#ffffff" stroke-width="{f(L*0.009)}" fill="none" stroke-linecap="round" opacity="0.45"/>')
    s = P([(-0.40, 0.11), (-0.1, 0.165), (0.2, 0.12), (0.36, 0.05)])
    det += (f'<path d="{smooth(s, closed=False)}" stroke="{shade}" stroke-width="{f(L*0.008)}" fill="none" '
            f'stroke-dasharray="{f(L*0.02)} {f(L*0.017)}" stroke-linecap="round" opacity="0.5"/>')
    pecd = smooth(P([(-0.19, 0.005), (-0.11, -0.012), (-0.02, 0.05), (0.0, 0.105), (-0.07, 0.11), (-0.15, 0.07)]))
    det_top = f'<path d="{pecd}" fill="{fin}" stroke="{OUT}" stroke-width="{f(ow*1.1)}" stroke-linejoin="round"/>'
    for (a, b) in [((-0.15, 0.03), (-0.04, 0.085)), ((-0.15, 0.05), (-0.07, 0.1))]:
        p = P([a, b])
        det_top += (f'<path d="M{f(p[0][0])},{f(p[0][1])} L{f(p[1][0])},{f(p[1][1])}" stroke="{finshade}" '
                    f'stroke-width="{f(L*0.007)}" stroke-linecap="round" opacity="0.45"/>')
    e = P([(-0.335, -0.045)])[0]
    det_top += (f'<circle cx="{f(e[0])}" cy="{f(e[1])}" r="{f(L*0.06)}" fill="{OUT}"/>'
                f'<circle cx="{f(e[0])}" cy="{f(e[1])}" r="{f(L*0.047)}" fill="#ffffff"/>'
                f'<circle cx="{f(e[0]-L*0.012)}" cy="{f(e[1]+L*0.004)}" r="{f(L*0.027)}" fill="#1c1218"/>'
                f'<circle cx="{f(e[0]-L*0.02)}" cy="{f(e[1]-L*0.006)}" r="{f(L*0.009)}" fill="#fff"/>')
    b = P([(-0.365, 0.075)])[0]
    det_top += f'<ellipse cx="{f(b[0])}" cy="{f(b[1])}" rx="{f(L*0.04)}" ry="{f(L*0.022)}" fill="#ff5f8a" opacity="0.6" filter="url(#b4)"/>'
    m = P([(-0.47, 0.035), (-0.445, 0.06), (-0.42, 0.04)])
    det_top += (f'<path d="M{f(m[0][0])},{f(m[0][1])} Q{f(m[1][0])},{f(m[1][1])} {f(m[2][0])},{f(m[2][1])}" '
                f'stroke="{OUT}" stroke-width="{f(L*0.01)}" fill="none" stroke-linecap="round"/>')
    svg = (f'<g filter="url(#dropS)">' + cutout(f"ffvol{uid}", fins, finfill, drop=None, fuzz="fuzzS") + ribs +
           cutout(f"fvol{uid}", body_out, body_fill, drop=None, fuzz="fuzzS") +
           f'<g clip-path="url(#fclip{uid})">{det}</g>{det_top}</g>')
    return defs, svg


def heart_path(cx, cy, s, rot=0.0):
    pts = [(0, 0.42), (-0.28, 0.2), (-0.5, -0.05), (-0.48, -0.32), (-0.27, -0.46), (0, -0.3),
           (0.27, -0.46), (0.48, -0.32), (0.5, -0.05), (0.28, 0.2)]
    return smooth(xf(pts, cx, cy, s, rot), k=1.0)


def heart_plush(uid, cx, cy, s, rot=0.0, body="#ff6f9f", light="#ffd0e0", shade="#9b1747", ow=None):
    ow = ow or s * 0.022
    d = heart_path(cx, cy, s, rot)
    defs = vol_filter(f"hvol{uid}", s * 0.05, s * 0.045, shade, 0.5, light, 0.65) + f'<clipPath id="hclip{uid}"><path d="{d}"/></clipPath>'
    stitch = heart_path(cx, cy, s * 0.84, rot)
    P = lambda pts: xf(pts, cx, cy, s, rot)
    e1, e2 = P([(-0.17, -0.06), (0.17, -0.06)])
    mth = P([(-0.07, 0.06), (0, 0.11), (0.07, 0.06)])
    bl1, bl2 = P([(-0.28, 0.05), (0.28, 0.05)])
    face = ""
    for (ex, ey) in (e1, e2):
        face += (f'<circle cx="{f(ex)}" cy="{f(ey)}" r="{f(s*0.05)}" fill="{OUT}"/>'
                 f'<circle cx="{f(ex-s*0.015)}" cy="{f(ey-s*0.017)}" r="{f(s*0.016)}" fill="#fff"/>')
    for (bx, by) in (bl1, bl2):
        face += f'<ellipse cx="{f(bx)}" cy="{f(by)}" rx="{f(s*0.075)}" ry="{f(s*0.045)}" fill="#ff2f6d" opacity="0.45" filter="url(#b4)"/>'
    face += (f'<path d="M{f(mth[0][0])},{f(mth[0][1])} Q{f(mth[1][0])},{f(mth[1][1])} {f(mth[2][0])},{f(mth[2][1])}" '
             f'stroke="{OUT}" stroke-width="{f(s*0.022)}" fill="none" stroke-linecap="round"/>')
    svg = (f'<g filter="url(#dropS)">' + cutout(f"hvol{uid}", f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(ow*2)}" stroke-linejoin="round"/>',
           f'<path d="{d}" fill="{body}"/>', drop=None, fuzz="fuzzS") +
           f'<path d="{stitch}" fill="none" stroke="#ffffff" stroke-width="{f(s*0.016)}" stroke-dasharray="{f(s*0.04)} {f(s*0.035)}" '
           f'stroke-linecap="round" opacity="0.7"/>{face}</g>')
    return defs, svg


# ------------------------------------------------------------------ backgrounds

PATTERNS = '''
<pattern id="dots" width="34" height="34" patternUnits="userSpaceOnUse"><circle cx="8.5" cy="8.5" r="4.2" fill="#fff" opacity="0.32"/><circle cx="25.5" cy="25.5" r="4.2" fill="#fff" opacity="0.32"/></pattern>
<pattern id="ging" width="44" height="44" patternUnits="userSpaceOnUse"><rect width="22" height="44" fill="#fff" opacity="0.14"/><rect width="44" height="22" fill="#fff" opacity="0.14"/></pattern>
<pattern id="stripe" width="30" height="30" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="13" height="30" fill="#fff" opacity="0.18"/></pattern>
<pattern id="cross" width="40" height="40" patternUnits="userSpaceOnUse"><path d="M20 12v16M12 20h16" stroke="#fff" stroke-width="4" stroke-linecap="round" opacity="0.28"/></pattern>
<pattern id="paws" width="70" height="70" patternUnits="userSpaceOnUse"><g fill="#fff" opacity="0.22"><ellipse cx="35" cy="40" rx="9" ry="8"/><circle cx="25" cy="29" r="4"/><circle cx="32" cy="24" r="4"/><circle cx="39" cy="24" r="4"/><circle cx="46" cy="29" r="4"/></g></pattern>
'''


def quilt(uid, cells, P, ox, oy, seam="#1b6f78", rot=0.0, gap=10, rad=26, stitch="#fff7e6", blur=0, area=None):
    """cells: dict (col,row) -> (color, pattern or None, sun bool). area = (x,y,w,h) of the seam backing."""
    out = f'<g transform="rotate({f(rot)} 512 512)">'
    ax, ay, aw, ah = area or (-60, -60, 1144, 1144)
    out += f'<rect x="{ax}" y="{ay}" width="{aw}" height="{ah}" fill="{seam}"/>'
    for (cx, cy), (col, pat, sun) in cells.items():
        x = ox + cx * P + gap / 2; y = oy + cy * P + gap / 2; w = P - gap
        out += f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(w)}" rx="{rad}" fill="{col}"/>'
        if pat:
            out += f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(w)}" rx="{rad}" fill="url(#{pat})"/>'
        if sun:
            out += (f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(w)}" rx="{rad}" fill="#fff6c8" opacity="0.55"/>'
                    f'<rect x="{f(x+10)}" y="{f(y+10)}" width="{f(w-20)}" height="{f(w-20)}" rx="{rad-6}" fill="none" '
                    f'stroke="#ffd34d" stroke-width="7" opacity="0.9"/>')
        # soft bevel per patch
        out += (f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(w)}" rx="{rad}" fill="none" stroke="#000" '
                f'stroke-width="10" opacity="0.10" filter="url(#b4)"/>')
        out += (f'<rect x="{f(x+16)}" y="{f(y+16)}" width="{f(w-32)}" height="{f(w-32)}" rx="{max(4,rad-12)}" fill="none" '
                f'stroke="{stitch}" stroke-width="5" stroke-dasharray="16 12" stroke-linecap="round" opacity="0.75"/>')
    out += '</g>'
    if blur:
        out = f'<g filter="url(#b{blur})">{out}</g>'
    return out


def light_overlay(warm="#fff1c4", strength=0.45, vign="#200a2a", vstrength=0.45):
    return (f'<radialGradient id="lg" cx="18%" cy="10%" r="85%"><stop offset="0" stop-color="{warm}" stop-opacity="{strength}"/>'
            f'<stop offset="0.6" stop-color="{warm}" stop-opacity="0"/></radialGradient>'
            f'<radialGradient id="vg" cx="50%" cy="46%" r="75%"><stop offset="0.55" stop-color="{vign}" stop-opacity="0"/>'
            f'<stop offset="1" stop-color="{vign}" stop-opacity="{vstrength}"/></radialGradient>',
            '<rect width="1024" height="1024" fill="url(#lg)"/><rect width="1024" height="1024" fill="url(#vg)"/>')
