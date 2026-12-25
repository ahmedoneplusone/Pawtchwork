# Blender (Cycles): the living-room props as top-down sprites for the game.
# Each prop is built at its in-game size (1 unit = 1 square), then rendered alone from straight above with a
# transparent film and a shadow-catching floor, under soft even light (a bright sky and a very soft sun straight
# overhead). Nothing in the lighting points one way, so the game can turn a sprite any way it likes and lights it
# like the floor around it. Output: out/den/<name>.png (straight alpha) and out/den/sizes.txt (name, width in units).
import bpy, bmesh, sys, os, math, random
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
work = argv[0]
TEX = os.path.join(work, 'tex')
OUT = os.path.join(work, 'out', 'den')
os.makedirs(OUT, exist_ok=True)
FAST = os.path.exists(os.path.join(work, 'fast.flag'))
ONLY = open(os.path.join(work, 'only.txt')).read().split() if os.path.exists(os.path.join(work, 'only.txt')) else None
PPU = 60 if FAST else 200          # pixels per game unit
SAMPLES = 24 if FAST else 220

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
rnd = random.Random(11)


# ------------------------------------------------------------------ materials
def lin(h):
    h = h.lstrip('#'); c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple((x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) for x in c) + (1.0,)


def setin(node, name, v):
    if name in node.inputs: node.inputs[name].default_value = v


def mat(name, color, rough=0.6, sheen=0.0, coat=0.0, spec=0.35):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = lin(color)
    b.inputs['Roughness'].default_value = rough
    setin(b, 'Sheen Weight', sheen); setin(b, 'Sheen Roughness', 0.45)
    setin(b, 'Coat Weight', coat); setin(b, 'Coat Roughness', 0.15)
    setin(b, 'Specular IOR Level', spec)
    return m


def bsdf(m): return m.node_tree.nodes['Principled BSDF']


def image(m, fname, coord='UV', scale=(1, 1, 1), noncolor=False):
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); im = nt.nodes.new('ShaderNodeTexImage')
    img = bpy.data.images.load(os.path.join(TEX, fname), check_existing=True)
    if noncolor: img.colorspace_settings.name = 'Non-Color'
    im.image = img; im.extension = 'REPEAT'; im.interpolation = 'Cubic'
    mp.inputs['Scale'].default_value = scale
    nt.links.new(tc.outputs[coord], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], im.inputs['Vector'])
    return im


def bump(m, height, strength, dist=0.01):
    nt = m.node_tree
    bn = nt.nodes.new('ShaderNodeBump'); bn.inputs['Strength'].default_value = strength
    setin(bn, 'Distance', dist)
    nt.links.new(height, bn.inputs['Height']); nt.links.new(bn.outputs['Normal'], bsdf(m).inputs['Normal'])


def noise(m, scale, detail=6.0, coord='Object'):
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord'); nz = nt.nodes.new('ShaderNodeTexNoise')
    nz.inputs['Scale'].default_value = scale; nz.inputs['Detail'].default_value = detail
    nt.links.new(tc.outputs[coord], nz.inputs['Vector'])
    return nz


def sock(coll, ident):
    for x in coll:
        if x.identifier == ident: return x
    raise KeyError(ident)


def tint_by(m, fac, c1, c2):
    """Base colour mixes c1 -> c2 by fac. Returns (node, socket A, socket B)."""
    nt = m.node_tree
    mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'
    a, b = sock(mx.inputs, 'A_Color'), sock(mx.inputs, 'B_Color')
    a.default_value = lin(c1); b.default_value = lin(c2)
    nt.links.new(fac, sock(mx.inputs, 'Factor_Float')); nt.links.new(sock(mx.outputs, 'Result_Color'), bsdf(m).inputs['Base Color'])
    return mx, a, b


def fabric(name, color, sheen=0.7, rough=0.85, grain=0.08, scale=220.0):
    m = mat(name, color, rough, sheen)
    nz = noise(m, scale, 8.0)
    bump(m, nz.outputs['Fac'], grain, 0.004)
    return m


