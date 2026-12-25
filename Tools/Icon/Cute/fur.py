"""Fluffy fur for the icon cats: tufted outlines and painted fur strands."""
import math, random
from svgkit import f


def catmull_dense(pts, closed=True, n=10, k=1.0):
    """Sample a Catmull-Rom spline (same curve as svgkit.smooth) into dense points."""
    out = []
    m = len(pts)
    rng = range(m) if closed else range(m - 1)
    for i in rng:
        p0 = pts[(i - 1) % m] if (closed or i > 0) else pts[i]
        p1, p2 = pts[i], pts[(i + 1) % m]
        p3 = pts[(i + 2) % m] if (closed or i + 2 < m) else p2
        c1 = (p1[0] + (p2[0] - p0[0]) * k / 6, p1[1] + (p2[1] - p0[1]) * k / 6)
        c2 = (p2[0] - (p3[0] - p1[0]) * k / 6, p2[1] - (p3[1] - p1[1]) * k / 6)
        for j in range(n):
            t = j / n
            mt = 1 - t
            out.append((mt ** 3 * p1[0] + 3 * mt * mt * t * c1[0] + 3 * mt * t * t * c2[0] + t ** 3 * p2[0],
                        mt ** 3 * p1[1] + 3 * mt * mt * t * c1[1] + 3 * mt * t * t * c2[1] + t ** 3 * p2[1]))
    if not closed:
        out.append(pts[-1])
    return out


def resample(pts, step, closed=True):
    """Evenly spaced points along a polyline."""
    seg = list(zip(pts, pts[1:] + ([pts[0]] if closed else [])))
    lens = [math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in seg]
    total = sum(lens)
    n = max(8, int(total / step))
    out, acc, si = [], 0.0, 0
    for i in range(n):
        s = i * total / n
        while si < len(lens) - 1 and acc + lens[si] < s:
            acc += lens[si]; si += 1
        a, b = seg[si]
        t = (s - acc) / lens[si] if lens[si] else 0
        out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
    return out


def outward_sign(pts):
    """+1 if the (tx,ty)->(ty,-tx) normal points outward for this polygon's winding, else -1."""
    a = 0.0
    for i in range(len(pts)):
        x1, y1 = pts[i]; x2, y2 = pts[(i + 1) % len(pts)]
        a += x1 * y2 - x2 * y1
    return 1 if a < 0 else -1


def fluffy(pts, step=16, amp=10, seed=1, amp_fn=None, curl=0.35):
    """Tufted outline: alternate base points and tuft tips pushed outward, smoothed into a path."""
    r = random.Random(seed)
    P = resample(pts, step / 2)
    sg = outward_sign(P)
    out = []
    n = len(P)
    for i in range(n):
        x, y = P[i]
        px, py = P[(i - 1) % n]; nx_, ny_ = P[(i + 1) % n]
        tx, ty = nx_ - px, ny_ - py
        L = math.hypot(tx, ty) or 1
        tx, ty = tx / L, ty / L
        ox, oy = sg * ty, -sg * tx
        a = amp * (amp_fn(x, y) if amp_fn else 1.0)
        if i % 2 == 1:
            h = a * r.uniform(0.7, 1.25)
            sw = curl * h * r.uniform(-0.2, 1.0)
            out.append((x + ox * h + tx * sw, y + oy * h + ty * sw))
        else:
            h = -a * r.uniform(0.05, 0.25)
            out.append((x + ox * h, y + oy * h))
    from svgkit import smooth
    return smooth(out, k=0.55)


def strands(region_pts_fn, count, seed, dir_fn, length=(14, 26), width=2.6, col="#ffffff", op=0.28):
    """Short curved fur strokes. region_pts_fn(r) -> (x,y) random point; dir_fn(x,y) -> unit (dx,dy)."""
    r = random.Random(seed)
    s = ""
    for i in range(count):
        x, y = region_pts_fn(r)
        dx, dy = dir_fn(x, y)
        L = r.uniform(*length)
        bend = r.uniform(-0.35, 0.35)
        mx, my = x + dx * L * 0.5 - dy * L * bend, y + dy * L * 0.5 + dx * L * bend
        ex, ey = x + dx * L, y + dy * L
        s += f'<path d="M{f(x)},{f(y)} Q{f(mx)},{f(my)} {f(ex)},{f(ey)}"/>'
    return (f'<g fill="none" stroke="{col}" stroke-width="{width}" stroke-linecap="round" opacity="{op}">{s}</g>')


def offset_outline(at, width_fn, n=90, cap=14):
    """Closed outline around a centre line given by at(t)->(x,y,tx,ty), with width_fn(t) (full width)."""
    left, right = [], []
    for i in range(n + 1):
        t = i / n
        x, y, tx, ty = at(t)
        w = width_fn(t) / 2
        nx, ny = -ty, tx
        left.append((x + nx * w, y + ny * w))
        right.append((x - nx * w, y - ny * w))
    # round end cap at t=1
    x, y, tx, ty = at(1.0)
    w = width_fn(1.0) / 2
    endcap = []
    for j in range(1, cap):
        a = math.pi * j / cap
        # rotate from left normal to right normal through the tangent direction
        nx, ny = -ty, tx
        cx_ = math.cos(a) * nx * w + math.sin(a) * tx * w
        cy_ = math.cos(a) * ny * w + math.sin(a) * ty * w
        endcap.append((x + cx_, y + cy_))
    x, y, tx, ty = at(0.0)
    w = width_fn(0.0) / 2
    startcap = []
    for j in range(1, cap):
        a = math.pi * j / cap
        nx, ny = tx, ty
        cx_ = -math.cos(a) * (-ty) * w - math.sin(a) * tx * w
        cy_ = -math.cos(a) * (tx) * w - math.sin(a) * ty * w
        startcap.append((x + cx_, y + cy_))
    return left + endcap + list(reversed(right)) + startcap


def fringe(pts, step=5.0, length=(7, 15), width=3.4, col="#ffffff", seed=1, flow=(0.0, 0.35), amp_fn=None, inset=4.0):
    """Hair strokes crossing the outline: start just inside the edge, end outside, leaning with the flow."""
    r = random.Random(seed)
    P = resample(pts, step)
    sg = outward_sign(P)
    n = len(P)
    s = ""
    for i in range(n):
        x, y = P[i]
        px, py = P[(i - 1) % n]; qx, qy = P[(i + 1) % n]
        tx, ty = qx - px, qy - py
        L = math.hypot(tx, ty) or 1
        tx, ty = tx / L, ty / L
        ox, oy = sg * ty, -sg * tx
        k = amp_fn(x, y) if amp_fn else 1.0
        if k <= 0.02:
            continue
        ln = r.uniform(*length) * k
        dx, dy = ox + flow[0] + r.uniform(-0.25, 0.25), oy + flow[1] + r.uniform(-0.25, 0.25)
        dl = math.hypot(dx, dy) or 1
        dx, dy = dx / dl, dy / dl
        sx_, sy_ = x - ox * inset, y - oy * inset
        ex, ey = x + dx * ln, y + dy * ln
        mx, my = (sx_ + ex) / 2 + tx * ln * r.uniform(-0.2, 0.2), (sy_ + ey) / 2 + ty * ln * r.uniform(-0.2, 0.2)
        s += f'<path d="M{f(sx_)},{f(sy_)} Q{f(mx)},{f(my)} {f(ex)},{f(ey)}"/>'
    return f'<g fill="none" stroke="{col}" stroke-width="{width}" stroke-linecap="round">{s}</g>'
