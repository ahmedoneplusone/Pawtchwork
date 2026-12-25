"""Hats, extra plush toys and small decorations for the icon set."""
import math
from svgkit import smooth, xf, f, OUT, vol_filter, cutout


def _o(d, ow):
    return f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(ow*2)}" stroke-linejoin="round"/>'


def straw_hat(uid, cx, cy, s, rot=-8):
    """Straw boater sitting on the head. (cx,cy) = centre of the brim."""
    ow = s * 0.022
    P = lambda pts: xf(pts, cx, cy, s, rot)
    brim = smooth(P([(-0.52, 0.0), (-0.42, -0.1), (-0.2, -0.15), (0.0, -0.155), (0.2, -0.15), (0.42, -0.1),
                     (0.52, 0.0), (0.42, 0.1), (0.2, 0.145), (0.0, 0.15), (-0.2, 0.145), (-0.42, 0.1)]))
    crown = smooth(P([(-0.28, 0.02), (-0.295, -0.12), (-0.27, -0.25), (-0.15, -0.315), (0.0, -0.33),
                      (0.15, -0.315), (0.27, -0.25), (0.295, -0.12), (0.28, 0.02), (0.15, 0.06), (0.0, 0.07),
                      (-0.15, 0.06)]))
    band = smooth(P([(-0.285, -0.035), (-0.29, -0.11), (-0.15, -0.075), (0.0, -0.068), (0.15, -0.075),
                     (0.29, -0.11), (0.285, -0.035), (0.15, 0.03), (0.0, 0.04), (-0.15, 0.03)]))
    defs = (vol_filter(f"shv{uid}", s * 0.03, s * 0.03, "#8a4a0e", 0.5, "#fff6c8", 0.7) +
            f'<pattern id="weave{uid}" width="{f(s*0.05)}" height="{f(s*0.05)}" patternUnits="userSpaceOnUse" patternTransform="rotate({f(rot+30)})">'
            f'<rect width="{f(s*0.05)}" height="{f(s*0.025)}" fill="#c98a2a" opacity="0.28"/>'
            f'<rect width="{f(s*0.025)}" height="{f(s*0.05)}" fill="#fff4c4" opacity="0.18"/></pattern>'
            f'<clipPath id="brc{uid}"><path d="{brim}"/></clipPath><clipPath id="crc{uid}"><path d="{crown}"/></clipPath>')
    svg = cutout(f"shv{uid}", _o(brim, ow), f'<path d="{brim}" fill="#f2c45e"/><path d="{brim}" fill="url(#weave{uid})"/>',
                 drop="dropS", fuzz="fuzzS")
    svg += cutout(f"shv{uid}", _o(crown, ow), f'<path d="{crown}" fill="#f7d071"/><path d="{crown}" fill="url(#weave{uid})"/>',
                  drop="dropS", fuzz="fuzzS")
    svg += f'<g clip-path="url(#crc{uid})"><path d="{band}" fill="#e8434f"/><path d="{band}" fill="none" stroke="#9c1b2a" stroke-width="{f(s*0.012)}" opacity="0.5"/></g>'
    # little flower on the band
    fx, fy = P([(0.17, -0.02)])[0]
    pet = ""
    for i in range(5):
        a = math.radians(i * 72 + rot)
        pet += f'<circle cx="{f(fx+math.cos(a)*s*0.045)}" cy="{f(fy+math.sin(a)*s*0.045)}" r="{f(s*0.04)}" fill="#ffffff" stroke="{OUT}" stroke-width="{f(ow*0.7)}"/>'
    pet += f'<circle cx="{f(fx)}" cy="{f(fy)}" r="{f(s*0.033)}" fill="#ffd23f" stroke="{OUT}" stroke-width="{f(ow*0.7)}"/>'
    svg += pet
    return defs, svg