def knit(name, color, dark, scale=(9, 9, 9)):
    m = mat(name, color, 0.92, 0.9)
    im = image(m, 'knit_h.png', 'Object', scale, noncolor=True)
    tint_by(m, im.outputs['Color'], dark, color)
    bump(m, im.outputs['Color'], 0.55, 0.02)
    return m


def wood(name, color, dark, scale=0.33):
    m = mat(name, color, 0.42, 0.0, 0.25)
    im = image(m, 'oak1k.png', 'Object', (scale, scale, scale))
    hsv = m.node_tree.nodes.new('ShaderNodeHueSaturation')
    m.node_tree.links.new(im.outputs['Color'], hsv.inputs['Color'])
    m.node_tree.links.new(hsv.outputs['Color'], bsdf(m).inputs['Base Color'])
    hsv.inputs['Value'].default_value = 0.95
    nz = noise(m, 60.0, 4.0)
    bump(m, nz.outputs['Fac'], 0.03, 0.002)
    return m


# ------------------------------------------------------------------ meshes
def finish(o, m=None, bev=0.0, seg=4, angle=35.0, sub=0, smooth=True):
    if bev > 0:
        bv = o.modifiers.new('Bevel', 'BEVEL'); bv.width = bev; bv.segments = seg
        bv.limit_method = 'ANGLE'; bv.angle_limit = math.radians(angle)
        try: bv.harden_normals = True
        except Exception: pass
    if sub > 0:
        sm = o.modifiers.new('Sub', 'SUBSURF'); sm.levels = sub; sm.render_levels = sub
    if smooth:
        try: o.data.shade_smooth()
        except Exception:
            for p in o.data.polygons: p.use_smooth = True
    if m is not None: o.data.materials.append(m)
    return o


def box(size, loc, m, rot=(0, 0, 0), bev=0.03, seg=5, sub=0):
    bpy.ops.mesh.primitive_cube_add(location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.active_object
    o.scale = (size[0] / 2, size[1] / 2, size[2] / 2)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, m, bev, seg, sub=sub)


def cyl(r, h, loc, m, rot=(0, 0, 0), bev=0.02, seg=4, verts=64, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, vertices=verts, location=loc, rotation=[math.radians(a) for a in rot])
    else:
        bpy.ops.mesh.primitive_cone_add(radius1=r, radius2=r2, depth=h, vertices=verts, location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.active_object
    return finish(o, m, bev, seg)


def ball(r, loc, m, scale=(1, 1, 1), rot=(0, 0, 0), segs=48):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=loc, segments=segs, ring_count=segs // 2, rotation=[math.radians(a) for a in rot])
    o = bpy.context.active_object; o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, m)


def torus(R, r, loc, m, scale=(1, 1, 1), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=72, minor_segments=24, location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.active_object; o.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(o, m)


def tube(points, radius, m, res=12):
    cu = bpy.data.curves.new('tube', 'CURVE'); cu.dimensions = '3D'
    cu.bevel_depth = radius; cu.bevel_resolution = 4; cu.use_fill_caps = True; cu.resolution_u = res
    sp = cu.splines.new('BEZIER'); sp.bezier_points.add(len(points) - 1)
    for p, c in zip(sp.bezier_points, points):
        p.co = c; p.handle_left_type = p.handle_right_type = 'AUTO'
    o = bpy.data.objects.new('tube', cu); scene.collection.objects.link(o)
    cu.materials.append(m)
    return o


def leaf_mesh(length, width, lift, droop, fold, m):
    """A curved leaf card (UV 0..1 over the leaf picture), tip along +y."""
    bm = bmesh.new(); uv = bm.loops.layers.uv.new()
    nx, ny = 6, 14
    grid = []
    for j in range(ny + 1):
        t = j / ny; y = t * length
        z = lift * math.sin(math.pi * t * 0.75) - droop * t * t
        row = []
        for i in range(nx + 1):
            u = i / nx; x = (u - 0.5) * width
            row.append((bm.verts.new((x, y, z + fold * abs(u - 0.5) * 2 * width * 0.5)), (u, t)))
        grid.append(row)
    for j in range(ny):
        for i in range(nx):
            vs = [grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]]
            f = bm.faces.new([v for v, _ in vs])
            for l, (_, c) in zip(f.loops, vs): l[uv].uv = c
    me = bpy.data.meshes.new('leaf'); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('leaf', me); scene.collection.objects.link(o)
    me.materials.append(m)
    try: me.shade_smooth()
    except Exception:
        for p in me.polygons: p.use_smooth = True
    sol = o.modifiers.new('Solid', 'SOLIDIFY'); sol.thickness = 0.012; sol.offset = 0
    return o


