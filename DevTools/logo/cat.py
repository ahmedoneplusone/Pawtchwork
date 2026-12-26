"""Cute cat parts in the Meowsaic cut-out style (dark brown edge, pillow shading, fuzzy fur edge)."""
import math
from svgkit import smooth, xf, mirror, f, OUT, vol_filter, cutout

HEAD_R = [(0, -0.40), (0.18, -0.392), (0.33, -0.348), (0.43, -0.265), (0.49, -0.14),
          (0.515, -0.005), (0.538, 0.07), (0.505, 0.112), (0.528, 0.162), (0.468, 0.205),
          (0.40, 0.268), (0.27, 0.322), (0.13, 0.35), (0, 0.358)]
EAR_R = [(0.06, -0.33), (0.165, -0.48), (0.285, -0.605), (0.345, -0.652), (0.385, -0.608),
         (0.428, -0.44), (0.478, -0.24), (0.40, -0.18)]
INNER_R = [(0.14, -0.35), (0.225, -0.47), (0.31, -0.565), (0.345, -0.59), (0.366, -0.556),
           (0.395, -0.44), (0.418, -0.31), (0.30, -0.29)]

COATS = {
    "ginger": dict(base="#f7a23e", light="#ffd59a", shade="#a8401a", stripe="#d8661f", belly="#fff0d9",
                   muzzle="#fff4e4", inner="#ff9db0", tabby=True),
    "black": dict(base="#2c2733", light="#6a6276", shade="#000000", stripe=None, belly="#3a3442",
                  muzzle=None, inner="#ff8fa8", tabby=False),
    "grey": dict(base="#a3acc0", light="#e3e8f4", shade="#3d4258", stripe="#737c93", belly="#eef1f8",
                 muzzle="#f6f7fb", inner="#ffa0b6", tabby=True),
    "white": dict(base="#fbf6ef", light="#ffffff", shade="#8a7d93", stripe=None, belly="#ffffff",
                  muzzle="#ffffff", inner="#ffa8bc", tabby=False),
    "cream": dict(base="#f6d6c4", light="#fff0e6", shade="#9a5a52", stripe="#e3b19c", belly="#fff6f0",
                  muzzle="#fff8f2", inner="#ff9fb3", tabby=False),
    "tux": dict(base="#2d2a35", light="#6c6578", shade="#000000", stripe=None, belly="#fbf7f2",
                muzzle="#fbf7f2", inner="#ff8fa8", tabby=False),
    "calico": dict(base="#fff7ec", light="#ffffff", shade="#8b6a63", stripe=None, belly="#fffaf3",
                   muzzle="#ffffff", inner="#ffa2b6", tabby=False),
}
EYES = {
    "green": ("#f1ffb0", "#94dd3c", "#3c8a17"),
    "yellow": ("#fff6c2", "#ffcc33", "#c9780a"),
    "blue": ("#e3f6ff", "#5cc0ff", "#1d6fc9"),
    "amber": ("#fff1c6", "#ffaa2b", "#b85a08"),
    "teal": ("#e4fff6", "#3fd3b0", "#127a68"),
}