def party_hat(uid, cx, cy, s, rot=12, col="#ff6fae", dots="#fff2a8", pom="#ffd23f"):
    """Cone party hat, (cx,cy) = centre of its base."""
    ow = s * 0.03
    P = lambda pts: xf(pts, cx, cy, s, rot)
    cone = smooth(P([(-0.36, 0.0), (-0.3, -0.22), (-0.16, -0.55), (-0.02, -0.86), (0.04, -0.9), (0.08, -0.84),
                     (0.18, -0.55), (0.3, -0.22), (0.36, 0.0), (0.18, 0.07), (0.0, 0.085), (-0.18, 0.07)]), k=0.6)
    defs = (vol_filter(f"phv{uid}", s * 0.05, s * 0.05, "#8c1450", 0.45, "#ffe1ef", 0.6) +
            f'<clipPath id="phc{uid}"><path d="{cone}"/></clipPath>')
    dd = ""
    for (x, y, r) in [(-0.17, -0.12, 0.06), (0.12, -0.2, 0.055), (-0.04, -0.42, 0.05), (0.14, -0.55, 0.04),
                      (-0.12, -0.62, 0.035), (0.22, -0.05, 0.05), (0.02, -0.7, 0.03)]:
        px, py = P([(x, y)])[0]
        dd += f'<circle cx="{f(px)}" cy="{f(py)}" r="{f(r*s)}" fill="{dots}"/>'
    trim = smooth(P([(-0.38, 0.0), (-0.2, 0.08), (0.0, 0.1), (0.2, 0.08), (0.38, 0.0)]), closed=False)
    svg = cutout(f"phv{uid}", _o(cone, ow), f'<path d="{cone}" fill="{col}"/><g clip-path="url(#phc{uid})">{dd}</g>',
                 drop="dropS", fuzz="fuzzS")
    svg += (f'<path d="{trim}" fill="none" stroke="{OUT}" stroke-width="{f(s*0.14)}" stroke-linecap="round"/>'
            f'<path d="{trim}" fill="none" stroke="#ffffff" stroke-width="{f(s*0.1)}" stroke-linecap="round" stroke-dasharray="{f(s*0.001)} {f(s*0.075)}"/>')
    tx, ty = P([(0.04, -0.9)])[0]
    svg += (f'<g filter="url(#dropS)"><circle cx="{f(tx)}" cy="{f(ty)}" r="{f(s*0.13)}" fill="{OUT}" filter="url(#fuzz)"/>'
            f'<circle cx="{f(tx)}" cy="{f(ty)}" r="{f(s*0.11)}" fill="{pom}" filter="url(#fuzz)"/>'
            f'<circle cx="{f(tx-s*0.035)}" cy="{f(ty-s*0.04)}" r="{f(s*0.035)}" fill="#fff" opacity="0.8"/></g>')
    return defs, svg


def night_cap(uid, cx, cy, s, rot=-6, col="#5f7cff", band="#ffffff", pom="#ffffff"):
    """Floppy night cap; (cx,cy) = centre of the band."""
    ow = s * 0.026
    P = lambda pts: xf(pts, cx, cy, s, rot)
    cap = smooth(P([(-0.5, -0.02), (-0.44, -0.3), (-0.2, -0.5), (0.12, -0.56), (0.42, -0.52), (0.66, -0.4),
                    (0.84, -0.18), (0.92, 0.05), (0.86, 0.12), (0.74, -0.08), (0.52, -0.24), (0.4, -0.12),
                    (0.5, -0.02), (0.0, 0.04)]), k=0.9)
    bnd = smooth(P([(-0.56, -0.02), (-0.5, -0.14), (-0.2, -0.17), (0.2, -0.17), (0.52, -0.13), (0.58, -0.02),
                    (0.5, 0.1), (0.2, 0.13), (-0.2, 0.13), (-0.5, 0.1)]))
    defs = (vol_filter(f"ncv{uid}", s * 0.045, s * 0.04, "#1c1f70", 0.5, "#d9e1ff", 0.55) +
            vol_filter(f"nbv{uid}", s * 0.03, s * 0.03, "#5a5f8c", 0.4, "#ffffff", 0.7) +
            f'<clipPath id="ncc{uid}"><path d="{cap}"/></clipPath>')
    stars = ""
    for (x, y, r) in [(-0.2, -0.3, 0.06), (0.2, -0.38, 0.05), (0.52, -0.33, 0.045), (0.0, -0.18, 0.04), (0.72, -0.15, 0.035)]:
        px, py = P([(x, y)])[0]
        stars += star_path_svg(px, py, r * s, "#ffe066")
    svg = cutout(f"ncv{uid}", _o(cap, ow), f'<path d="{cap}" fill="{col}"/><g clip-path="url(#ncc{uid})">{stars}</g>',
                 drop="dropS", fuzz="fuzzS")
    svg += cutout(f"nbv{uid}", _o(bnd, ow), f'<path d="{bnd}" fill="{band}"/>', drop="dropS", fuzz="fuzz")
    tx, ty = P([(0.9, 0.1)])[0]
    svg += (f'<g filter="url(#dropS)"><circle cx="{f(tx)}" cy="{f(ty)}" r="{f(s*0.14)}" fill="{OUT}" filter="url(#fuzz)"/>'
            f'<circle cx="{f(tx)}" cy="{f(ty)}" r="{f(s*0.12)}" fill="{pom}" filter="url(#fuzz)"/></g>')
    return defs, svg