def aim(o, pos, yaw, pitch=0.0):
    o.location = pos
    o.rotation_euler = (math.radians(pitch), 0, math.radians(yaw))


# ------------------------------------------------------------------ the props (built round the origin, facing -y)
def armchair():
    velvet = fabric('velvet', '#C2573E', 0.9, 0.8, 0.07, 90.0)
    velvet2 = fabric('velvet2', '#CD6248', 0.9, 0.78, 0.07, 90.0)
    legs = mat('legwood', '#8A5A3A', 0.5)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(0.045, 0.14, (sx * 0.62, sy * 0.5, 0.07), legs, r2=0.03, bev=0.0)
    box((1.6, 1.36, 0.4), (0, -0.02, 0.34), velvet, bev=0.12, seg=6)                 # base
    box((1.6, 0.36, 1.0), (0, 0.56, 0.78), velvet, rot=(-10, 0, 0), bev=0.15, seg=7)   # back
    for sx in (-1, 1):
        box((0.32, 1.36, 0.66), (sx * 0.79, -0.02, 0.62), velvet, bev=0.15, seg=7)   # arms
    box((1.0, 1.0, 0.2), (0, -0.14, 0.62), velvet2, bev=0.09, seg=6)                  # seat cushion
    # a mustard pillow leaning on the back, and a cream knit throw over the right arm
    p = box((0.6, 0.2, 0.5), (-0.2, 0.3, 0.88), mat('pillow', '#E2B24A', 0.8, 0.6), rot=(-22, 0, 12), bev=0.0, sub=2)
    throw = knit('throw', '#F2E6D4', '#D2BFA4', (2.6, 2.6, 2.6))
    box((0.42, 0.98, 0.05), (0.8, -0.06, 0.97), throw, rot=(0, 0, -6), bev=0.02)
    box((0.05, 0.9, 0.5), (1.0, -0.08, 0.72), throw, rot=(0, 4, -6), bev=0.02)


def books(n=3, scale=1.0):
    cols = ['#3E8A87', '#E07A5F', '#F2CC8F', '#81B29A', '#6D5A8C']
    page = mat('pages', '#FBF4E6', 0.75)
    z = 0.0
    sizes = [(0.62, 0.46, 0.075), (0.56, 0.42, 0.062), (0.5, 0.38, 0.08), (0.44, 0.33, 0.06)]
    for i in range(n):
        w, d, h = [v * scale for v in sizes[i]]
        rz = rnd.uniform(-14, 14)
        c = mat('book%d' % i, cols[(i + n) % len(cols)], 0.55, 0.0, 0.1)
        box((w, d, h), (rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.03), z + h / 2), c, rot=(0, 0, rz), bev=0.012, seg=3)
        box((w - 0.03, d - 0.035, h - 0.016), (0.012, 0.0, z + h / 2), page, rot=(0, 0, rz), bev=0.004, seg=2)
        z += h