class Cat:
    def __init__(self, uid, cx, cy, W, coat="ginger", eyes="green", rot=0.0, expr="open",
                 mouth="open", look=(0.0, 0.0), blush=0.55, ow=None, line=None, rim=None, eye_scale=1.0,
                 head_pts=None, ear_pts=None, inner_pts=None, eye_x=0.205, eye_y=0.02, face_dy=0.0,
                 fluff=0.0, fluff_seed=3, pupil=1.0, eyes2=None):
        self.uid, self.cx, self.cy, self.W, self.rot = uid, cx, cy, W, rot
        self.head_pts = head_pts or HEAD_R; self.ear_pts = ear_pts or EAR_R; self.inner_pts = inner_pts or INNER_R
        self.eye_x, self.eye_y, self.face_dy = eye_x, eye_y, face_dy
        self.fluff, self.fluff_seed = fluff, fluff_seed
        self.pupil = pupil
        self.e2 = EYES[eyes2] if eyes2 else None
        self.rim = rim; self.eye_scale = eye_scale
        self.line = line or ("#c7b9d6" if coat == "black" else OUT)
        self.c = dict(COATS[coat]); self.coat = coat
        self.e = EYES[eyes]; self.expr = expr; self.mouth = mouth; self.look = look
        self.blush = blush
        self.ow = ow if ow is not None else W * 0.026

    # ---- geometry helpers
    def P(self, pts, sx=1.0):
        return xf(pts, self.cx, self.cy, self.W, self.rot, sx)

    def pt(self, x, y):
        return self.P([(x, y)])[0]

    def defs(self):
        u, c, e = self.uid, self.c, self.e
        W = self.W
        d = [vol_filter(f"vol{u}", W * 0.05, W * 0.045, c["shade"], 0.55, c["light"], 0.55, rim=self.rim),
             vol_filter(f"volS{u}", W * 0.025, W * 0.022, c["shade"], 0.5, c["light"], 0.5, rim=self.rim),
             f'<radialGradient id="iris{u}" cx="50%" cy="72%" r="72%"><stop offset="0" stop-color="{e[0]}"/>'
             f'<stop offset="0.5" stop-color="{e[1]}"/><stop offset="1" stop-color="{e[2]}"/></radialGradient>',
             (f'<radialGradient id="iris{u}b" cx="50%" cy="72%" r="72%"><stop offset="0" stop-color="{self.e2[0]}"/>'
              f'<stop offset="0.5" stop-color="{self.e2[1]}"/><stop offset="1" stop-color="{self.e2[2]}"/></radialGradient>' if self.e2 else ""),
             f'<linearGradient id="inner{u}" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="{c["inner"]}" stop-opacity="0.9"/>'
             f'<stop offset="1" stop-color="#ffe3ea" stop-opacity="0.55"/></linearGradient>',
             f'<clipPath id="headclip{u}"><path d="{self.head_d()}"/></clipPath>']
        return "\n".join(d)

    def head_d(self):
        return smooth(self.P(mirror(self.head_pts)))

    def head_fluffy_d(self):
        from fur import catmull_dense, fluffy
        W = self.W
        dense = catmull_dense(self.P(mirror(self.head_pts)), closed=True, n=12)
        cx, cy = self.cx, self.cy

        def amp_fn(x, y):
            u, v = (x - cx) / W, (y - cy) / W
            side = min(1.0, abs(u) / 0.45)
            cheek = 1.0 + 0.9 * max(0.0, 1 - abs(v - 0.12) / 0.2) * side
            top = 0.45 if v < -0.25 else 1.0
            return cheek * top
        return fluffy(dense, step=W * 0.034, amp=W * self.fluff, seed=self.fluff_seed, amp_fn=amp_fn)

    def ear_ds(self):
        r = smooth(self.P(self.ear_pts))
        l = smooth(self.P([(-x, y) for x, y in self.ear_pts]))
        ir = smooth(self.P(self.inner_pts))
        il = smooth(self.P([(-x, y) for x, y in self.inner_pts]))
        return r, l, ir, il

    # ---- layers
    def silhouette(self, extra_back="", extra_fill=""):
        """Head + ears (+ optional extra shapes drawn behind), outlined as one cut-out."""
        c, ow, u = self.c, self.ow, self.uid
        er, el, ir, il = self.ear_ds()
        hd = self.head_fluffy_d() if self.fluff > 0 else self.head_d()
        shapes = [er, el, hd]
        outline = "".join(f'<path d="{d}" fill="{OUT}" stroke="{OUT}" stroke-width="{f(ow*2)}" stroke-linejoin="round"/>' for d in shapes)
        fills = (f'<path d="{er}" fill="{c["base"]}"/><path d="{el}" fill="{c["base"]}"/>'
                 f'<path d="{hd}" fill="{c["base"]}"/>')
        if getattr(self, "hair", 0):
            from fur import catmull_dense, fringe
            W = self.W
            cx, cy = self.cx, self.cy
            dense = catmull_dense(self.P(mirror(self.head_pts)), closed=True, n=12)

            def k(x, y):
                uu, vv = (x - cx) / W, (y - cy) / W
                side = min(1.0, abs(uu) / 0.42)
                cheek = 0.55 + 0.9 * max(0.0, 1 - abs(vv - 0.14) / 0.22) * side
                return cheek * (0.35 if vv < -0.3 else 1.0)
            fills += fringe(dense, step=W * 0.0085, length=(W * 0.014 * self.hair, W * 0.032 * self.hair), width=W * 0.0075,
                            col=c["base"], seed=self.fluff_seed, flow=(0.0, 0.45), amp_fn=k, inset=W * 0.012)
        return cutout(f"vol{u}", extra_back + outline, fills + extra_fill)

    def ears_inner(self):
        er, el, ir, il = self.ear_ds()
        u, W = self.uid, self.W
        tufts = ""
        for sgn in (1, -1):
            for (a, b, cc) in [((0.24, -0.34), (0.27, -0.42), (0.30, -0.47)), ((0.31, -0.33), (0.34, -0.41), (0.355, -0.47)),
                               ((0.19, -0.36), (0.22, -0.42), (0.26, -0.45))]:
                p = self.P([(sgn * a[0], a[1]), (sgn * b[0], b[1]), (sgn * cc[0], cc[1])])
                tufts += (f'<path d="M{f(p[0][0])},{f(p[0][1])} Q{f(p[1][0])},{f(p[1][1])} {f(p[2][0])},{f(p[2][1])}" '
                          f'stroke="#fffaf5" stroke-width="{f(W*0.011)}" stroke-linecap="round" fill="none" opacity="0.9"/>')
        return (f'<g filter="url(#fuzzS)"><path d="{ir}" fill="url(#inner{u})"/><path d="{il}" fill="url(#inner{u})"/></g>'
                f'<g filter="url(#b2)">{tufts}</g>')

    def muzzle(self):
        c = self.c
        if not c.get("muzzle"):
            return ""
        u = self.uid
        parts = ""
        for (x, y, rx, ry) in [(-0.06, 0.168, 0.085, 0.066), (0.06, 0.168, 0.085, 0.066), (0, 0.235, 0.075, 0.055)]:
            (px, py) = self.pt(x, y)
            parts += f'<ellipse cx="{f(px)}" cy="{f(py)}" rx="{f(rx*self.W)}" ry="{f(ry*self.W)}" fill="{c["muzzle"]}"/>'
        return f'<g clip-path="url(#headclip{u})" filter="url(#b4)" opacity="0.95">{parts}</g>'

    def fur(self, clip=None, op=0.22):
        u = self.uid
        cp = clip or f"headclip{u}"
        return (f'<rect x="0" y="0" width="1024" height="1024" filter="url(#furgrain)" clip-path="url(#{cp})" '
                f'opacity="{op}" style="mix-blend-mode:soft-light"/>')

    def patches(self):
        """Coat markings on the head for tuxedo and calico cats."""
        c, W, u = self.c, self.W, self.uid
        s = ""
        if self.coat == "tux":
            blaze = self.P([(0.0, -0.06), (-0.07, 0.02), (-0.2, 0.2), (-0.12, 0.34), (0.0, 0.37), (0.12, 0.34), (0.2, 0.2), (0.07, 0.02)])
            s += f'<path d="{smooth(blaze)}" fill="#fbf7f2"/>'
        if self.coat == "calico":
            o = self.P([(-0.55, -0.45), (-0.05, -0.42), (-0.02, -0.2), (-0.12, -0.02), (-0.36, 0.06), (-0.6, 0.0)])
            b = self.P([(0.12, -0.45), (0.6, -0.45), (0.62, -0.05), (0.42, -0.02), (0.3, -0.16), (0.15, -0.25)])
            s += f'<path d="{smooth(o)}" fill="#f2953a"/><path d="{smooth(b)}" fill="#3b3338"/>'
        if not s:
            return ""
        return f'<g clip-path="url(#headclip{u})" filter="url(#b4)">{s}</g>'

    def stripes(self):
        c, W, u = self.c, self.W, self.uid
        if not c.get("tabby"):
            return ""
        s = ""
        forehead = [[(-0.02, -0.40), (0, -0.22), (0.02, -0.40)],
                    [(0.07, -0.395), (0.085, -0.25), (0.12, -0.39)],
                    [(-0.07, -0.395), (-0.085, -0.25), (-0.12, -0.39)]]
        for tri in forehead:
            p = self.P(tri)
            s += (f'<path d="M{f(p[0][0])},{f(p[0][1])} Q{f(p[1][0])},{f(p[1][1])} {f(p[2][0])},{f(p[2][1])}Z" '
                  f'fill="{c["stripe"]}" stroke="{c["stripe"]}" stroke-width="{f(W*0.012)}" stroke-linejoin="round"/>')
        for sgn in (1, -1):
            for (y0, y1, ln) in [(0.0, 0.03, 0.16), (0.08, 0.10, 0.13)]:
                p = self.P([(sgn * 0.53, y0 - 0.02), (sgn * (0.53 - ln), y1), (sgn * 0.53, y0 + 0.035)])
                s += (f'<path d="M{f(p[0][0])},{f(p[0][1])} Q{f(p[1][0])},{f(p[1][1])} {f(p[2][0])},{f(p[2][1])}Z" '
                      f'fill="{c["stripe"]}"/>')
        return f'<g clip-path="url(#headclip{u})" filter="url(#b2)" opacity="0.85">{s}</g>'

    def eye(self, sx):
        u, W = self.uid, self.W
        R = 0.118 * W * self.eye_scale
        ex, ey = self.pt(sx * self.eye_x, self.eye_y)
        lx, ly = self.look
        rot = self.rot
        if self.expr == "happy" or (self.expr == "wink" and sx > 0):
            p = self.P([(sx * self.eye_x - 0.09, self.eye_y + 0.03), (sx * self.eye_x, self.eye_y - 0.065), (sx * self.eye_x + 0.09, self.eye_y + 0.03)])
            lc = "#efe6f6" if self.coat in ("black", "tux") else OUT
            return (f'<path d="M{f(p[0][0])},{f(p[0][1])} Q{f(p[1][0])},{f(p[1][1])} {f(p[2][0])},{f(p[2][1])}" '
                    f'stroke="{lc}" stroke-width="{f(W*0.03)}" stroke-linecap="round" fill="none"/>')
        if self.expr == "sleep":
            ex_, ey_ = self.eye_x, self.eye_y - 0.005
            p = self.P([(sx * ex_ - 0.088, ey_), (sx * ex_, ey_ + 0.075), (sx * ex_ + 0.088, ey_)])
            lash = self.P([(sx * ex_ + sx * 0.088, ey_), (sx * ex_ + sx * 0.125, ey_ - 0.025)])
            return (f'<path d="M{f(p[0][0])},{f(p[0][1])} Q{f(p[1][0])},{f(p[1][1])} {f(p[2][0])},{f(p[2][1])}" '
                    f'stroke="{(self.line if self.coat not in ("black", "tux") else "#e9def3")}" stroke-width="{f(W*0.028)}" stroke-linecap="round" fill="none"/>'
                    f'<path d="M{f(lash[0][0])},{f(lash[0][1])} L{f(lash[1][0])},{f(lash[1][1])}" stroke="{(self.line if self.coat not in ("black", "tux") else "#e9def3")}" '
                    f'stroke-width="{f(W*0.02)}" stroke-linecap="round"/>')
        if self.expr == "heart":
            s = R * 1.15
            hp = (f"M0,{f(s*0.35)} C{f(-s*0.1)},{f(s*0.25)} {f(-s)},{f(-s*0.05)} {f(-s*0.55)},{f(-s*0.62)} "
                  f"C{f(-s*0.25)},{f(-s*0.98)} {f(-s*0.02)},{f(-s*0.6)} 0,{f(-s*0.38)} "
                  f"C{f(s*0.02)},{f(-s*0.6)} {f(s*0.25)},{f(-s*0.98)} {f(s*0.55)},{f(-s*0.62)} "
                  f"C{f(s)},{f(-s*0.05)} {f(s*0.1)},{f(s*0.25)} 0,{f(s*0.35)}Z")
            return (f'<g transform="translate({f(ex)},{f(ey+R*0.25)}) rotate({f(rot)})">'
                    f'<path d="{hp}" fill="{OUT}" transform="scale(1.18)"/>'
                    f'<path d="{hp}" fill="#ff4f86"/>'
                    f'<path d="{hp}" fill="#ffb3cb" transform="translate({f(-R*0.12)},{f(-R*0.18)}) scale(0.5)" opacity="0.8"/>'
                    f'<ellipse cx="{f(-R*0.42)}" cy="{f(-R*0.5)}" rx="{f(R*0.2)}" ry="{f(R*0.14)}" fill="#fff" transform="rotate(-35 {f(-R*0.42)} {f(-R*0.5)})"/>'
                    f'</g>')
        g = f'<g transform="translate({f(ex)},{f(ey)}) rotate({f(rot)})">'
        g += f'<ellipse rx="{f(R*1.13)}" ry="{f(R*1.21)}" fill="{OUT}"/>'
        g += f'<clipPath id="ic{u}{sx}"><ellipse rx="{f(R)}" ry="{f(R*1.08)}"/></clipPath>'
        irid = f"iris{u}b" if (self.e2 and sx < 0) else f"iris{u}"
        g += f'<ellipse rx="{f(R)}" ry="{f(R*1.08)}" fill="url(#{irid})"/>'
        g += f'<g clip-path="url(#ic{u}{sx})">'
        g += f'<ellipse cx="{f(lx*R*0.3)}" cy="{f(R*0.95+ly*R*0.2)}" rx="{f(R*0.75)}" ry="{f(R*0.42)}" fill="{self.e[0]}" opacity="0.55" filter="url(#b8)"/>'
        g += f'<ellipse cx="{f(lx*R*0.35)}" cy="{f(R*0.06+ly*R*0.3)}" rx="{f(R*0.56*self.pupil)}" ry="{f(R*0.7*self.pupil)}" fill="#1c1218"/>'
        g += f'<ellipse cx="0" cy="{f(-R*1.05)}" rx="{f(R*1.2)}" ry="{f(R*0.55)}" fill="#000" opacity="0.38" filter="url(#b8)"/>'
        g += '</g>'
        g += f'<circle cx="{f(-R*0.34+lx*R*0.2)}" cy="{f(-R*0.40+ly*R*0.2)}" r="{f(R*0.31)}" fill="#fff"/>'
        g += f'<circle cx="{f(R*0.38+lx*R*0.2)}" cy="{f(R*0.36+ly*R*0.2)}" r="{f(R*0.13)}" fill="#fff"/>'
        g += f'<circle cx="{f(R*0.12+lx*R*0.2)}" cy="{f(-R*0.62+ly*R*0.2)}" r="{f(R*0.07)}" fill="#fff" opacity="0.9"/>'
        g += '</g>'
        return g

    def face(self):
        W, u, c = self.W, self.uid, self.c
        out = ""
        # blush
        for sx in (1, -1):
            bx, by = self.pt(sx * 0.30, 0.135 + self.face_dy * 0.6)
            out += (f'<ellipse cx="{f(bx)}" cy="{f(by)}" rx="{f(W*0.078)}" ry="{f(W*0.048)}" fill="#ff5f8a" '
                    f'opacity="{self.blush}" filter="url(#b8)"/>')
        out += self.eye(1) + self.eye(-1)
        _r = math.radians(self.rot)
        out += f'<g transform="translate({f(-math.sin(_r) * self.face_dy * W)} {f(math.cos(_r) * self.face_dy * W)})">'
        # nose
        n = self.P([(-0.044, 0.098), (0.044, 0.098), (0.0, 0.142)])
        nd = (f"M{f(n[0][0])},{f(n[0][1])} Q{f(self.pt(0,0.084)[0])},{f(self.pt(0,0.084)[1])} {f(n[1][0])},{f(n[1][1])} "
              f"Q{f(self.pt(0.05,0.112)[0])},{f(self.pt(0.05,0.112)[1])} {f(self.pt(0.012,0.137)[0])},{f(self.pt(0.012,0.137)[1])} "
              f"Q{f(n[2][0])},{f(n[2][1])} {f(self.pt(-0.012,0.137)[0])},{f(self.pt(-0.012,0.137)[1])} "
              f"Q{f(self.pt(-0.05,0.112)[0])},{f(self.pt(-0.05,0.112)[1])} {f(n[0][0])},{f(n[0][1])}Z")
        sw = W * 0.0155
        out += f'<path d="{nd}" fill="#ff8aa2" stroke="{OUT}" stroke-width="{f(W*0.012)}" stroke-linejoin="round"/>'
        hx, hy = self.pt(-0.012, 0.103)
        out += f'<ellipse cx="{f(hx)}" cy="{f(hy)}" rx="{f(W*0.016)}" ry="{f(W*0.009)}" fill="#fff" opacity="0.85"/>'
        # mouth
        if self.mouth == "o":
            ox_, oy_ = self.pt(0, 0.205)
            out += (f'<ellipse cx="{f(ox_)}" cy="{f(oy_)}" rx="{f(W*0.038)}" ry="{f(W*0.048)}" fill="#7d1f35" stroke="{OUT}" stroke-width="{f(sw)}"/>'
                    f'<ellipse cx="{f(ox_)}" cy="{f(oy_+W*0.02)}" rx="{f(W*0.022)}" ry="{f(W*0.014)}" fill="#ff7f9c"/>')
        a = self.P([(0, 0.142), (0, 0.168)])
        m = self.P([(-0.072, 0.158), (-0.036, 0.205), (0, 0.168), (0.036, 0.205), (0.072, 0.158)])
        if self.mouth == "open":
            o = self.P([(-0.045, 0.182), (-0.03, 0.262), (0.0, 0.272), (0.03, 0.262), (0.045, 0.182)])
            od = (f"M{f(o[0][0])},{f(o[0][1])} C{f(o[1][0])},{f(o[1][1])} {f(o[1][0])},{f(o[1][1])} {f(o[2][0])},{f(o[2][1])} "
                  f"C{f(o[3][0])},{f(o[3][1])} {f(o[3][0])},{f(o[3][1])} {f(o[4][0])},{f(o[4][1])} "
                  f"Q{f(self.pt(0,0.17)[0])},{f(self.pt(0,0.17)[1])} {f(o[0][0])},{f(o[0][1])}Z")
            out += f'<clipPath id="mc{u}"><path d="{od}"/></clipPath>'
            out += f'<path d="{od}" fill="#7d1f35" stroke="{OUT}" stroke-width="{f(sw)}" stroke-linejoin="round"/>'
            tx, ty = self.pt(0, 0.262)
            out += f'<g clip-path="url(#mc{u})"><ellipse cx="{f(tx)}" cy="{f(ty)}" rx="{f(W*0.045)}" ry="{f(W*0.035)}" fill="#ff7f9c"/></g>'
        if self.mouth != "o":
            out += (f'<path d="M{f(a[0][0])},{f(a[0][1])} L{f(a[1][0])},{f(a[1][1])}" stroke="{self.line}" stroke-width="{f(sw)}" stroke-linecap="round"/>')
        if self.mouth != "o": out += (f'<path d="M{f(m[0][0])},{f(m[0][1])} Q{f(m[1][0])},{f(m[1][1])} {f(m[2][0])},{f(m[2][1])} '
                f'Q{f(m[3][0])},{f(m[3][1])} {f(m[4][0])},{f(m[4][1])}" stroke="{self.line}" stroke-width="{f(sw)}" '
                f'stroke-linecap="round" stroke-linejoin="round" fill="none"/>')
        if self.mouth == "tongue":
            tq = self.P([(-0.05, 0.19), (-0.055, 0.29), (0.0, 0.33), (0.055, 0.29), (0.05, 0.19)])
            td = (f"M{f(tq[0][0])},{f(tq[0][1])} C{f(tq[1][0])},{f(tq[1][1])} {f(tq[1][0])},{f(tq[1][1])} {f(tq[2][0])},{f(tq[2][1])} "
                  f"C{f(tq[3][0])},{f(tq[3][1])} {f(tq[3][0])},{f(tq[3][1])} {f(tq[4][0])},{f(tq[4][1])}Z")
            out += f'<path d="{td}" fill="#ff6f8f" stroke="{OUT}" stroke-width="{f(sw)}" stroke-linejoin="round"/>'
            l1, l2 = self.P([(0.0, 0.21), (0.0, 0.29)])
            out += f'<path d="M{f(l1[0])},{f(l1[1])} L{f(l2[0])},{f(l2[1])}" stroke="#d94a6c" stroke-width="{f(sw*0.8)}" stroke-linecap="round"/>'
            hx_, hy_ = self.pt(-0.018, 0.255)
            out += f'<ellipse cx="{f(hx_)}" cy="{f(hy_)}" rx="{f(W*0.012)}" ry="{f(W*0.02)}" fill="#ffffff" opacity="0.55"/>'
        # whiskers
        wh = ""
        for sx in (1, -1):
            wk = getattr(self, "whisk", 1.0)          # whisker length (1 = the icons; shorter for the title logo)
            for i, (y0, y1, x1, bend) in enumerate([(0.125, 0.06, 0.66, -0.03), (0.155, 0.15, 0.68, 0.0), (0.185, 0.24, 0.63, 0.03)]):
                x1 = 0.13 + (x1 - 0.13) * wk
                p = self.P([(sx * 0.13, y0), (sx * (0.13 + 0.29 * wk), (y0 + y1) / 2 + bend - 0.015), (sx * x1, y1)])
                wh += (f'<path d="M{f(p[0][0])},{f(p[0][1])} Q{f(p[1][0])},{f(p[1][1])} {f(p[2][0])},{f(p[2][1])}" '
                       f'fill="none" stroke-linecap="round"/>')
        out += (f'<g stroke="{OUT}" stroke-width="{f(W*0.02)}" opacity="0.28">{wh}</g>'
                f'<g stroke="#fffaf2" stroke-width="{f(W*0.0095)}">{wh}</g>')
        out += '</g>'
        return out


