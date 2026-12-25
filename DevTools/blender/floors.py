# Blender (Cycles): the game's floors as seamless top-down tiles. Each floor is built in 3D over a T x T square
# (1 Blender unit = 1 game unit, Blender +Y = up the screen); everything near an edge is repeated one tile over on
# the other side, so shadows, bevels and blades run on across the seams. Lit by an even sky and a soft high sun, so
# the pictures carry the relief (bevels, gaps, weave, ripples, blades) but no direction the game would contradict.
# Output: out/floors/<name>.png. floors.txt (optional) lists which floors to render.
import bpy, bmesh, sys, os, math, random
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
work = argv[0]
WANT = open(os.path.join(work, 'floors.txt')).read().split() if os.path.exists(os.path.join(work, 'floors.txt')) else None
FAST = os.path.exists(os.path.join(work, 'fast.flag'))
OUT = os.path.join(work, 'out', 'floors')
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


# ------------------------------------------------------------------ helpers
def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) for x in c) + (1.0,)


def setin(node, name, v):
    if name in node.inputs: node.inputs[name].default_value = v


def sock(coll, ident):
    for x in coll:
        if x.identifier == ident: return x
    raise KeyError(ident)


def mat(name, color, rough=0.6, spec=0.25, sheen=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = lin(color)
    b.inputs['Roughness'].default_value = rough
    setin(b, 'Specular IOR Level', spec)
    setin(b, 'Sheen Weight', sheen)
    return m


def bsdf(m): return m.node_tree.nodes['Principled BSDF']


def node(m, kind, **props):
    n = m.node_tree.nodes.new(kind)
    for k, v in props.items(): setattr(n, k, v)
    return n


def link(m, a, b): m.node_tree.links.new(a, b)


def mix_rgb(m, fac, c1, c2):
    mx = node(m, 'ShaderNodeMix', data_type='RGBA')
    sock(mx.inputs, 'A_Color').default_value = lin(c1) if isinstance(c1, str) else c1
    sock(mx.inputs, 'B_Color').default_value = lin(c2) if isinstance(c2, str) else c2
    link(m, fac, sock(mx.inputs, 'Factor_Float'))
    return mx


def mix_links(m, fac, a, b):
    mx = node(m, 'ShaderNodeMix', data_type='RGBA')
    link(m, fac, sock(mx.inputs, 'Factor_Float')); link(m, a, sock(mx.inputs, 'A_Color')); link(m, b, sock(mx.inputs, 'B_Color'))
    return sock(mx.outputs, 'Result_Color')


def bump(m, height, strength, dist=0.01):
    bn = node(m, 'ShaderNodeBump')
    bn.inputs['Strength'].default_value = strength; setin(bn, 'Distance', dist)
    link(m, height, bn.inputs['Height']); link(m, bn.outputs['Normal'], bsdf(m).inputs['Normal'])


def ramp(m, fac, stops):
    r = node(m, 'ShaderNodeValToRGB')
    els = r.color_ramp.elements
    while len(els) > len(stops): els.remove(els[-1])
    while len(els) < len(stops): els.new(0.5)
    for e, (p, c) in zip(els, stops): e.position = p; e.color = lin(c)
    link(m, fac, r.inputs['Fac'])
    return r


def seeded_coords(m, stretch=(1, 1, 1)):
    """object coordinates shifted by the object's own 'seed' (copies one tile over share it, so seams match)"""
    tc = node(m, 'ShaderNodeTexCoord')
    at = node(m, 'ShaderNodeAttribute', attribute_type='OBJECT', attribute_name='seed')
    comb = node(m, 'ShaderNodeCombineXYZ')
    for i, k in enumerate((17.3, 31.7, 5.1)):
        mm = node(m, 'ShaderNodeMath', operation='MULTIPLY'); mm.inputs[1].default_value = k
        link(m, at.outputs['Fac'], mm.inputs[0]); link(m, mm.outputs[0], comb.inputs[i])
    add = node(m, 'ShaderNodeVectorMath', operation='ADD')
    link(m, tc.outputs['Object'], add.inputs[0]); link(m, comb.outputs[0], add.inputs[1])
    mp = node(m, 'ShaderNodeMapping'); mp.inputs['Scale'].default_value = stretch
    link(m, add.outputs[0], mp.inputs['Vector'])
    return mp.outputs['Vector'], at.outputs['Fac']


def finish(o, m=None, bev=0.0, seg=3, smooth=False):
    if bev > 0:
        bv = o.modifiers.new('Bevel', 'BEVEL'); bv.width = bev; bv.segments = seg
        bv.limit_method = 'ANGLE'; bv.angle_limit = math.radians(40)
        try: bv.harden_normals = True
        except Exception: pass
    if smooth:
        try: o.data.shade_smooth()
        except Exception: pass
    if m is not None and len(o.data.materials) == 0: o.data.materials.append(m)
    return o


def box(size, loc, m, bev=0.0, rot_z=0.0):
    bpy.ops.mesh.primitive_cube_add(location=loc)
    o = bpy.context.active_object
    o.scale = (size[0] / 2, size[1] / 2, size[2] / 2); o.rotation_euler = (0, 0, rot_z)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return finish(o, m, bev)


def wrap(objs, T, margin):
    """repeat everything that comes near an edge one tile over, so the picture runs on seamlessly"""
    bpy.context.view_layer.update()
    for o in objs:
        lo = Vector((min(v[0] for v in o.bound_box), min(v[1] for v in o.bound_box), 0))
        hi = Vector((max(v[0] for v in o.bound_box), max(v[1] for v in o.bound_box), 0))
        lo = o.matrix_world @ lo; hi = o.matrix_world @ hi
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                if dx == 0 and dy == 0: continue
                ax0, ax1 = lo.x + dx * T, hi.x + dx * T
                ay0, ay1 = lo.y + dy * T, hi.y + dy * T
                if ax1 < -margin or ax0 > T + margin or ay1 < -margin or ay0 > T + margin: continue
                c = o.copy(); c.location = o.location + Vector((dx * T, dy * T, 0))
                scene.collection.objects.link(c)


def ground(T, m, z=0.0):
    bpy.ops.mesh.primitive_plane_add(size=1, location=(T / 2, T / 2, z))
    o = bpy.context.active_object; o.scale = (T * 3, T * 3, 1)
    o.data.materials.append(m)
    return o


def periodic(x, y, T, terms):
    """a smooth random field that repeats every T: a sum of waves with whole numbers of crests per tile"""
    f = np.zeros_like(x)
    for (kx, ky, amp, ph) in terms:
        f += amp * np.sin(2 * np.pi * (kx * x + ky * y) / T + ph)
    return f


def rand_terms(rnd, n, kmax, amp):
    out = []
    for _ in range(n):
        kx, ky = rnd.randint(-kmax, kmax), rnd.randint(-kmax, kmax)
        if kx == 0 and ky == 0: kx = 1
        out.append((kx, ky, amp / math.sqrt(kx * kx + ky * ky), rnd.uniform(0, 2 * math.pi)))
    return out


def mesh_from(name, verts, faces, cols=None, m=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    me.update()
    if cols is not None:
        ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        ca.data.foreach_set('color', np.asarray(cols, np.float32).ravel())
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o)
    if m is not None: me.materials.append(m)
    return o


def vcol_mat(name, rough=0.6, spec=0.2, sheen=0.0):
    m = mat(name, '#FFFFFF', rough, spec, sheen)
    at = node(m, 'ShaderNodeAttribute', attribute_type='GEOMETRY', attribute_name='Col')
    link(m, at.outputs['Color'], bsdf(m).inputs['Base Color'])
    return m


def clear():
    for o in list(scene.objects):
        if o.name not in keep: bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials):
        for d in list(coll):
            if d.users == 0: coll.remove(d)