def rosette(cx, cy, z0, radius, colA, colTip, rings=(5, 8, 11), name='rosette'):
    m = mat(name, colA, 0.45, 0.0, 0.2)
    g = m.node_tree.nodes.new('ShaderNodeTexGradient'); g.gradient_type = 'SPHERICAL'
    tc = m.node_tree.nodes.new('ShaderNodeTexCoord'); mp = m.node_tree.nodes.new('ShaderNodeMapping')
    mp.inputs['Location'].default_value = (-cx, -cy, -z0); mp.inputs['Scale'].default_value = (1 / radius, 1 / radius, 1 / radius)
    m.node_tree.links.new(tc.outputs['Object'], mp.inputs['Vector']); m.node_tree.links.new(mp.outputs['Vector'], g.inputs['Vector'])
    ramp = m.node_tree.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = lin(colTip); ramp.color_ramp.elements[0].position = 0.05
    ramp.color_ramp.elements[1].color = lin(colA); ramp.color_ramp.elements[1].position = 0.32
    e = ramp.color_ramp.elements.new(0.9); e.color = lin('#D7EBC9')
    m.node_tree.links.new(g.outputs['Fac'], ramp.inputs['Fac']); m.node_tree.links.new(ramp.outputs['Color'], bsdf(m).inputs['Base Color'])
    for k, n in enumerate(rings):
        rr = radius * (0.3 + 0.35 * k)
        ln = radius * (0.38 + 0.12 * k)
        for i in range(n):
            a = (i + 0.5 * k) / n * 2 * math.pi
            px, py = cx + math.cos(a) * rr * 0.55, cy + math.sin(a) * rr * 0.55
            lf = ball(1.0, (px, py, z0 + 0.06 - 0.025 * k), m, scale=(ln * 0.32, ln * 0.62, ln * 0.2))
            lf.rotation_euler = (math.radians(50 - 15 * k), 0, a - math.pi / 2)


def pot(r, h, color, rim=True, name='pot', soil=True):
    m = mat(name, color, 0.55, 0.0, 0.15)
    cyl(r * 0.82, h, (0, 0, h / 2), m, r2=r, bev=0.02)
    if rim: torus(r * 0.98, r * 0.09, (0, 0, h), m, scale=(1, 1, 1.2))
    if soil: cyl(r * 0.9, 0.02, (0, 0, h - 0.03), mat(name + 'soil', '#4A3426', 0.95), bev=0.0)
    return m


def succulent():
    pot(0.2, 0.22, '#C8734F', name='terracotta')
    rosette(0, 0, 0.22, 0.22, '#8DB89E', '#D98AA0')


def cactus():
    pot(0.19, 0.2, '#F1ECE4', name='whitepot')
    m = mat('cactus', '#5E9E6A', 0.5, 0.0, 0.1)
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord')
    # ribs: stripes going round the ball (angle around z)
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], sep.inputs['Vector'])
    at = nt.nodes.new('ShaderNodeMath'); at.operation = 'ARCTAN2'
    nt.links.new(sep.outputs['Y'], at.inputs[0]); nt.links.new(sep.outputs['X'], at.inputs[1])
    mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = 6.0
    nt.links.new(at.outputs[0], mul.inputs[0])
    sn = nt.nodes.new('ShaderNodeMath'); sn.operation = 'COSINE'; nt.links.new(mul.outputs[0], sn.inputs[0])
    bump(m, sn.outputs[0], 0.5, 0.03)
    ball(0.17, (0, 0, 0.32), m, scale=(1, 1, 0.92))
    # a pink flower on top
    pet = mat('petal', '#F48FB1', 0.5, 0.3)
    for i in range(6):
        a = i / 6 * 2 * math.pi
        p = ball(1.0, (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.49), pet, scale=(0.05, 0.028, 0.012))
        p.rotation_euler = (0, math.radians(-12), a)
    ball(0.025, (0, 0, 0.5), mat('pollen', '#F7C948', 0.6))


def yarn_mat(name, color):
    m = mat(name, color, 0.9, 0.6)
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord')
    w1 = nt.nodes.new('ShaderNodeTexWave'); w1.inputs['Scale'].default_value = 7.0; w1.inputs['Distortion'].default_value = 4.0
    w1.inputs['Detail'].default_value = 2.0
    nt.links.new(tc.outputs['Object'], w1.inputs['Vector'])
    bump(m, w1.outputs['Fac'], 0.45, 0.01)
    _, a, _ = tint_by(m, w1.outputs['Fac'], color, color)
    c = lin(color); a.default_value = (c[0] * 0.72, c[1] * 0.72, c[2] * 0.72, 1)
    return m


def needles(at, ang, length=0.62):
    w = mat('needle', '#C99A62', 0.45, 0.0, 0.3)
    for k, d in enumerate((ang, ang + 34)):
        a = math.radians(d)
        dx, dy = math.cos(a) * length / 2, math.sin(a) * length / 2
        o = cyl(0.014, length, (at[0], at[1], at[2] + 0.02 * k), w, bev=0.0, verts=16)
        o.rotation_euler = (math.radians(90), 0, a + math.pi / 2)
        o.rotation_euler = (0, math.radians(90 - 8), a)
        ball(0.03, (at[0] + dx * 1.0, at[1] + dy * 1.0, at[2] + 0.04 + 0.02 * k), mat('knob', '#E07A5F', 0.4, 0.0, 0.3))