def star_pts(cx, cy, r, inner=0.5, rot=-90, n=5):
    pts = []
    for i in range(n * 2):
        a = math.radians(rot + i * 180 / n)
        rr = r if i % 2 == 0 else r * inner
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    return pts


def star_path_svg(cx, cy, r, col):
    pts = star_pts(cx, cy, r, 0.48)
    d = "M" + " L".join(f"{f(x)},{f(y)}" for x, y in pts) + "Z"
    return f'<path d="{d}" fill="{col}" stroke="{col}" stroke-width="{f(r*0.3)}" stroke-linejoin="round"/>'


def star_plush(uid, cx, cy, s, rot=-8, body="#ffd23f", light="#fff6c2", shade="#b0650a"):
    ow = s * 0.022
    pts = star_pts(0, 0, 0.5, 0.56, -90 + rot)
    # round the points: add a smooth spline over a denser polygon
    dense = []
    for i in range(len(pts)):
        a = pts[i]; b = pts[(i + 1) % len(pts)]
        dense.append(a)
        dense.append(((a[0] * 0.5 + b[0] * 0.5), (a[1] * 0.5 + b[1] * 0.5)))
    d = smooth([(cx + x * s, cy + y * s) for x, y in dense], k=0.75)
    inner = smooth([(cx + x * s * 0.8, cy + y * s * 0.8 + s * 0.02) for x, y in dense], k=0.75)
    defs = vol_filter(f"spv{uid}", s * 0.05, s * 0.045, shade, 0.5, light, 0.7)
    face = ""
    for sx in (-1, 1):
        ex, ey = cx + sx * s * 0.11, cy + s * 0.02
        face += (f'<path d="M{f(ex-s*0.045)},{f(ey)} Q{f(ex)},{f(ey+s*0.05)} {f(ex+s*0.045)},{f(ey)}" stroke="{OUT}" '
                 f'stroke-width="{f(s*0.026)}" fill="none" stroke-linecap="round"/>')
        face += f'<ellipse cx="{f(cx+sx*s*0.2)}" cy="{f(cy+s*0.09)}" rx="{f(s*0.06)}" ry="{f(s*0.035)}" fill="#ff6f8a" opacity="0.55" filter="url(#b4)"/>'
    face += (f'<path d="M{f(cx-s*0.04)},{f(cy+s*0.1)} Q{f(cx)},{f(cy+s*0.15)} {f(cx+s*0.04)},{f(cy+s*0.1)}" stroke="{OUT}" '
             f'stroke-width="{f(s*0.022)}" fill="none" stroke-linecap="round"/>')
    svg = (f'<g filter="url(#dropS)">' + cutout(f"spv{uid}", _o(d, ow), f'<path d="{d}" fill="{body}"/>', drop=None, fuzz="fuzzS") +
           f'<path d="{inner}" fill="none" stroke="#ffffff" stroke-width="{f(s*0.014)}" stroke-dasharray="{f(s*0.035)} {f(s*0.03)}" '
           f'stroke-linecap="round" opacity="0.75"/>{face}</g>')
    return defs, svg