def paw(cx, cy, r, ang, coat, uid, toes=True, beans=False, ow=None, line=None):
    """Cat paw seen from above: oval pad with three toe bumps toward ang (degrees).
    Returns (fill_svg, outline_svg, detail_svg)."""
    a = math.radians(ang)
    ux, uy = math.cos(a), math.sin(a)
    ow = ow if ow is not None else r * 0.09
    shapes = [("e", cx - ux * r * 0.14, cy - uy * r * 0.14, r * 0.96, r * 0.84)]
    tps = []
    for t in (-1, 0, 1):
        ta = a + t * math.radians(40)
        tx, ty = cx + math.cos(ta) * r * 0.6, cy + math.sin(ta) * r * 0.6
        shapes.append(("c", tx, ty, r * 0.37, r * 0.37))
        tps.append((tx, ty, ta))

    def draw(fill, extra=""):
        o = ""
        for k, x, y, rx, ry in shapes:
            if k == "e":
                o += (f'<ellipse cx="{f(x)}" cy="{f(y)}" rx="{f(rx)}" ry="{f(ry)}" transform="rotate({f(ang)} {f(x)} {f(y)})" '
                      f'fill="{fill}"{extra}/>')
            else:
                o += f'<circle cx="{f(x)}" cy="{f(y)}" r="{f(rx)}" fill="{fill}"{extra}/>'
        return o
    fill_svg = draw(coat["base"])
    out_svg = draw(OUT, f' stroke="{OUT}" stroke-width="{f(ow*2)}"')
    det = ""
    lc = line or OUT
    if toes:
        for t in (-0.5, 0.5):
            ta = a + t * math.radians(40)
            bx, by = cx + math.cos(ta) * r * 0.86, cy + math.sin(ta) * r * 0.86
            ex, ey = cx + math.cos(ta) * r * 0.5, cy + math.sin(ta) * r * 0.5
            det += (f'<path d="M{f(bx)},{f(by)} L{f(ex)},{f(ey)}" stroke="{lc}" stroke-width="{f(r*0.11)}" '
                    f'stroke-linecap="round" opacity="0.7"/>')
    if beans:
        bx, by = cx - ux * r * 0.2, cy - uy * r * 0.2
        det += (f'<ellipse cx="{f(bx)}" cy="{f(by)}" rx="{f(r*0.42)}" ry="{f(r*0.36)}" transform="rotate({f(ang)} {f(bx)} {f(by)})" '
                f'fill="#ff9fb3"/>')
        for tx, ty, ta in tps:
            det += f'<ellipse cx="{f(tx)}" cy="{f(ty)}" rx="{f(r*0.2)}" ry="{f(r*0.18)}" fill="#ff9fb3"/>'
    return fill_svg, out_svg, det