def knit_basket():
    wick = mat('wicker', '#C79A62', 0.8)
    im = image(wick, 'wicker.png', 'UV', (5, 2, 1))
    bsdf(wick).inputs['Base Color'].default_value = (1, 1, 1, 1)
    wick.node_tree.links.new(im.outputs['Color'], bsdf(wick).inputs['Base Color'])
    bump(wick, im.outputs['Color'], 0.5, 0.02)
    cyl(0.34, 0.42, (0, 0, 0.21), wick, r2=0.4, bev=0.02)
    torus(0.4, 0.04, (0, 0, 0.42), wick)
    cyl(0.37, 0.02, (0, 0, 0.3), mat('basketin', '#7A5534', 0.9), bev=0.0)
    for (x, y, c, r) in [(-0.13, 0.08, '#E86A8E', 0.15), (0.14, 0.1, '#6FB1E0', 0.14), (0.0, -0.15, '#F2C14E', 0.15)]:
        ball(r, (x, y, 0.38), yarn_mat('yarn' + c, c))
    needles((0.05, 0.05, 0.5), 20)


def monstera():
    m = mat('mpot', '#EFE8DD', 0.6, 0.0, 0.1)
    cyl(0.32, 0.52, (0, 0, 0.26), m, r2=0.38, bev=0.03)
    torus(0.375, 0.035, (0, 0, 0.52), m)
    cyl(0.35, 0.02, (0, 0, 0.5), mat('msoil', '#4A3426', 0.95), bev=0.0)
    leafm = mat('monstera', '#2E7D4F', 0.42, 0.0, 0.25)
    im = image(leafm, 'leaf.png', 'UV', (1, 1, 1))
    im.extension = 'CLIP'
    leafm.node_tree.links.new(im.outputs['Color'], bsdf(leafm).inputs['Base Color'])
    leafm.node_tree.links.new(im.outputs['Alpha'], bsdf(leafm).inputs['Alpha'])
    stem = mat('stem', '#4E8F55', 0.5)
    leaves = [(10, 1.05, 0.6), (62, 0.92, 0.55), (118, 1.0, 0.62), (170, 0.86, 0.5), (215, 1.02, 0.58),
              (262, 0.9, 0.54), (310, 1.08, 0.64), (350, 0.8, 0.45), (85, 0.72, 0.3), (240, 0.7, 0.32)]
    for k, (deg, ln, reach) in enumerate(leaves):
        a = math.radians(deg)
        base = Vector((math.cos(a) * reach, math.sin(a) * reach, 0.7 + 0.18 * (k % 3) / 2))
        mid = Vector((math.cos(a) * reach * 0.5, math.sin(a) * reach * 0.5, 0.9 + 0.1 * (k % 2)))
        tube([Vector((0, 0, 0.48)), mid, base], 0.022, stem)
        lf = leaf_mesh(ln, ln * 0.92, 0.12, 0.22, 0.05, leafm)
        lf.location = base + Vector((0, 0, 0.02))
        lf.rotation_euler = (math.radians(-6), 0, a - math.pi / 2 + math.radians(rnd.uniform(-10, 10)))


def catbed():
    plush = fabric('bedplush', '#E5A3B0', 0.95, 0.9, 0.12, 300.0)
    torus(0.6, 0.2, (0, 0, 0.17), plush, scale=(1, 1, 0.85))
    fleece = fabric('fleece', '#F6EEE6', 1.0, 0.95, 0.15, 260.0)
    cyl(0.56, 0.1, (0, 0, 0.07), fleece, bev=0.045, seg=6)
    # a little heart cushion inside
    ball(1.0, (0.12, 0.14, 0.15), mat('heart', '#F48FB1', 0.85, 0.6), scale=(0.13, 0.11, 0.05))