# ------------------------------------------------------------------ wood boards
def planks(T, cols, lengths, tones, seam, grain_dark, gap=0.016, h=0.05, seed=1, nails=False, rough=0.5):
    rnd = random.Random(seed)
    ground(T, mat('seam', seam, 0.9), z=-0.002)
    w = T / cols
    base = []
    pm = mat('plank', tones[0], rough, 0.28)
    vec, sd = seeded_coords(pm, (1.0, 0.07, 1.0))
    # grain: long wavy lines along the board, and slow colour drift
    wv = node(pm, 'ShaderNodeTexWave', wave_type='BANDS', bands_direction='X')
    wv.inputs['Scale'].default_value = 9.0; wv.inputs['Distortion'].default_value = 7.0
    wv.inputs['Detail'].default_value = 3.0; wv.inputs['Detail Scale'].default_value = 1.4
    link(pm, vec, wv.inputs['Vector'])
    nz = node(pm, 'ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 2.2; nz.inputs['Detail'].default_value = 3.0
    link(pm, vec, nz.inputs['Vector'])
    # the board's own tone: picked by its seed between the tones
    tone = ramp(pm, sd, [(i / max(1, len(tones) - 1), c) for i, c in enumerate(tones)])
    tone.color_ramp.interpolation = 'CONSTANT' if len(tones) > 2 else 'LINEAR'
    gr = ramp(pm, wv.outputs['Fac'], [(0.0, '#FFFFFF'), (0.55, '#FFFFFF'), (0.82, grain_dark), (1.0, '#FFFFFF')])
    mul = node(pm, 'ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY')
    sock(mul.inputs, 'Factor_Float').default_value = 0.55
    link(pm, tone.outputs['Color'], sock(mul.inputs, 'A_Color')); link(pm, gr.outputs['Color'], sock(mul.inputs, 'B_Color'))
    drift = node(pm, 'ShaderNodeMix', data_type='RGBA', blend_type='OVERLAY')
    sock(drift.inputs, 'Factor_Float').default_value = 0.18
    link(pm, sock(mul.outputs, 'Result_Color'), sock(drift.inputs, 'A_Color')); link(pm, nz.outputs['Color'], sock(drift.inputs, 'B_Color'))
    link(pm, sock(drift.outputs, 'Result_Color'), bsdf(pm).inputs['Base Color'])
    bump(pm, wv.outputs['Fac'], 0.06, 0.004)
    nail = mat('nail', '#3A2E28', 0.35, 0.6)
    for c in range(cols):
        ls, tot = [], 0.0
        while tot < T - 1e-6:
            L = rnd.choice(lengths)
            if T - tot - L < min(lengths) * 0.7: L = T - tot
            ls.append(L); tot += L
        y = rnd.uniform(0, T)
        for L in ls:
            cx, cy = c * w + w / 2, y + L / 2
            o = box((w - gap, L - gap, h), (cx, cy, h / 2), pm, bev=0.012)
            o['seed'] = rnd.random()
            base.append(o)
            if nails:
                for ey in (y + 0.09, y + L - 0.09):
                    for ex in (cx - w * 0.28, cx + w * 0.28):
                        bpy.ops.mesh.primitive_cylinder_add(radius=0.016, depth=0.01, location=(ex, ey, h + 0.002), vertices=12)
                        n = bpy.context.active_object; finish(n, nail, smooth=True); base.append(n)
            y += L
    for o in list(base):
        # boards that run off the top come back in at the bottom
        if o.location.y > T: o.location.y -= T
    wrap(base, T, 0.6)


# ------------------------------------------------------------------ tatami
def tatami(T, seed=3):
    rnd = random.Random(seed)
    ground(T, mat('tgap', '#6E6040', 0.9), z=-0.002)
    mats = []
    tm = mat('igusa', '#D9CB8F', 0.75, 0.15, 0.2)
    vec, sd = seeded_coords(tm)
    # woven rush: fine ridges across the mat, faint warp threads along it, and each mat a touch greener or golder
    ridge = node(tm, 'ShaderNodeTexWave', wave_type='BANDS', bands_direction='X', wave_profile='SIN')
    ridge.inputs['Scale'].default_value = 34.0; ridge.inputs['Distortion'].default_value = 0.6
    link(tm, vec, ridge.inputs['Vector'])
    warp = node(tm, 'ShaderNodeTexWave', wave_type='BANDS', bands_direction='Y', wave_profile='SIN')
    warp.inputs['Scale'].default_value = 9.0
    link(tm, vec, warp.inputs['Vector'])
    fib = node(tm, 'ShaderNodeTexNoise'); fib.inputs['Scale'].default_value = 60.0; fib.inputs['Detail'].default_value = 4.0
    m1 = node(tm, 'ShaderNodeMapping'); m1.inputs['Scale'].default_value = (40.0, 1.0, 1.0)
    link(tm, vec, m1.inputs['Vector']); link(tm, m1.outputs['Vector'], fib.inputs['Vector'])
    tone = ramp(tm, sd, [(0.0, '#CFC283'), (0.5, '#D9CB8F'), (1.0, '#C9C07A')])
    shade = ramp(tm, ridge.outputs['Fac'], [(0.0, '#B8A66C'), (0.45, '#FFFFFF'), (1.0, '#F4EFD8')])
    mul = node(tm, 'ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); sock(mul.inputs, 'Factor_Float').default_value = 0.6
    link(tm, tone.outputs['Color'], sock(mul.inputs, 'A_Color')); link(tm, shade.outputs['Color'], sock(mul.inputs, 'B_Color'))
    ov = node(tm, 'ShaderNodeMix', data_type='RGBA', blend_type='OVERLAY'); sock(ov.inputs, 'Factor_Float').default_value = 0.25
    link(tm, sock(mul.outputs, 'Result_Color'), sock(ov.inputs, 'A_Color')); link(tm, fib.outputs['Color'], sock(ov.inputs, 'B_Color'))
    link(tm, sock(ov.outputs, 'Result_Color'), bsdf(tm).inputs['Base Color'])
    hsum = node(tm, 'ShaderNodeMath', operation='MULTIPLY_ADD'); hsum.inputs[1].default_value = 0.25
    link(tm, warp.outputs['Fac'], hsum.inputs[0]); link(tm, ridge.outputs['Fac'], hsum.inputs[2])
    bump(tm, hsum.outputs[0], 0.35, 0.004)
    heri = mat('heri', '#36463A', 0.7, 0.15, 0.4)
    hz = node(heri, 'ShaderNodeTexWave', wave_type='BANDS', bands_direction='X'); hz.inputs['Scale'].default_value = 22.0
    hr = ramp(heri, hz.outputs['Fac'], [(0.0, '#2F3D33'), (0.5, '#3E5040'), (1.0, '#2F3D33')])
    link(heri, hr.outputs['Color'], bsdf(heri).inputs['Base Color'])
    gap, hh = 0.012, 0.07
    rows = int(T)
    for r in range(rows):
        off = 1.0 if r % 2 else 0.0
        for k in range(int(T / 2) + 1):
            x0 = off + k * 2.0
            if x0 >= T: continue
            cx, cy = x0 + 1.0, r + 0.5
            o = box((2.0 - gap, 1.0 - gap, hh), (cx, cy, hh / 2), tm, bev=0.016)
            o['seed'] = rnd.random(); mats.append(o)
            for s in (-1, 1):
                b = box((2.0 - gap, 0.062, hh + 0.006), (cx, cy + s * (0.5 - gap / 2 - 0.031), (hh + 0.006) / 2), heri, bev=0.01)
                mats.append(b)
    for o in mats:
        if o.location.x > T: o.location.x -= T
    wrap(mats, T, 0.6)


# ------------------------------------------------------------------ beach sand
def sand(T, seed=5):
    rnd = random.Random(seed)
    n = 300 if FAST else 520
    mg = 0.5
    xs = np.linspace(-mg, T + mg, n); ys = np.linspace(-mg, T + mg, n)
    X, Y = np.meshgrid(xs, ys)
    warp = periodic(X, Y, T, rand_terms(rnd, 6, 2, 1.6))
    ripple = 0.010 * np.sin(2 * np.pi * (22 * X + 3 * Y) / T + warp) ** 3
    ripple += 0.004 * np.sin(2 * np.pi * (31 * X - 7 * Y) / T + 0.7 * warp)
    dune = periodic(X, Y, T, rand_terms(rnd, 5, 2, 0.02))
    Z = ripple + dune
    damp = 0.5 + 0.5 * np.tanh(periodic(X, Y, T, rand_terms(rnd, 5, 3, 1.4)) - 0.6)
    verts = np.stack([X.ravel(), Y.ravel(), Z.ravel()], 1)
    idx = np.arange(n * n).reshape(n, n)
    faces = np.stack([idx[:-1, :-1].ravel(), idx[:-1, 1:].ravel(), idx[1:, 1:].ravel(), idx[1:, :-1].ravel()], 1)
    dry, wet = np.array(lin('#EBD5A8')[:3]), np.array(lin('#D2B582')[:3])
    crest = np.clip((ripple / 0.012) * 0.5 + 0.5, 0, 1)[..., None]
    col = dry * (1 - damp[..., None] * 0.6) + wet * damp[..., None] * 0.6
    col = col * (0.94 + 0.08 * crest)
    cols = np.concatenate([col.reshape(-1, 3), np.ones((n * n, 1))], 1)
    sm = vcol_mat('sand', 0.9, 0.12)
    # fine grains and the odd sparkle (tiny enough that a seam cannot be seen)
    g = node(sm, 'ShaderNodeTexNoise'); g.inputs['Scale'].default_value = 900.0; g.inputs['Detail'].default_value = 2.0
    at = sm.node_tree.nodes['Attribute']
    ov = node(sm, 'ShaderNodeMix', data_type='RGBA', blend_type='OVERLAY'); sock(ov.inputs, 'Factor_Float').default_value = 0.35
    link(sm, at.outputs['Color'], sock(ov.inputs, 'A_Color')); link(sm, g.outputs['Color'], sock(ov.inputs, 'B_Color'))
    link(sm, sock(ov.outputs, 'Result_Color'), bsdf(sm).inputs['Base Color'])
    bump(sm, g.outputs['Fac'], 0.25, 0.002)
    o = mesh_from('sand', verts, faces, cols, sm)
    o.data.shade_smooth()
    # a few shell crumbs and pebbles
    bits = []
    shell = mat('crumb', '#F6E6D2', 0.5, 0.3); peb = mat('pebble', '#B9A58C', 0.7)
    for k in range(70):
        x, y = rnd.uniform(0, T), rnd.uniform(0, T)
        z = float(np.interp(0, [0], [0]))
        bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(x, y, 0.006), segments=12, ring_count=8)
        b = bpy.context.active_object
        s = rnd.uniform(0.008, 0.02)
        b.scale = (s * rnd.uniform(1, 1.8), s, s * 0.45); b.rotation_euler = (0, 0, rnd.uniform(0, 6.3))
        finish(b, shell if k % 3 else peb, smooth=True); bits.append(b)
    wrap(bits, T, 0.1)


# ------------------------------------------------------------------ lawn
def lawn(T, seed=7):
    rnd = np.random.default_rng(seed)
    ground(T, mat('soil', '#4E7A34', 0.95))
    dens = 600 if FAST else 1900
    N = int(T * T * dens)
    px, py = rnd.uniform(0, T, N), rnd.uniform(0, T, N)
    # copies of the blades near an edge, one tile over
    extra = []
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            if dx == 0 and dy == 0: continue
            sel = ((px + dx * T > -0.2) & (px + dx * T < T + 0.2) & (py + dy * T > -0.2) & (py + dy * T < T + 0.2))
            extra.append(np.nonzero(sel)[0])
    base = np.arange(N)
    idx = np.concatenate([base] + extra)
    offx = np.concatenate([np.zeros(N)] + [np.full(len(e), dx * T) for e, (dx, dy) in zip(extra, [(a, b) for a in (-1, 0, 1) for b in (-1, 0, 1) if not (a == 0 and b == 0)])])
    offy = np.concatenate([np.zeros(N)] + [np.full(len(e), dy * T) for e, (dx, dy) in zip(extra, [(a, b) for a in (-1, 0, 1) for b in (-1, 0, 1) if not (a == 0 and b == 0)])])
    M = len(idx)
    r2 = np.random.default_rng(seed + 1)
    ang = r2.uniform(0, 2 * np.pi, N)[idx]
    lean = r2.uniform(0.35, 1.0, N)[idx]
    hgt = r2.uniform(0.05, 0.13, N)[idx]
    wid = r2.uniform(0.010, 0.017, N)[idx]
    tone = r2.uniform(0, 1, N)[idx]
    # a lawn has patches: a slow repeating field makes some areas lusher, some drier
    rr = random.Random(seed)
    patch = periodic(px, py, T, rand_terms(rr, 6, 3, 1.0))[idx]
    x0, y0 = px[idx] + offx, py[idx] + offy
    segs = 4
    verts = np.zeros((M, segs * 2 + 1, 3))
    for s in range(segs + 1):
        t = s / segs
        dx = np.cos(ang) * lean * hgt * t ** 1.6
        dy = np.sin(ang) * lean * hgt * t ** 1.6
        z = hgt * (t - 0.35 * lean * t * t)
        w = wid * (1 - t) ** 0.8
        nx, ny = -np.sin(ang), np.cos(ang)
        if s < segs:
            verts[:, 2 * s, 0] = x0 + dx + nx * w; verts[:, 2 * s, 1] = y0 + dy + ny * w; verts[:, 2 * s, 2] = z
            verts[:, 2 * s + 1, 0] = x0 + dx - nx * w; verts[:, 2 * s + 1, 1] = y0 + dy - ny * w; verts[:, 2 * s + 1, 2] = z
        else:
            verts[:, 2 * s, 0] = x0 + dx; verts[:, 2 * s, 1] = y0 + dy; verts[:, 2 * s, 2] = z
    per = segs * 2 + 1
    base_i = (np.arange(M) * per)[:, None]
    quads = []
    for s in range(segs - 1):
        quads.append(np.stack([2 * s, 2 * s + 1, 2 * s + 3, 2 * s + 2], 1) if False else np.array([2 * s, 2 * s + 1, 2 * s + 3, 2 * s + 2]))
    faces_q = np.concatenate([base_i + q for q in quads], 1).reshape(-1, 4)
    tri = np.array([2 * (segs - 1), 2 * (segs - 1) + 1, 2 * segs])
    faces_t = (base_i + tri).reshape(-1, 3)
    pal = np.array([lin(c)[:3] for c in ('#4E9A3C', '#5DAA45', '#6DB84E', '#79C456', '#8DCC5E', '#A6D46A')])
    ci = np.clip((tone * 0.7 + (patch * 0.25 + 0.5) * 0.5) * (len(pal) - 1), 0, len(pal) - 1)
    c0 = pal[np.floor(ci).astype(int)]; c1 = pal[np.minimum(np.floor(ci).astype(int) + 1, len(pal) - 1)]
    fr = (ci - np.floor(ci))[:, None]
    bc = c0 * (1 - fr) + c1 * fr
    cols = np.zeros((M, per, 4)); cols[..., 3] = 1
    for s in range(per):
        t = (s // 2) / segs
        cols[:, s, :3] = bc * (0.62 + 0.5 * t)          # dark at the root, light at the tip
    gm = vcol_mat('blades', 0.55, 0.25, 0.3)
    me = bpy.data.meshes.new('lawn')
    allv = verts.reshape(-1, 3)
    me.vertices.add(len(allv)); me.vertices.foreach_set('co', allv.ravel())
    nq, nt = len(faces_q), len(faces_t)
    me.loops.add(nq * 4 + nt * 3); me.polygons.add(nq + nt)
    me.loops.foreach_set('vertex_index', np.concatenate([faces_q.ravel(), faces_t.ravel()]).astype(np.int32))
    starts = np.concatenate([np.arange(nq) * 4, nq * 4 + np.arange(nt) * 3]).astype(np.int32)
    totals = np.concatenate([np.full(nq, 4), np.full(nt, 3)]).astype(np.int32)
    me.polygons.foreach_set('loop_start', starts); me.polygons.foreach_set('loop_total', totals)
    me.update(calc_edges=True)
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    ca.data.foreach_set('color', cols.reshape(-1, 4).astype(np.float32).ravel())
    o = bpy.data.objects.new('lawn', me); scene.collection.objects.link(o); me.materials.append(gm)
    # clover leaves and little daisies
    rnd2 = random.Random(seed)
    clover = mat('clover', '#4F9E3E', 0.6, 0.2, 0.2); petal = mat('petal', '#FFFFFF', 0.5, 0.2); eye = mat('eye', '#FFC23D', 0.5)
    bits = []
    for k in range(int(T * T * (1.2 if FAST else 2.5))):
        x, y = rnd2.uniform(0, T), rnd2.uniform(0, T)
        if k % 3:
            for j in range(3):
                a = j / 3 * 2 * math.pi + rnd2.uniform(-0.3, 0.3)
                bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(x + math.cos(a) * 0.028, y + math.sin(a) * 0.028, 0.09), segments=12, ring_count=6)
                l = bpy.context.active_object; l.scale = (0.03, 0.026, 0.006); l.rotation_euler = (0, 0, a)
                finish(l, clover, smooth=True); bits.append(l)
        else:
            for j in range(9):
                a = j / 9 * 2 * math.pi
                bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(x + math.cos(a) * 0.026, y + math.sin(a) * 0.026, 0.11), segments=10, ring_count=6)
                p = bpy.context.active_object; p.scale = (0.022, 0.008, 0.004); p.rotation_euler = (0, 0, a)
                finish(p, petal, smooth=True); bits.append(p)
            bpy.ops.mesh.primitive_uv_sphere_add(radius=0.013, location=(x, y, 0.113), segments=12, ring_count=6)
            c = bpy.context.active_object; c.scale = (1, 1, 0.5); finish(c, eye, smooth=True); bits.append(c)
    wrap(bits, T, 0.1)