def zz(x, y, s, col="#ffffff"):
    """Sleepy Z letter drawn with strokes, outlined."""
    d = f"M{f(x-s/2)},{f(y-s/2)} L{f(x+s/2)},{f(y-s/2)} L{f(x-s/2)},{f(y+s/2)} L{f(x+s/2)},{f(y+s/2)}"
    return (f'<path d="{d}" fill="none" stroke="{OUT}" stroke-width="{f(s*0.42)}" stroke-linecap="round" stroke-linejoin="round"/>'
            f'<path d="{d}" fill="none" stroke="{col}" stroke-width="{f(s*0.24)}" stroke-linecap="round" stroke-linejoin="round"/>')


def sparkle(x, y, r, col="#ffffff", op=0.95):
    d = (f"M{f(x)},{f(y-r)} Q{f(x+r*0.14)},{f(y-r*0.14)} {f(x+r)},{f(y)} Q{f(x+r*0.14)},{f(y+r*0.14)} {f(x)},{f(y+r)} "
         f"Q{f(x-r*0.14)},{f(y+r*0.14)} {f(x-r)},{f(y)} Q{f(x-r*0.14)},{f(y-r*0.14)} {f(x)},{f(y-r)}Z")
    return f'<path d="{d}" fill="{col}" opacity="{op}"/>'


def yarn(uid, cx, cy, r, col="#a98bf0", light="#efe6ff", shade="#3e2486"):
    ow = r * 0.06
    defs = vol_filter(f"yv{uid}", r * 0.18, r * 0.16, shade, 0.5, light, 0.6) + f'<clipPath id="yc{uid}"><circle cx="{f(cx)}" cy="{f(cy)}" r="{f(r)}"/></clipPath>'
    strands = ""
    for i, (rx, ry, a, dx, dy) in enumerate([(1.0, 0.35, -30, 0, 0), (1.0, 0.55, 40, 0.05, 0.05), (0.9, 0.28, 80, -0.1, 0.1),
                                              (1.1, 0.45, 10, 0.1, -0.15), (0.8, 0.3, -70, 0.2, 0.2)]):
        x, y = cx + dx * r, cy + dy * r
        strands += (f'<ellipse cx="{f(x)}" cy="{f(y)}" rx="{f(rx*r)}" ry="{f(ry*r)}" transform="rotate({a} {f(x)} {f(y)})" '
                    f'fill="none" stroke="{shade}" stroke-width="{f(r*0.05)}" opacity="0.35"/>'
                    f'<ellipse cx="{f(x)}" cy="{f(y-r*0.02)}" rx="{f(rx*r)}" ry="{f(ry*r)}" transform="rotate({a} {f(x)} {f(y)})" '
                    f'fill="none" stroke="{light}" stroke-width="{f(r*0.035)}" opacity="0.55"/>')
    tail = f"M{f(cx-r*0.7)},{f(cy+r*0.72)} C{f(cx-r*1.2)},{f(cy+r*1.2)} {f(cx-r*0.4)},{f(cy+r*1.5)} {f(cx-r*1.1)},{f(cy+r*1.75)}"
    svg = (f'<path d="{tail}" fill="none" stroke="{OUT}" stroke-width="{f(r*0.14)}" stroke-linecap="round"/>'
           f'<path d="{tail}" fill="none" stroke="{col}" stroke-width="{f(r*0.08)}" stroke-linecap="round"/>')
    svg += cutout(f"yv{uid}", f'<circle cx="{f(cx)}" cy="{f(cy)}" r="{f(r)}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(ow*2)}"/>',
                  f'<circle cx="{f(cx)}" cy="{f(cy)}" r="{f(r)}" fill="{col}"/>', drop="dropS", fuzz="fuzzS")
    svg += f'<g clip-path="url(#yc{uid})">{strands}</g>'
    return defs, svg
