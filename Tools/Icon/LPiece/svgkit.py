"""Small SVG toolkit for the Meowsaic icon set: smooth paths, shading filters, cat parts, plush toys."""
import math

def f(v):
    return f"{v:.1f}"

def smooth(pts, closed=True, k=1.0):
    """Catmull-Rom spline through points -> cubic Bezier path."""
    n = len(pts)
    d = f"M{f(pts[0][0])},{f(pts[0][1])}"
    rng = range(n) if closed else range(n - 1)
    for i in rng:
        p0 = pts[(i - 1) % n] if (closed or i > 0) else pts[i]
        p1 = pts[i]
        p2 = pts[(i + 1) % n]
        p3 = pts[(i + 2) % n] if (closed or i + 2 < n) else p2
        c1 = (p1[0] + (p2[0] - p0[0]) * k / 6, p1[1] + (p2[1] - p0[1]) * k / 6)
        c2 = (p2[0] - (p3[0] - p1[0]) * k / 6, p2[1] - (p3[1] - p1[1]) * k / 6)
        d += f" C{f(c1[0])},{f(c1[1])} {f(c2[0])},{f(c2[1])} {f(p2[0])},{f(p2[1])}"
    return d + ("Z" if closed else "")

def xf(pts, cx, cy, s, rot=0.0, sx=1.0):
    c, sn = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    out = []
    for x, y in pts:
        x *= s * sx; y *= s
        out.append((cx + x * c - y * sn, cy + x * sn + y * c))
    return out

def mirror(pts):
    """Given right-half points from top centre to bottom centre, return the full closed outline."""
    left = [(-x, y) for x, y in reversed(pts[1:-1])]
    return pts + left

# ---------------------------------------------------------------- filters

def vol_filter(fid, blur, off, shade, sa, hi="#fffaf0", ha=0.4, ang=(-1.0, -1.15), rim=None):
    """Pillow shading inside the shape: light from the top left, core shadow bottom right."""
    dx, dy = ang
    return f'''<filter id="{fid}" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424" color-interpolation-filters="sRGB">
 <feGaussianBlur in="SourceAlpha" stdDeviation="{blur}" result="b"/>
 <feOffset in="b" dx="{f(dx*off)}" dy="{f(dy*off)}" result="o1"/>
 <feComposite in="SourceAlpha" in2="o1" operator="out" result="r1"/>
 <feFlood flood-color="{shade}" flood-opacity="{sa}"/>
 <feComposite in2="r1" operator="in" result="sh"/>
 <feOffset in="b" dx="{f(-dx*off*0.8)}" dy="{f(-dy*off*0.8)}" result="o2"/>
 <feComposite in="SourceAlpha" in2="o2" operator="out" result="r2"/>
 <feFlood flood-color="{hi}" flood-opacity="{ha}"/>
 <feComposite in2="r2" operator="in" result="hl"/>
 {rim_part(off, rim)}
 <feMerge><feMergeNode in="SourceGraphic"/><feMergeNode in="sh"/><feMergeNode in="hl"/>{'<feMergeNode in="rim"/>' if rim else ''}</feMerge>
</filter>'''


def rim_part(off, rim):
    if not rim:
        return ""
    col, op = rim
    return (f'<feGaussianBlur in="SourceAlpha" stdDeviation="{f(off*0.35)}" result="rb"/>'
            f'<feOffset in="rb" dx="{f(-off*0.55)}" dy="{f(-off*0.2)}" result="ro"/>'
            f'<feComposite in="SourceAlpha" in2="ro" operator="out" result="rr"/>'
            f'<feFlood flood-color="{col}" flood-opacity="{op}"/>'
            f'<feComposite in2="rr" operator="in" result="rim"/>')


COMMON_DEFS = '''
<filter id="fuzz" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424">
 <feTurbulence type="fractalNoise" baseFrequency="0.16" numOctaves="2" seed="11" result="t"/>
 <feDisplacementMap in="SourceGraphic" in2="t" scale="6" xChannelSelector="R" yChannelSelector="G"/>
</filter>
<filter id="fuzzS" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424">
 <feTurbulence type="fractalNoise" baseFrequency="0.18" numOctaves="2" seed="5" result="t"/>
 <feDisplacementMap in="SourceGraphic" in2="t" scale="4" xChannelSelector="R" yChannelSelector="G"/>
</filter>
<filter id="drop" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424" color-interpolation-filters="sRGB">
 <feGaussianBlur in="SourceAlpha" stdDeviation="16"/>
 <feOffset dx="10" dy="22" result="b"/>
 <feFlood flood-color="#2b1238" flood-opacity="0.38"/>
 <feComposite in2="b" operator="in"/>
 <feMerge><feMergeNode/><feMergeNode in="SourceGraphic"/></feMerge>
</filter>
<filter id="dropS" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424" color-interpolation-filters="sRGB">
 <feGaussianBlur in="SourceAlpha" stdDeviation="7"/>
 <feOffset dx="4" dy="10" result="b"/>
 <feFlood flood-color="#2b1238" flood-opacity="0.35"/>
 <feComposite in2="b" operator="in"/>
 <feMerge><feMergeNode/><feMergeNode in="SourceGraphic"/></feMerge>
</filter>
<filter id="b2" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424"><feGaussianBlur stdDeviation="2"/></filter>
<filter id="b4" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424"><feGaussianBlur stdDeviation="4"/></filter>
<filter id="b8" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424"><feGaussianBlur stdDeviation="8"/></filter>
<filter id="b14" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424"><feGaussianBlur stdDeviation="14"/></filter>
<filter id="b24" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424"><feGaussianBlur stdDeviation="24"/></filter>
<filter id="b40" filterUnits="userSpaceOnUse" x="-200" y="-200" width="1424" height="1424"><feGaussianBlur stdDeviation="40"/></filter>
<filter id="grain" x="0" y="0" width="100%" height="100%">
 <feTurbulence type="fractalNoise" baseFrequency="0.9" numOctaves="2" seed="3"/>
 <feColorMatrix type="saturate" values="0"/>
</filter>
<filter id="furgrain" x="0" y="0" width="100%" height="100%">
 <feTurbulence type="fractalNoise" baseFrequency="0.035 0.42" numOctaves="3" seed="8"/>
 <feColorMatrix type="saturate" values="0"/>
</filter>
'''

def cutout(volid, outline, fills, drop="drop", fuzz="fuzz"):
    """Cut-out look: fuzzy dark edge (unshaded) + pillow-shaded fill on top."""
    dg = f' filter="url(#{drop})"' if drop else ""
    return (f'<g{dg}><g filter="url(#{fuzz})">{outline}</g>'
            f'<g filter="url(#{volid})"><g filter="url(#{fuzz})">{fills}</g></g></g>')



OUT = "#3a2016"   # outline brown, like the in-game cut-out edge