# ------------------------------------------------------------------ forest floor
def forest(T, seed=11):
    rnd = random.Random(seed)
    nr = np.random.default_rng(seed)
    n = 260
    xs = np.linspace(-0.5, T + 0.5, n)
    X, Y = np.meshgrid(xs, xs)
    Z = periodic(X, Y, T, rand_terms(rnd, 6, 3, 0.004))       # nearly flat, so nothing lying on it gets buried
    tone = 0.5 + 0.5 * np.tanh(periodic(X, Y, T, rand_terms(rnd, 14, 4, 0.9)))
    dark, mid = np.array(lin('#4A3426')[:3]), np.array(lin('#6B4E34')[:3])
    col = dark * (1 - tone[..., None]) + mid * tone[..., None]
    verts = np.stack([X.ravel(), Y.ravel(), Z.ravel()], 1)
    idx = np.arange(n * n).reshape(n, n)
    faces = np.stack([idx[:-1, :-1].ravel(), idx[:-1, 1:].ravel(), idx[1:, 1:].ravel(), idx[1:, :-1].ravel()], 1)
    sm = vcol_mat('soil', 0.95, 0.1)
    g = node(sm, 'ShaderNodeTexNoise'); g.inputs['Scale'].default_value = 300.0
    at = sm.node_tree.nodes['Attribute']
    ov = node(sm, 'ShaderNodeMix', data_type='RGBA', blend_type='OVERLAY'); sock(ov.inputs, 'Factor_Float').default_value = 0.4
    link(sm, at.outputs['Color'], sock(ov.inputs, 'A_Color')); link(sm, g.outputs['Color'], sock(ov.inputs, 'B_Color'))
    link(sm, sock(ov.outputs, 'Result_Color'), bsdf(sm).inputs['Base Color'])
    bump(sm, g.outputs['Fac'], 0.4, 0.004)
    o = mesh_from('soil', verts, np.concatenate([faces.reshape(-1, 4)]), np.concatenate([col.reshape(-1, 3), np.ones((n * n, 1))], 1), sm)
    # pine needles: thin flat strips, in one mesh
    Nn = int(T * T * (250 if FAST else 900))
    cx, cy = nr.uniform(0, T, Nn), nr.uniform(0, T, Nn)
    a = nr.uniform(0, np.pi, Nn); L = nr.uniform(0.07, 0.15, Nn); W = 0.0045
    z = nr.uniform(0.012, 0.03, Nn)
    ex, ey = np.cos(a) * L / 2, np.sin(a) * L / 2
    nx, ny = -np.sin(a) * W, np.cos(a) * W
    v = np.stack([np.stack([cx - ex + nx, cy - ey + ny, z], 1), np.stack([cx + ex + nx, cy + ey + ny, z], 1),
                  np.stack([cx + ex - nx, cy + ey - ny, z], 1), np.stack([cx - ex - nx, cy - ey - ny, z], 1)], 1)
    pal = np.array([lin(c)[:3] for c in ('#A0602E', '#8A5028', '#B87A3E', '#6E4426', '#C9945A')])
    pc = pal[nr.integers(0, len(pal), Nn)]
    vv, cc = [], []
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            sel = (cx + dx * T > -0.2) & (cx + dx * T < T + 0.2) & (cy + dy * T > -0.2) & (cy + dy * T < T + 0.2)
            vv.append(v[sel] + np.array([dx * T, dy * T, 0])); cc.append(pc[sel])
    v = np.concatenate(vv); pcc = np.concatenate(cc)
    fcs = (np.arange(len(v)) * 4)[:, None] + np.array([0, 1, 2, 3])
    cols = np.repeat(np.concatenate([pcc, np.ones((len(pcc), 1))], 1), 4, axis=0)
    nm = vcol_mat('needles', 0.6, 0.2)
    mesh_from('needles', v.reshape(-1, 3), fcs, cols, nm)
    # fallen leaves, twigs, pebbles and moss
    leaf_cols = ['#B5562A', '#D08A2E', '#8A4A22', '#C9A13A', '#9E6A2E']
    lmats = [mat('leaf' + c, c, 0.6, 0.2, 0.2) for c in leaf_cols]
    bits = []
    for k in range(int(T * T * (4 if FAST else 9))):
        x, y = rnd.uniform(0, T), rnd.uniform(0, T)
        bm = bmesh.new()
        L, Wd = rnd.uniform(0.07, 0.13), rnd.uniform(0.035, 0.06)
        ring = []
        for i in range(16):
            t = i / 16 * 2 * math.pi
            r = 1.0 + 0.18 * math.cos(t * 5) * (0.5 + 0.5 * math.cos(t))      # a lobed oak-ish outline
            ring.append(bm.verts.new((math.cos(t) * L / 2 * r, math.sin(t) * Wd / 2 * r, 0.004 * math.cos(2 * t))))
        bm.faces.new(ring)
        me = bpy.data.meshes.new('leaf'); bm.to_mesh(me); bm.free()
        lo = bpy.data.objects.new('leaf', me); scene.collection.objects.link(lo)
        lo.location = (x, y, 0.02 + rnd.uniform(0, 0.02)); lo.rotation_euler = (rnd.uniform(-0.2, 0.2), rnd.uniform(-0.2, 0.2), rnd.uniform(0, 6.3))
        sol = lo.modifiers.new('S', 'SOLIDIFY'); sol.thickness = 0.003
        lo.data.materials.append(lmats[k % len(lmats)]); bits.append(lo)
    twig = mat('twig', '#5A3C26', 0.8)
    for k in range(int(T * T * 1.6)):
        x, y = rnd.uniform(0, T), rnd.uniform(0, T)
        bpy.ops.mesh.primitive_cylinder_add(radius=rnd.uniform(0.007, 0.013), depth=rnd.uniform(0.15, 0.4), location=(x, y, 0.015), vertices=8)
        t = bpy.context.active_object; t.rotation_euler = (math.radians(90), 0, rnd.uniform(0, 6.3))
        finish(t, twig, smooth=True); bits.append(t)
    rock = mat('stone', '#8E8A82', 0.85); moss = mat('moss', '#5E8A3A', 0.95, 0.1, 0.5)
    mz = node(moss, 'ShaderNodeTexNoise'); mz.inputs['Scale'].default_value = 120.0; bump(moss, mz.outputs['Fac'], 0.8, 0.01)
    for k in range(int(T * T * 1.2)):
        x, y = rnd.uniform(0, T), rnd.uniform(0, T)
        bpy.ops.mesh.primitive_ico_sphere_add(radius=1, location=(x, y, 0.0), subdivisions=2)
        r = bpy.context.active_object; s = rnd.uniform(0.02, 0.05)
        r.scale = (s * rnd.uniform(1, 1.5), s, s * 0.6); r.rotation_euler = (0, 0, rnd.uniform(0, 6.3))
        finish(r, rock if k % 4 else moss, smooth=True); bits.append(r)
    for k in range(int(T * T * 0.35)):
        x, y = rnd.uniform(0, T), rnd.uniform(0, T)
        bpy.ops.mesh.primitive_uv_sphere_add(radius=1, location=(x, y, 0.0), segments=24, ring_count=12)
        mb = bpy.context.active_object; s = rnd.uniform(0.12, 0.26)
        mb.scale = (s, s * rnd.uniform(0.6, 1.0), 0.025); mb.rotation_euler = (0, 0, rnd.uniform(0, 6.3))
        finish(mb, moss, smooth=True); bits.append(mb)
    wrap(bits, T, 0.3)