def pouf():
    m = knit('pouf', '#E8B44C', '#B9822A', (2.3, 2.3, 2.3))
    cyl(0.46, 0.42, (0, 0, 0.21), m, bev=0.17, seg=8, verts=64)
    ball(0.05, (0, 0, 0.43), mat('button', '#C78A2A', 0.5, 0.3))


def yarnball():
    ball(0.24, (0, 0, 0.23), yarn_mat('yarnpink', '#E86A8E'))
    needles((0.0, 0.02, 0.38), 30, 0.7)
    tube([Vector((0.1, -0.2, 0.06)), Vector((0.22, -0.32, 0.015)), Vector((0.08, -0.42, 0.012)), Vector((-0.12, -0.36, 0.012)),
          Vector((-0.2, -0.26, 0.012))], 0.014, mat('strand', '#E86A8E', 0.9, 0.6))


def mouse():
    felt = fabric('felt', '#B7B0C2', 0.8, 0.95, 0.1, 400.0)
    ball(1.0, (0, 0.02, 0.07), felt, scale=(0.1, 0.17, 0.075))
    ball(1.0, (0, 0.17, 0.06), felt, scale=(0.055, 0.08, 0.05))
    pink = mat('mpink', '#F3A7B8', 0.7, 0.5)
    for s in (-1, 1):
        e = ball(1.0, (s * 0.065, 0.12, 0.13), felt, scale=(0.045, 0.012, 0.045))
        e.rotation_euler = (math.radians(70), 0, math.radians(s * 20))
        e2 = ball(1.0, (s * 0.065, 0.118, 0.13), pink, scale=(0.03, 0.01, 0.032))
        e2.rotation_euler = (math.radians(70), 0, math.radians(s * 20))
        ball(0.012, (s * 0.03, 0.2, 0.09), mat('eye', '#2B2B2B', 0.3))
    ball(0.016, (0, 0.245, 0.065), pink)
    tube([Vector((0, -0.14, 0.04)), Vector((0.06, -0.26, 0.012)), Vector((-0.02, -0.36, 0.01)), Vector((0.06, -0.44, 0.01))], 0.012, pink)


def slipper():
    sole = mat('sole', '#EFE3D3', 0.8, 0.3)
    s = cyl(1.0, 0.05, (0, 0, 0.025), sole, bev=0.02)
    s.scale = (0.17, 0.33, 1); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    fluff = fabric('fluff', '#F4B6C2', 1.0, 0.95, 0.2, 160.0)
    ball(1.0, (0, 0.1, 0.07), fluff, scale=(0.17, 0.23, 0.12))
    ball(1.0, (0, -0.2, 0.06), mat('inner', '#F8EDE3', 0.9, 0.5), scale=(0.11, 0.1, 0.02))
    ball(0.06, (0, 0.06, 0.19), mat('pom', '#FFFFFF', 0.95, 0.9))


def sidetable():
    w = wood('table', '#E3CDAF', '#B99A74')
    cyl(0.55, 0.05, (0, 0, 0.6), w, bev=0.018, verts=96)
    for k in range(3):
        a = math.radians(90 + k * 120)
        o = cyl(0.035, 0.6, (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.3), w, r2=0.025, bev=0.0)
        o.rotation_euler = (math.radians(-6) * math.sin(a), math.radians(6) * math.cos(a), 0)
    # two books, a mug of tea, a tiny potted succulent
    page = mat('tpages', '#FBF4E6', 0.75)
    for i, (c, rz, dz) in enumerate([('#81B29A', 14, 0.0), ('#E07A5F', -8, 0.055)]):
        box((0.42 - i * 0.04, 0.3 - i * 0.03, 0.055), (-0.14, -0.1, 0.65 + dz + 0.0275), mat('tb%d' % i, c, 0.55), rot=(0, 0, rz), bev=0.01, seg=3)
        box((0.39 - i * 0.04, 0.27 - i * 0.03, 0.045), (-0.13, -0.1, 0.65 + dz + 0.0275), page, rot=(0, 0, rz), bev=0.004, seg=2)
    mug = mat('mug', '#F2A7A0', 0.3, 0.0, 0.4)
    cyl(0.08, 0.12, (0.2, 0.12, 0.71), mug, bev=0.01, verts=40)
    torus(0.045, 0.014, (0.29, 0.12, 0.72), mug, rot=(90, 0, 0))
    cyl(0.068, 0.006, (0.2, 0.12, 0.765), mat('tea', '#7A4B2E', 0.15, 0.0, 0.6), bev=0.0, verts=40)
    pm = mat('tpot', '#5FA8A0', 0.5, 0.0, 0.2)
    cyl(0.07, 0.08, (0.16, -0.22, 0.69), pm, bev=0.01, verts=32)
    rosette(0.16, -0.22, 0.73, 0.085, '#8DB89E', '#D98AA0', rings=(4, 6), name='trosette')