# ------------------------------------------------------------------ light, camera, render
world = bpy.data.worlds.new('W'); world.use_nodes = True; scene.world = world
bg = world.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (1.0, 0.98, 0.95, 1); bg.inputs['Strength'].default_value = 0.82
sun = bpy.data.lights.new('Sun', 'SUN'); sun.energy = 0.62; sun.angle = math.radians(14); sun.color = (1.0, 0.97, 0.92)
sun_o = bpy.data.objects.new('Sun', sun); scene.collection.objects.link(sun_o)
d = Vector((-0.42, 0.5, 0.76)).normalized()
sun_o.rotation_mode = 'QUATERNION'; sun_o.rotation_quaternion = d.to_track_quat('Z', 'Y')
cam = bpy.data.cameras.new('Cam'); cam.type = 'ORTHO'; cam.clip_end = 60
cam_o = bpy.data.objects.new('Cam', cam); scene.collection.objects.link(cam_o); scene.camera = cam_o
keep = {sun_o.name, cam_o.name}

scene.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    for t in ('OPTIX', 'CUDA', 'HIP'):
        try:
            prefs.compute_device_type = t; prefs.get_devices()
            if any(dv.type == t for dv in prefs.devices):
                for dv in prefs.devices: dv.use = True
                scene.cycles.device = 'GPU'; print('gpu', t); break
        except Exception as e: print('no', t, e)