PROPS = [
    ('armchair', armchair), ('sidetable', sidetable), ('succulent', succulent), ('cactus', cactus),
    ('knitbasket', knit_basket), ('monstera', monstera), ('catbed', catbed), ('pouf', pouf),
    ('yarn', yarnball), ('mouse', mouse), ('slipper', slipper), ('books', lambda: books(3)), ('books4', lambda: books(4)),
]


# ------------------------------------------------------------------ studio: soft even light, shadow-catching floor
world = bpy.data.worlds.new('W'); world.use_nodes = True; scene.world = world
bg = world.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (1.0, 0.97, 0.93, 1); bg.inputs['Strength'].default_value = 0.55
sun = bpy.data.lights.new('Sun', 'SUN'); sun.energy = 1.45; sun.angle = math.radians(40); sun.color = (1.0, 0.98, 0.95)
sun_o = bpy.data.objects.new('Sun', sun); scene.collection.objects.link(sun_o); sun_o.rotation_euler = (0, 0, 0)
bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
floor = bpy.context.active_object; floor.name = 'Floor'
floor.data.materials.append(mat('floorbounce', '#D2B48C', 0.6))
floor.is_shadow_catcher = True
cam = bpy.data.cameras.new('Cam'); cam.type = 'ORTHO'
cam_o = bpy.data.objects.new('Cam', cam); scene.collection.objects.link(cam_o); scene.camera = cam_o
cam_o.location = (0, 0, 12); cam_o.rotation_euler = (0, 0, 0)
cam.clip_end = 40

scene.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    for t in ('OPTIX', 'CUDA', 'HIP'):
        try:
            prefs.compute_device_type = t; prefs.get_devices()
            if any(d.type == t for d in prefs.devices):
                for d in prefs.devices: d.use = True
                scene.cycles.device = 'GPU'; print('gpu', t); break
        except Exception as e: print('no', t, e)
except Exception as e: print('cpu', e)
scene.cycles.samples = SAMPLES
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 8
scene.render.film_transparent = True
scene.view_settings.view_transform = 'Standard'
scene.view_settings.look = 'None'
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.render.image_settings.color_depth = '8'
keep = {floor.name, cam_o.name, sun_o.name}

sizes = []
for name, build in PROPS:
    if ONLY and name not in ONLY: continue
    for o in list(scene.objects):
        if o.name not in keep: bpy.data.objects.remove(o, do_unlink=True)
    build()
    dg = bpy.context.evaluated_depsgraph_get()
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    for o in scene.objects:
        if o.name in keep or o.type not in ('MESH', 'CURVE'): continue
        oe = o.evaluated_get(dg)
        me = oe.to_mesh()
        mw = oe.matrix_world
        for v in me.vertices:
            w = mw @ v.co
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z))); hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
        oe.to_mesh_clear()
    half = max(abs(lo.x), abs(hi.x), abs(lo.y), abs(hi.y)) + 0.18 + 0.22 * min(hi.z, 1.5)
    res = int(math.ceil(2 * half * PPU / 4.0)) * 4
    cam.ortho_scale = res / PPU
    scene.render.resolution_x = scene.render.resolution_y = res
    scene.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)
    sizes.append('%s %.4f' % (name, res / PPU))
    print('prop', name, res, 'px', '%.2f units' % (res / PPU), flush=True)

with open(os.path.join(OUT, 'sizes.txt'), 'a' if ONLY else 'w') as f:
    f.write('\n'.join(sizes) + '\n')
print('rendered')