except Exception as e: print('cpu', e)
scene.cycles.samples = 24 if FAST else 160
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 6
scene.view_settings.view_transform = 'Standard'
scene.view_settings.look = 'None'
scene.render.film_transparent = False
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGB'
scene.render.image_settings.color_depth = '8'

FLOORS = [
    ('honey', 8.0, 2048, lambda T: planks(T, 12, [2.0, 2.6, 3.2, 4.0], ['#C9A57C', '#D8BC94', '#E3CBA6', '#CFAE86'], '#8E7052', '#B8946C', seed=2)),
    ('walnut', 8.0, 2048, lambda T: planks(T, 12, [1.6, 2.2, 2.8, 3.4], ['#7A3F22', '#8E4C2A', '#A05C34', '#86482A'], '#3E1E10', '#5C2E18', seed=4, nails=True, rough=0.62)),
    ('tatami', 4.0, 1024, lambda T: tatami(T)),
    ('sand', 6.0, 1536, lambda T: sand(T)),
    ('grass', 6.0, 1536, lambda T: lawn(T)),
    ('forest', 6.0, 1536, lambda T: forest(T)),
]

for name, T, res, build in FLOORS:
    if WANT and name not in WANT: continue
    clear()
    try:
        build(T)
    except Exception as e:
        import traceback; traceback.print_exc(); print('FAILED', name, e, flush=True); continue
    cam_o.location = (T / 2, T / 2, 30); cam_o.rotation_euler = (0, 0, 0)
    cam.ortho_scale = T
    r = res // 4 if FAST else res
    scene.render.resolution_x = scene.render.resolution_y = r
    scene.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)
    print('floor', name, r, 'px', T, 'units', flush=True)
print('rendered')
