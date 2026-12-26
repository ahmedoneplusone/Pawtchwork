# Blender (Cycles): the props of every place as top-down sprites for the game.
# Each prop is built at its in-game size (1 unit = 1 square), then rendered alone from straight above with a
# transparent film and a shadow-catching floor, under soft even light (a bright sky and a very soft sun straight
# overhead). Nothing in the lighting points one way, so the game can turn a sprite any way it likes and lights it
# like the floor around it. Output: out/<place>/<name>.png (straight alpha) and out/<place>/sizes.txt (name, width in units).
# place.txt (optional) lists the places to render; only.txt (optional) limits the props by name.
import bpy, bmesh, sys, os, math, random
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
work = argv[0]
TEX = os.path.join(work, 'tex')
FAST = os.path.exists(os.path.join(work, 'fast.flag'))
PLACES_WANTED = open(os.path.join(work, 'place.txt')).read().split() if os.path.exists(os.path.join(work, 'place.txt')) else None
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


def yarnball(color='#E86A8E', name='pink'):
    ball(0.24, (0, 0, 0.23), yarn_mat('yarn' + name, color))
    needles((0.0, 0.02, 0.38), 30, 0.7)
    tube([Vector((0.1, -0.2, 0.06)), Vector((0.22, -0.32, 0.015)), Vector((0.08, -0.42, 0.012)), Vector((-0.12, -0.36, 0.012)),
          Vector((-0.2, -0.26, 0.012))], 0.014, mat('strand' + name, color, 0.9, 0.6))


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




# ================================================================== more helpers
def slab(outline, h, m, z0=0.0, bev=0.0, seg=3):
    """A flat piece cut from a 2D outline (counter-clockwise from above), h thick, its underside at z0."""
    n = len(outline)
    area = sum(outline[i][0] * outline[(i + 1) % n][1] - outline[(i + 1) % n][0] * outline[i][1] for i in range(n))
    if area < 0: outline = list(reversed(outline))
    bm = bmesh.new()
    top = [bm.verts.new((x, y, z0 + h)) for x, y in outline]
    bot = [bm.verts.new((x, y, z0)) for x, y in outline]
    bm.faces.new(top)
    bm.faces.new(list(reversed(bot)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([bot[i], bot[j], top[j], top[i]])
    me = bpy.data.meshes.new('slab'); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('slab', me); scene.collection.objects.link(o)
    return finish(o, m, bev, seg, smooth=False)


def cup(r_bot, r_top, h, loc, m, wall=0.015):
    """An open-topped pot or mug: a cone without its lids, given a wall thickness, and a bottom."""
    bpy.ops.mesh.primitive_cone_add(radius1=r_bot, radius2=r_top, depth=h, vertices=48,
                                    location=(loc[0], loc[1], loc[2] + h / 2), end_fill_type='NOTHING')
    o = bpy.context.active_object
    sol = o.modifiers.new('Wall', 'SOLIDIFY'); sol.thickness = wall; sol.offset = -1
    finish(o, m)
    cyl(r_bot * 0.98, wall, (loc[0], loc[1], loc[2] + wall / 2), m, bev=0.0, verts=48)
    return o


def sector(r, half_deg, steps=14, r_in=0.0):
    """Outline of a pie slice (apex at the origin, pointing +y), counter-clockwise."""
    pts = []
    for i in range(steps + 1):
        a = math.radians(-half_deg + 2 * half_deg * i / steps)
        pts.append((math.sin(a) * r, math.cos(a) * r))
    if r_in > 0:
        for i in range(steps, -1, -1):
            a = math.radians(-half_deg + 2 * half_deg * i / steps)
            pts.append((math.sin(a) * r_in, math.cos(a) * r_in))
    else:
        pts.append((0.0, 0.0))
    # the arc above runs clockwise seen from above (x from - to +): reverse for counter-clockwise
    return list(reversed(pts))


def angle_ramp(m, cols, scale=1.0):
    """Base colour in equal slices round the object's z axis (a beach ball's stripes, a pie)."""
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], sep.inputs['Vector'])
    at = nt.nodes.new('ShaderNodeMath'); at.operation = 'ARCTAN2'
    nt.links.new(sep.outputs['Y'], at.inputs[0]); nt.links.new(sep.outputs['X'], at.inputs[1])
    mr = nt.nodes.new('ShaderNodeMapRange')
    mr.inputs['From Min'].default_value = -math.pi; mr.inputs['From Max'].default_value = math.pi
    nt.links.new(at.outputs[0], mr.inputs['Value'])
    ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.interpolation = 'CONSTANT'
    els = ramp.color_ramp.elements
    els[0].position = 0.0; els[0].color = lin(cols[0])
    els[1].position = 1.0 / len(cols); els[1].color = lin(cols[1])
    for i in range(2, len(cols)):
        e = els.new(i / len(cols)); e.color = lin(cols[i])
    nt.links.new(mr.outputs['Result'], ramp.inputs['Fac']); nt.links.new(ramp.outputs['Color'], bsdf(m).inputs['Base Color'])


def radial_ramp(m, stops, radius):
    """Base colour by distance from the object's origin in x/y (watermelon flesh, rind; tree rings)."""
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], sep.inputs['Vector'])
    comb = nt.nodes.new('ShaderNodeCombineXYZ')
    nt.links.new(sep.outputs['X'], comb.inputs['X']); nt.links.new(sep.outputs['Y'], comb.inputs['Y'])
    ln = nt.nodes.new('ShaderNodeVectorMath'); ln.operation = 'LENGTH'
    nt.links.new(comb.outputs['Vector'], ln.inputs[0])
    dv = nt.nodes.new('ShaderNodeMath'); dv.operation = 'DIVIDE'; dv.inputs[1].default_value = radius
    nt.links.new(ln.outputs['Value'], dv.inputs[0])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    els = ramp.color_ramp.elements
    els[0].position = stops[0][0]; els[0].color = lin(stops[0][1])
    els[1].position = stops[1][0]; els[1].color = lin(stops[1][1])
    for p, c in stops[2:]:
        e = els.new(p); e.color = lin(c)
    nt.links.new(dv.outputs[0], ramp.inputs['Fac']); nt.links.new(ramp.outputs['Color'], bsdf(m).inputs['Base Color'])
    return ramp


def stripes(m, c1, c2, freq, axis='X'):
    """Bold stripes across the object's x (or y) axis: deck-chair canvas, sleeping bag, tent."""
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(tc.outputs['Object'], sep.inputs['Vector'])
    mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'; mul.inputs[1].default_value = freq
    nt.links.new(sep.outputs[axis], mul.inputs[0])
    sn = nt.nodes.new('ShaderNodeMath'); sn.operation = 'SINE'; nt.links.new(mul.outputs[0], sn.inputs[0])
    gt = nt.nodes.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; gt.inputs[1].default_value = 0.0
    nt.links.new(sn.outputs[0], gt.inputs[0])
    tint_by(m, gt.outputs[0], c1, c2)


def checks(m, c1, c2, scale):
    nt = m.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord'); ck = nt.nodes.new('ShaderNodeTexChecker')
    ck.inputs['Color1'].default_value = lin(c1); ck.inputs['Color2'].default_value = lin(c2); ck.inputs['Scale'].default_value = scale
    nt.links.new(tc.outputs['Object'], ck.inputs['Vector']); nt.links.new(ck.outputs['Color'], bsdf(m).inputs['Base Color'])


def rough_mat(name, color, dark, scale=30.0, bumpy=0.5, rough=0.85):
    """Bark, sand, stone: colour mottled between dark and color, with a matching bump."""
    m = mat(name, color, rough)
    nz = noise(m, scale, 8.0)
    tint_by(m, nz.outputs['Fac'], dark, color)
    bump(m, nz.outputs['Fac'], bumpy, 0.02)
    return m


def leafy(name, color, dark):
    m = mat(name, color, 0.6, 0.15)
    nz = noise(m, 22.0, 10.0)
    tint_by(m, nz.outputs['Fac'], dark, color)
    bump(m, nz.outputs['Fac'], 0.9, 0.03)
    return m


def flat_leaf(pos, length, width, angle_deg, tilt_deg, m, thick=0.008):
    """A small simple leaf or petal: a flattened ellipsoid pointing along angle (degrees from +x), tipped up."""
    a = math.radians(angle_deg)
    c = (pos[0] + math.cos(a) * length * 0.5, pos[1] + math.sin(a) * length * 0.5, pos[2])
    o = ball(1.0, c, m, scale=(width * 0.5, length * 0.5, thick), segs=24)
    o.rotation_euler = (math.radians(tilt_deg), 0, a - math.pi / 2)
    return o


def displaced_ball(r, loc, m, scale=(1, 1, 1), strength=0.12, size=0.6, seed=0):
    """A lumpy ball (rock, bush): a sphere pushed in and out by a cloud texture."""
    o = ball(r, loc, m, scale)
    tx = bpy.data.textures.new('lumps%d' % seed, 'CLOUDS'); tx.noise_scale = size
    d = o.modifiers.new('Lumps', 'DISPLACE'); d.texture = tx; d.strength = strength; d.mid_level = 0.5
    d.texture_coords = 'LOCAL'
    return o


# ================================================================== bedroom
def nightstand():
    body = mat('nightpaint', '#F1E6D6', 0.5, 0.0, 0.15)
    top = wood('nighttop', '#D9BE98', '#B99A74', 0.5)
    box((0.76, 0.62, 0.56), (0, 0, 0.28), body, bev=0.03)
    box((0.8, 0.66, 0.05), (0, 0, 0.585), top, bev=0.015)
    base = mat('lampbase', '#7FB8B0', 0.35, 0.0, 0.3)
    cyl(0.08, 0.04, (-0.17, 0.1, 0.63), base, bev=0.01)
    cyl(0.022, 0.24, (-0.17, 0.1, 0.77), base, bev=0.0, verts=16)
    shade = fabric('lampshade', '#F7E7C4', 0.3, 0.8, 0.04, 120.0)
    cyl(0.17, 0.16, (-0.17, 0.1, 0.92), shade, r2=0.11, bev=0.01, verts=48)
    box((0.3, 0.22, 0.04), (0.17, -0.13, 0.63), mat('nbook', '#81B29A', 0.55), rot=(0, 0, -12), bev=0.01, seg=3)
    box((0.28, 0.2, 0.03), (0.175, -0.13, 0.632), mat('npages', '#FBF4E6', 0.75), rot=(0, 0, -12), bev=0.005, seg=2)
    cup(0.05, 0.055, 0.11, (0.2, 0.17, 0.61), mat('ncup', '#F2A7A0', 0.3, 0.0, 0.4))


def teddy():
    fur = fabric('teddyfur', '#B9875A', 1.0, 0.95, 0.18, 150.0)
    light = fabric('teddylight', '#E8CBA6', 0.9, 0.95, 0.12, 150.0)
    dark = mat('teddydark', '#2B211C', 0.25, 0.0, 0.5)
    ball(1.0, (0, -0.08, 0.17), fur, scale=(0.27, 0.32, 0.17))
    ball(1.0, (0, -0.11, 0.28), light, scale=(0.15, 0.18, 0.07))
    ball(1.0, (0, 0.31, 0.17), fur, scale=(0.23, 0.21, 0.16))
    ball(1.0, (0, 0.25, 0.29), light, scale=(0.09, 0.075, 0.05))
    ball(0.032, (0, 0.28, 0.335), dark)
    for s in (-1, 1):
        ball(0.022, (s * 0.085, 0.36, 0.295), dark)
        ball(1.0, (s * 0.17, 0.45, 0.17), fur, scale=(0.08, 0.07, 0.05))
        ball(1.0, (s * 0.17, 0.45, 0.2), light, scale=(0.05, 0.045, 0.03))
        ball(1.0, (s * 0.28, 0.06, 0.15), fur, scale=(0.08, 0.15, 0.08), rot=(0, 0, s * 35))
        ball(1.0, (s * 0.15, -0.39, 0.12), fur, scale=(0.1, 0.14, 0.09), rot=(0, 0, s * -20))
        ball(1.0, (s * 0.17, -0.48, 0.17), light, scale=(0.065, 0.05, 0.03))
    bow = mat('teddybow', '#E86A8E', 0.6, 0.3)
    for s in (-1, 1):
        ball(1.0, (s * 0.07, 0.12, 0.3), bow, scale=(0.07, 0.04, 0.03), rot=(0, 0, s * 15))
    ball(0.03, (0, 0.12, 0.31), bow)


# ================================================================== beach
def sand_mat(name, color='#E6C38C', dark='#C9A06A'):
    return rough_mat(name, color, dark, 70.0, 0.35, 0.95)


def castle():
    s = sand_mat('castlesand')
    for (x, y) in [(-0.52, -0.42), (0.52, -0.42), (-0.52, 0.42), (0.52, 0.42)]:
        cyl(0.24, 0.56, (x, y, 0.28), s, r2=0.2, bev=0.03)
        for k in range(6):
            a = k / 6 * 2 * math.pi
            box((0.08, 0.08, 0.1), (x + math.cos(a) * 0.17, y + math.sin(a) * 0.17, 0.6), s, bev=0.015)
    for (sz, loc) in [((1.04, 0.2, 0.36), (0, -0.42, 0.18)), ((1.04, 0.2, 0.36), (0, 0.42, 0.18)),
                      ((0.2, 0.84, 0.36), (-0.52, 0, 0.18)), ((0.2, 0.84, 0.36), (0.52, 0, 0.18))]:
        box(sz, loc, s, bev=0.04)
    cyl(0.32, 0.78, (0, 0, 0.39), s, r2=0.27, bev=0.03)
    for k in range(8):
        a = k / 8 * 2 * math.pi
        box((0.08, 0.08, 0.1), (math.cos(a) * 0.24, math.sin(a) * 0.24, 0.83), s, bev=0.015)
    cyl(0.01, 0.4, (0, 0, 0.98), mat('flagpole', '#F4EEE4', 0.5), bev=0.0, verts=8)
    slab([(0.0, 0.0), (0.24, 0.07), (0.0, 0.14)], 0.01, mat('flag', '#E86A6A', 0.6), z0=1.12)
    # a few shells pressed into the walls
    for (x, y, c) in [(-0.2, -0.53, '#F7B9A8'), (0.22, -0.53, '#FFF1D6'), (-0.63, 0.1, '#F7B9A8')]:
        ball(1.0, (x, y, 0.3), mat('wallshell' + c, c, 0.5, 0.0, 0.3), scale=(0.05, 0.03, 0.04))


def beachball():
    m = mat('ballplastic', '#FFFFFF', 0.22, 0.0, 0.55)
    angle_ramp(m, ['#FFFFFF', '#FFC83D', '#FFFFFF', '#3D8BEA', '#FFFFFF', '#E8473F'])
    o = ball(0.36, (0, 0, 0.36), m)
    o.rotation_euler = (math.radians(24), math.radians(-14), math.radians(20))
    from mathutils import Euler
    cap = Euler((math.radians(24), math.radians(-14), math.radians(20))).to_matrix() @ Vector((0, 0, 0.352))
    c = ball(1.0, (cap.x, cap.y, 0.36 + cap.z), mat('ballcap', '#FFFFFF', 0.25, 0.0, 0.5), scale=(0.06, 0.06, 0.012))
    c.rotation_euler = (math.radians(24), math.radians(-14), math.radians(20))


def surfboard():
    pts = []
    for i in range(56):
        t = i / 56 * 2 * math.pi
        x = math.cos(t) * 0.3; y = math.sin(t) * 1.0
        if y > 0: x *= (1 - 0.6 * (y / 1.0) ** 2.2)
        pts.append((x, y))
    slab(pts, 0.07, mat('board', '#4FC1C8', 0.2, 0.0, 0.6), bev=0.03, seg=4)
    slab([(x * 0.22, y * 0.95) for (x, y) in pts], 0.004, mat('boardstripe', '#F28C6B', 0.25, 0.0, 0.6), z0=0.07)
    slab([(x * 0.62, y * 0.9) for (x, y) in pts], 0.002, mat('boardwax', '#FFFFFF', 0.3, 0.0, 0.5), z0=0.0735)


def deckchair():
    w = wood('chairwood', '#C98B55', '#A0683A', 0.5)
    for s in (-1, 1):
        box((0.07, 1.7, 0.07), (s * 0.42, 0, 0.42), w, rot=(14, 0, 0), bev=0.02)
    for y in (-0.76, 0.0, 0.74):
        box((0.92, 0.06, 0.06), (0, y, 0.42 + y * 0.25), w, bev=0.02)
    canvas = mat('canvas', '#FFFFFF', 0.85, 0.3)
    stripes(canvas, '#2F7FC1', '#F7F3EA', 22.0, 'X')
    box((0.78, 1.42, 0.02), (0, 0.02, 0.45), canvas, rot=(14, 0, 0), bev=0.006)
    pil = mat('chairpillow', '#F2C14E', 0.8, 0.5)
    box((0.5, 0.18, 0.1), (0, 0.6, 0.65), pil, rot=(14, 0, 0), bev=0.0, sub=2)


def crab():
    red = mat('crabred', '#E8543E', 0.4, 0.0, 0.3)
    dark = mat('crabdark', '#B83A2A', 0.5)
    ball(1.0, (0, 0, 0.11), red, scale=(0.24, 0.18, 0.1))
    for s in (-1, 1):
        tube([Vector((s * 0.06, 0.1, 0.15)), Vector((s * 0.08, 0.16, 0.26))], 0.015, red)
        ball(0.04, (s * 0.08, 0.17, 0.28), mat('crabeye', '#FFFFFF', 0.3, 0.0, 0.4))
        ball(0.022, (s * 0.08, 0.19, 0.3), mat('crabpupil', '#1A1A1A', 0.2, 0.0, 0.5))
        tube([Vector((s * 0.18, 0.08, 0.1)), Vector((s * 0.28, 0.18, 0.11)), Vector((s * 0.3, 0.27, 0.11))], 0.03, red)
        ball(1.0, (s * 0.31, 0.35, 0.12), red, scale=(0.09, 0.11, 0.06), rot=(0, 0, s * -20))
        for k in range(3):
            y = -0.04 - k * 0.07
            tube([Vector((s * 0.2, y, 0.09)), Vector((s * 0.34, y - 0.02, 0.12)), Vector((s * 0.42, y - 0.06, 0.02))], 0.018, dark)


def starfish(color, dots, name):
    m = mat('star' + name, color, 0.75, 0.2)
    nz = noise(m, 60.0, 3.0); bump(m, nz.outputs['Fac'], 0.4, 0.01)
    d = mat('stardot' + name, dots, 0.7)
    ball(1.0, (0, 0, 0.04), m, scale=(0.13, 0.13, 0.05))
    for i in range(5):
        a = math.radians(90 + i * 72)
        o = ball(1.0, (math.cos(a) * 0.17, math.sin(a) * 0.17, 0.035), m, scale=(0.065, 0.2, 0.04))
        o.rotation_euler = (0, 0, a - math.pi / 2)
        for t in (0.1, 0.19, 0.27):
            ball(0.017, (math.cos(a) * t, math.sin(a) * t, 0.066), d)


def scallop(color, rib, name):
    m = mat('shell' + name, color, 0.45, 0.0, 0.35)
    pts = sector(0.3, 72, 24)
    o = slab(pts, 0.035, m, bev=0.012)
    o.location = (0, -0.12, 0)
    r = mat('shellrib' + name, rib, 0.45, 0.0, 0.35)
    for k in range(9):
        a = math.radians(-64 + k * 16)
        tube([Vector((0, -0.1, 0.04)), Vector((math.sin(a) * 0.28, -0.12 + math.cos(a) * 0.28, 0.035))], 0.009, r)
    for s in (-1, 1):
        slab([(0, 0), (s * 0.07, -0.02), (s * 0.06, -0.08), (0, -0.07)] if s > 0 else [(0, 0), (0, -0.07), (s * 0.06, -0.08), (s * 0.07, -0.02)],
             0.03, m, z0=0.0).location = (0, -0.1, 0)


def bucket():
    m = mat('pail', '#FFC83D', 0.3, 0.0, 0.4)
    cup(0.17, 0.23, 0.33, (0, 0, 0), m)
    cyl(0.205, 0.02, (0, 0, 0.27), sand_mat('pailsand'), bev=0.0)
    torus(0.232, 0.016, (0, 0, 0.33), m)
    tube([Vector((-0.23, 0, 0.32)), Vector((0, 0.05, 0.52)), Vector((0.23, 0, 0.32))], 0.012, mat('pailhandle', '#3D8BEA', 0.3, 0.0, 0.4))
    spade = mat('spade', '#3D8BEA', 0.3, 0.0, 0.4)
    box((0.04, 0.34, 0.03), (0.34, -0.12, 0.02), spade, rot=(0, 0, 20), bev=0.012)
    box((0.17, 0.17, 0.02), (0.4, -0.32, 0.012), spade, rot=(0, 0, 20), bev=0.03)


def melon():
    for k, (ang, x, y) in enumerate(((-38, -0.17, -0.02), (0, 0.0, 0.05), (36, 0.18, -0.02))):
        m = mat('melon%d' % k, '#F0505A', 0.4, 0.0, 0.3)
        radial_ramp(m, [(0.0, '#F25560'), (0.72, '#F0505A'), (0.76, '#FBE7D6'), (0.8, '#B7D879'), (0.86, '#4C9A45'), (1.0, '#2F7A36')], 0.34)
        o = slab(sector(0.34, 26, 16), 0.07, m, bev=0.012)
        o.location = (x, y, 0); o.rotation_euler = (0, 0, math.radians(ang))
        seed = mat('melonseed', '#2A1E1A', 0.2, 0.0, 0.6)
        for (sx, sy) in ((0.0, 0.12), (-0.04, 0.18), (0.045, 0.19), (0.0, 0.24)):
            a = math.radians(ang)
            px = x + sx * math.cos(a) - sy * math.sin(a); py = y + sx * math.sin(a) + sy * math.cos(a)
            ball(1.0, (px, py, 0.072), seed, scale=(0.012, 0.02, 0.006), rot=(0, 0, ang))


# ================================================================== garden picnic
def wicker_mat(name='pwicker', scale=(3, 3, 1)):
    m = mat(name, '#C79A62', 0.8)
    im = image(m, 'wicker.png', 'UV', scale)
    m.node_tree.links.new(im.outputs['Color'], bsdf(m).inputs['Base Color'])
    bump(m, im.outputs['Color'], 0.5, 0.02)
    return m


def picnic_basket():
    wk = wicker_mat()
    box((0.9, 0.62, 0.38), (0, 0, 0.19), wk, bev=0.04)
    box((0.46, 0.64, 0.05), (-0.23, 0, 0.405), wk, bev=0.02)
    box((0.46, 0.64, 0.05), (0.3, 0, 0.5), wk, rot=(0, -38, 0), bev=0.02)
    cloth = mat('gingham', '#E8473F', 0.8, 0.3)
    checks(cloth, '#E8473F', '#FFF6EE', 14.0)
    box((0.42, 0.58, 0.03), (0.2, 0.0, 0.39), cloth, rot=(0, 0, 4), bev=0.01)
    box((0.12, 0.3, 0.02), (0.47, 0.05, 0.3), cloth, rot=(0, 70, 0), bev=0.005)
    tube([Vector((-0.04, -0.28, 0.43)), Vector((-0.02, 0, 0.62)), Vector((-0.04, 0.28, 0.43))], 0.025, wood('handlewood', '#B07A48', '#8A5A3A', 0.6))
    # a baguette and an apple peeking out
    ball(1.0, (0.12, -0.1, 0.42), mat('bread', '#D9A15B', 0.6, 0.2), scale=(0.24, 0.05, 0.045), rot=(0, 0, 25))
    ball(0.07, (0.26, 0.13, 0.43), mat('pbapple', '#D7263D', 0.35, 0.0, 0.3))


def pitcher():
    jug = mat('jug', '#CFE6F2', 0.25, 0.0, 0.5)
    cup(0.15, 0.17, 0.48, (0, 0, 0), jug, 0.02)
    cyl(0.16, 0.02, (0, 0, 0.42), mat('lemonade', '#F9E27A', 0.1, 0.0, 0.5), bev=0.0)
    lem = mat('lemon', '#F7D84A', 0.4, 0.0, 0.3)
    radial_ramp(lem, [(0.0, '#FFF2B3'), (0.7, '#F7D84A'), (0.85, '#FFF6CF'), (1.0, '#E8C12E')], 0.05)
    for (x, y) in ((0.05, 0.04), (-0.06, -0.03)):
        o = cyl(0.05, 0.012, (0, 0, 0), lem, bev=0.0)
        o.location = (x, y, 0.436)
    box((0.05, 0.05, 0.04), (-0.03, 0.07, 0.44), mat('ice', '#E8F6FF', 0.05, 0.0, 0.8), bev=0.012)
    torus(0.09, 0.022, (0.21, 0, 0.3), jug, rot=(90, 0, 0))
    ball(1.0, (-0.17, 0, 0.47), jug, scale=(0.06, 0.05, 0.02))


def teapot():
    c = mat('teapotglaze', '#9ED9C8', 0.18, 0.0, 0.6)
    ball(1.0, (0, 0, 0.2), c, scale=(0.26, 0.26, 0.2))
    ball(1.0, (0, 0, 0.36), c, scale=(0.13, 0.13, 0.05))
    ball(0.04, (0, 0, 0.42), mat('teaknob', '#F2A7A0', 0.3, 0.0, 0.5))
    tube([Vector((0.2, 0, 0.16)), Vector((0.33, 0, 0.25)), Vector((0.41, 0, 0.32))], 0.035, c)
    torus(0.1, 0.025, (-0.28, 0, 0.22), c, rot=(90, 0, 0))
    dot = mat('teadot', '#F7F3EA', 0.25, 0.0, 0.5)
    for k in range(8):
        a = k / 8 * 2 * math.pi
        ball(1.0, (math.cos(a) * 0.2, math.sin(a) * 0.2, 0.31), dot, scale=(0.025, 0.025, 0.01))


def cupcake(frost, paper, extra, name):
    p = mat('cuppaper' + name, paper, 0.55, 0.2)
    angle_ramp(p, [paper, '#FFFFFF'] * 12)
    cyl(0.13, 0.14, (0, 0, 0.07), p, r2=0.16, bev=0.01)
    f = mat('frost' + name, frost, 0.45, 0.4, 0.2)
    torus(0.12, 0.06, (0, 0, 0.17), f); torus(0.085, 0.05, (0, 0, 0.23), f); torus(0.05, 0.04, (0, 0, 0.28), f)
    ball(0.04, (0, 0, 0.31), f)
    if extra == 'cherry':
        ball(0.045, (0.0, 0.0, 0.36), mat('cherry', '#D7263D', 0.2, 0.0, 0.7))
        tube([Vector((0, 0, 0.39)), Vector((0.03, 0.02, 0.45))], 0.006, mat('cherrystem', '#5E8A3A', 0.6))
    else:
        r = random.Random(5)
        cols = ['#F48FB1', '#7FB3E8', '#F2C14E', '#81C784', '#FFFFFF']
        for k in range(22):
            a = r.uniform(0, 2 * math.pi); d = r.uniform(0.0, 0.13)
            z = 0.33 - d * 0.9
            box((0.035, 0.01, 0.01), (math.cos(a) * d, math.sin(a) * d, z), mat('spr%d' % (k % 5), cols[k % 5], 0.4, 0.0, 0.4), rot=(0, 0, r.uniform(0, 180)), bev=0.004, seg=2)


def apple(color, dark, name):
    m = mat('apple' + name, color, 0.35, 0.0, 0.35)
    nz = noise(m, 14.0, 3.0)
    tint_by(m, nz.outputs['Fac'], dark, color)
    ball(0.2, (0, 0, 0.19), m, scale=(1, 1, 0.92))
    ball(1.0, (0, 0, 0.36), mat('appledimple' + name, dark, 0.5), scale=(0.05, 0.05, 0.01))
    tube([Vector((0, 0, 0.34)), Vector((0.02, 0.01, 0.43))], 0.012, mat('applestem', '#6B4A2B', 0.6))
    flat_leaf((0.02, 0.01, 0.41), 0.14, 0.07, 30, 15, mat('appleleaf', '#5E9E4A', 0.45, 0.0, 0.2))


def sunhat():
    straw = mat('straw', '#E9CF8F', 0.8)
    nt = straw.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord'); wv = nt.nodes.new('ShaderNodeTexWave')
    wv.wave_type = 'RINGS'
    try: wv.rings_direction = 'Z'
    except Exception: pass
    wv.inputs['Scale'].default_value = 9.0; wv.inputs['Distortion'].default_value = 1.5
    nt.links.new(tc.outputs['Object'], wv.inputs['Vector'])
    tint_by(straw, wv.outputs['Fac'], '#D2B06C', '#EEDCA6')
    bump(straw, wv.outputs['Fac'], 0.3, 0.01)
    cyl(0.48, 0.03, (0, 0, 0.03), straw, bev=0.012, verts=96)
    ball(1.0, (0, 0, 0.1), straw, scale=(0.24, 0.24, 0.17))
    rib = mat('hatribbon', '#F48FB1', 0.5, 0.3)
    torus(0.235, 0.032, (0, 0, 0.12), rib, scale=(1, 1, 0.8))
    for s in (-1, 1):
        ball(1.0, (0.2 + s * 0.06, -0.17, 0.13), rib, scale=(0.07, 0.04, 0.025), rot=(0, 0, -40 + s * 25))
    flat_leaf((0.2, -0.2, 0.06), 0.24, 0.05, -70, -10, rib, 0.006)
    flat_leaf((0.22, -0.2, 0.06), 0.22, 0.05, -45, -10, rib, 0.006)


def daisies(seed):
    r = random.Random(seed)
    grass = mat('daisygrass%d' % seed, '#6DAA4F', 0.6)
    for i in range(16):
        a = r.uniform(0, 360); L = r.uniform(0.16, 0.3)
        flat_leaf((0, 0, 0.02), L, 0.035, a, r.uniform(5, 25), grass, 0.01)
    petal = mat('daisypetal', '#FFFFFF', 0.6, 0.3)
    centre = mat('daisycentre', '#F6C445', 0.6)
    for k in range(r.randint(3, 5)):
        cx, cy = r.uniform(-0.17, 0.17), r.uniform(-0.17, 0.17); z = r.uniform(0.08, 0.16)
        tube([Vector((cx * 0.4, cy * 0.4, 0.0)), Vector((cx, cy, z))], 0.006, grass)
        for p in range(11):
            flat_leaf((cx, cy, z), 0.05, 0.022, p / 11 * 360, 6, petal, 0.005)
        ball(0.022, (cx, cy, z + 0.008), centre, scale=(1, 1, 0.6))


def bush(seed, flowers=None):
    r = random.Random(seed)
    leaf = leafy('bushleaf%d' % seed, '#5E9E52', '#3A7A3C')
    for i in range(10):
        a = r.uniform(0, 2 * math.pi); d = r.uniform(0, 0.36)
        rr = r.uniform(0.22, 0.32)
        displaced_ball(rr, (math.cos(a) * d, math.sin(a) * d, rr * 0.8 + r.uniform(0, 0.12)), leaf, strength=0.06, size=0.15, seed=seed * 10 + i)
    if flowers:
        f = mat('bushflower%d' % seed, flowers, 0.5, 0.3)
        for i in range(18):
            a = r.uniform(0, 2 * math.pi); d = r.uniform(0.0, 0.5)
            ball(0.035, (math.cos(a) * d, math.sin(a) * d, 0.5 + 0.12 * (1 - d)), f, scale=(1, 1, 0.6))


# ================================================================== tatami room
def lowtable():
    w = wood('chabudai', '#9A6544', '#6B4430', 0.4)
    cyl(0.56, 0.05, (0, 0, 0.32), w, bev=0.015, verts=96)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        box((0.06, 0.06, 0.3), (math.cos(a) * 0.36, math.sin(a) * 0.36, 0.15), w, bev=0.01)
    iron = mat('tetsubin', '#2E3133', 0.5, 0.0, 0.2)
    nz = noise(iron, 80.0, 3.0); bump(iron, nz.outputs['Fac'], 0.5, 0.005)
    ball(1.0, (-0.12, 0.12, 0.45), iron, scale=(0.14, 0.14, 0.11))
    ball(1.0, (-0.12, 0.12, 0.555), iron, scale=(0.06, 0.06, 0.02))
    tube([Vector((-0.24, 0.12, 0.45)), Vector((-0.12, 0.12, 0.64)), Vector((0.0, 0.12, 0.45))], 0.012, iron)
    tube([Vector((0.0, 0.12, 0.44)), Vector((0.08, 0.14, 0.49))], 0.02, iron)
    cupm = mat('chawan', '#EFE6D6', 0.3, 0.0, 0.4)
    for (x, y) in ((0.18, 0.18), (0.26, -0.06)):
        cup(0.05, 0.065, 0.08, (x, y, 0.345), cupm, 0.01)
        cyl(0.055, 0.005, (x, y, 0.405), mat('matcha', '#8DB050', 0.2, 0.0, 0.4), bev=0.0)
    plate = mat('dangoplate', '#3E6D8C', 0.3, 0.0, 0.4)
    cyl(0.14, 0.02, (-0.05, -0.2, 0.355), plate, bev=0.008)
    for k, c in enumerate(('#F7B6C8', '#FFFFFF', '#9CCB7A')):
        for j in range(2):
            ball(0.032, (-0.12 + k * 0.06, -0.17 - j * 0.07, 0.395), mat('dango%d' % k, c, 0.6, 0.2))
    for j in range(2):
        tube([Vector((-0.17, -0.17 - j * 0.07, 0.395)), Vector((0.06, -0.17 - j * 0.07, 0.395))], 0.004, mat('skewer', '#D9B98A', 0.6))


def zabuton(color, dark, name):
    f = fabric('zabuton' + name, color, 0.6, 0.85, 0.06, 140.0)
    box((0.8, 0.84, 0.1), (0, 0, 0.06), f, bev=0.045, seg=6)
    ball(1.0, (0, 0, 0.1), f, scale=(0.36, 0.38, 0.05))
    t = mat('tuft' + name, dark, 0.8, 0.4)
    ball(0.03, (0, 0, 0.152), t)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        flat_leaf((0, 0, 0.15), 0.06, 0.012, math.degrees(a), 0, t, 0.004)


def bonsai():
    potm = mat('bonsaipot', '#3E6D8C', 0.3, 0.0, 0.4)
    box((0.58, 0.4, 0.12), (0, 0, 0.06), potm, bev=0.03)
    box((0.52, 0.34, 0.02), (0, 0, 0.12), rough_mat('bonsaimoss', '#7A9A44', '#55752F', 60.0, 0.6), bev=0.01)
    bark = rough_mat('bonsaibark', '#7A5638', '#4E3424', 40.0, 0.6)
    tube([Vector((-0.06, 0, 0.12)), Vector((0.06, 0.02, 0.3)), Vector((-0.04, 0.05, 0.45)), Vector((0.08, 0.03, 0.58))], 0.04, bark)
    tube([Vector((0.05, 0.02, 0.3)), Vector((0.24, -0.07, 0.38))], 0.024, bark)
    tube([Vector((-0.03, 0.05, 0.45)), Vector((-0.17, 0.1, 0.5))], 0.02, bark)
    foliage = leafy('bonsaileaf', '#5A9A4E', '#386B33')
    for (x, y, z, sx, sy) in [(0.1, 0.04, 0.63, 0.19, 0.15), (0.27, -0.09, 0.42, 0.14, 0.1), (-0.18, 0.11, 0.52, 0.14, 0.11), (0.0, -0.02, 0.5, 0.1, 0.09)]:
        displaced_ball(1.0, (x, y, z), foliage, scale=(sx, sy, 0.06), strength=0.02, size=0.08, seed=int(x * 100 + 50))


def fan():
    paper = mat('fanpaper', '#F6D2DA', 0.7, 0.1)
    paper2 = mat('fanpaper2', '#EDB9C6', 0.7, 0.1)
    n = 18
    for i in range(n):
        a0 = math.radians(180 * i / n); a1 = math.radians(180 * (i + 1) / n)
        pts = [(math.cos(a0) * 0.1, math.sin(a0) * 0.1), (math.cos(a0) * 0.46, math.sin(a0) * 0.46),
               (math.cos(a1) * 0.46, math.sin(a1) * 0.46), (math.cos(a1) * 0.1, math.sin(a1) * 0.1)]
        slab(pts, 0.006, paper if i % 2 else paper2, z0=0.02 + 0.008 * (i % 2))
    sun = mat('fansun', '#E8473F', 0.6, 0.1)
    o = cyl(0.09, 0.004, (0, 0, 0), sun, bev=0.0)
    o.location = (0.12, 0.3, 0.036)
    w = mat('fanrib', '#6B4A33', 0.5)
    for i in range(0, n + 1, 3):
        a = math.radians(180 * i / n)
        tube([Vector((0, 0, 0.02)), Vector((math.cos(a) * 0.12, math.sin(a) * 0.12, 0.03))], 0.008, w)
    cyl(0.025, 0.02, (0, 0, 0.03), w, bev=0.005)
    for (x, y) in ((-0.2, 0.25), (-0.28, 0.12), (0.3, 0.2)):
        for p in range(5):
            flat_leaf((x, y, 0.04), 0.03, 0.02, p * 72, 0, mat('fanpetal', '#FFFFFF', 0.6), 0.003)


def blossom():
    vase = mat('blossomvase', '#2F4E6E', 0.18, 0.0, 0.6)
    cyl(0.12, 0.36, (0, 0, 0.18), vase, r2=0.07, bev=0.02)
    cyl(0.075, 0.08, (0, 0, 0.4), vase, bev=0.01)
    bark = mat('branch', '#5A3D2E', 0.7)
    r = random.Random(3)
    flower = mat('sakura', '#F7B6C8', 0.6, 0.3)
    flower2 = mat('sakura2', '#FBD6E0', 0.6, 0.3)
    for k, (ang, ln) in enumerate(((20, 0.62), (110, 0.55), (200, 0.5), (300, 0.6))):
        a = math.radians(ang)
        mid = Vector((math.cos(a) * ln * 0.45, math.sin(a) * ln * 0.45, 0.62))
        end = Vector((math.cos(a) * ln, math.sin(a) * ln, 0.5))
        tube([Vector((0, 0, 0.42)), mid, end], 0.016, bark)
        for j in range(7):
            t = 0.3 + 0.7 * j / 6
            p = Vector((0, 0, 0.42)).lerp(mid, min(1, t * 2)) if t < 0.5 else mid.lerp(end, (t - 0.5) * 2)
            p = p + Vector((r.uniform(-0.05, 0.05), r.uniform(-0.05, 0.05), 0.02))
            fm = flower if j % 2 else flower2
            for q in range(5):
                flat_leaf((p.x, p.y, p.z), 0.035, 0.03, q * 72 + r.uniform(0, 40), 0, fm, 0.004)
            ball(0.01, (p.x, p.y, p.z + 0.006), mat('sakuracentre', '#E8577E', 0.6))


def andon():
    w = mat('andonwood', '#4A3326', 0.5)
    paper = mat('washi', '#F7EBD3', 0.8, 0.2)
    nz = noise(paper, 50.0, 6.0); bump(paper, nz.outputs['Fac'], 0.15, 0.005)
    box((0.38, 0.38, 0.7), (0, 0, 0.38), paper, bev=0.005)
    for (x, y) in ((-0.2, -0.2), (0.2, -0.2), (-0.2, 0.2), (0.2, 0.2)):
        box((0.045, 0.045, 0.8), (x, y, 0.4), w, bev=0.008)
    for (sz, loc) in [((0.44, 0.045, 0.04), (0, -0.2, 0.78)), ((0.44, 0.045, 0.04), (0, 0.2, 0.78)),
                      ((0.045, 0.44, 0.04), (-0.2, 0, 0.78)), ((0.045, 0.44, 0.04), (0.2, 0, 0.78)),
                      ((0.4, 0.025, 0.02), (0, 0, 0.775)), ((0.025, 0.4, 0.02), (0, 0, 0.775))]:
        box(sz, loc, w, bev=0.006)
    box((0.48, 0.48, 0.04), (0, 0, 0.02), w, bev=0.01)


# ================================================================== cabin
def firewood():
    bark = rough_mat('logbark', '#6E4A30', '#4A3020', 25.0, 0.8)
    for (x, y, z, L) in [(0, -0.2, 0.1, 0.9), (0, 0.0, 0.1, 0.95), (0, 0.2, 0.1, 0.88), (0.02, -0.1, 0.27, 0.92), (-0.02, 0.1, 0.27, 0.86)]:
        o = cyl(0.1, L, (0, 0, 0), bark, bev=0.01, verts=24)
        o.rotation_euler = (0, math.radians(90), math.radians(rnd.uniform(-4, 4)))
        o.location = (x, y, z)


def cocoa():
    m = mat('cocoamug', '#E86A5A', 0.3, 0.0, 0.4)
    cup(0.11, 0.12, 0.2, (0, 0, 0), m, 0.015)
    cyl(0.11, 0.01, (0, 0, 0.17), mat('cocoa', '#6B3E26', 0.2, 0.0, 0.4), bev=0.0)
    mm = mat('mallow', '#FFF8F0', 0.6, 0.3)
    for (x, y, rz) in ((0.03, 0.02, 10), (-0.04, 0.03, 40), (0.0, -0.05, 70), (0.05, -0.03, 20)):
        box((0.04, 0.04, 0.03), (x, y, 0.185), mm, rot=(0, 0, rz), bev=0.012)
    torus(0.06, 0.018, (0.15, 0, 0.11), m, rot=(90, 0, 0))


# ================================================================== campfire
def kettle():
    m = mat('kettle', '#3D7FB8', 0.3, 0.0, 0.5)
    nz = noise(m, 120.0, 2.0)
    tint_by(m, nz.outputs['Fac'], '#2F6A9E', '#4A92CC')
    ball(1.0, (0, 0, 0.18), m, scale=(0.22, 0.22, 0.17))
    cyl(0.1, 0.04, (0, 0, 0.34), m, bev=0.01)
    ball(0.03, (0, 0, 0.37), mat('kettleknob', '#1E1E1E', 0.4))
    tube([Vector((0.18, 0, 0.16)), Vector((0.3, 0, 0.25)), Vector((0.36, 0, 0.3))], 0.03, m)
    tube([Vector((-0.17, 0, 0.3)), Vector((0, 0, 0.48)), Vector((0.17, 0, 0.3))], 0.012, mat('kettlewire', '#AAB2B8', 0.3, 0.0, 0.0))


def marshmallow():
    stick = mat('stick', '#9A7350', 0.7)
    tube([Vector((-0.5, -0.08, 0.04)), Vector((0.0, 0.0, 0.08)), Vector((0.45, 0.06, 0.12))], 0.014, stick)
    for (x, c) in ((0.3, '#FFF8F0'), (0.4, '#E3A65A')):
        o = cyl(0.045, 0.07, (0, 0, 0), mat('mallow' + c, c, 0.6, 0.3), bev=0.02, verts=24)
        o.rotation_euler = (0, math.radians(90), 0); o.location = (x, 0.05, 0.11)


def campchair(color, name):
    frame = mat('chairframe' + name, '#3B3B3B', 0.4, 0.0, 0.3)
    cloth = fabric('chaircloth' + name, color, 0.4, 0.75, 0.05, 90.0)
    box((0.6, 0.55, 0.03), (0, -0.02, 0.38), cloth, bev=0.015)
    box((0.6, 0.05, 0.42), (0, 0.3, 0.6), cloth, rot=(-18, 0, 0), bev=0.015)
    for s in (-1, 1):
        box((0.08, 0.5, 0.03), (s * 0.34, 0.0, 0.58), cloth, bev=0.012)
        tube([Vector((s * 0.32, -0.3, 0.0)), Vector((s * 0.32, 0.28, 0.82))], 0.014, frame)
        tube([Vector((s * 0.32, 0.3, 0.0)), Vector((s * 0.32, -0.28, 0.58))], 0.014, frame)
    cup(0.045, 0.05, 0.06, (0.34, -0.18, 0.56), mat('cupholder' + name, '#2E2E2E', 0.5))


def logseat():
    bark = rough_mat('seatbark', '#7A5236', '#4E3424', 22.0, 0.8)
    o = cyl(0.2, 1.3, (0, 0, 0), bark, bev=0.02, verts=32)
    o.rotation_euler = (0, math.radians(90), 0); o.location = (0, 0, 0.2)
    moss = rough_mat('seatmoss', '#7FA34A', '#55782F', 60.0, 0.6)
    for (x, sx) in ((-0.3, 0.16), (0.25, 0.12)):
        ball(1.0, (x, 0.02, 0.38), moss, scale=(sx, 0.1, 0.03))


def sleepingbag():
    m = fabric('sleepbag', '#C8463A', 0.4, 0.6, 0.06, 80.0)
    stripes(m, '#C8463A', '#9E3029', 6.0, 'X')
    o = cyl(0.17, 0.7, (0, 0, 0), m, bev=0.05, verts=40)
    o.rotation_euler = (0, math.radians(90), 0); o.location = (0, 0, 0.17)
    strap = mat('bagstrap', '#2E2E2E', 0.6)
    for x in (-0.2, 0.2):
        o = torus(0.175, 0.015, (0, 0, 0), strap)
        o.rotation_euler = (0, math.radians(90), 0); o.location = (x, 0, 0.17)


def backpack():
    m = fabric('pack', '#4C7A5A', 0.4, 0.7, 0.05, 90.0)
    box((0.5, 0.36, 0.22), (0, 0, 0.13), m, bev=0.08, seg=6)
    box((0.34, 0.2, 0.1), (0, -0.2, 0.12), fabric('packpocket', '#5E8F6B', 0.4, 0.7, 0.05, 90.0), bev=0.04, seg=5)
    flap = mat('packflap', '#3E644A', 0.7, 0.3)
    box((0.42, 0.2, 0.06), (0, 0.12, 0.25), flap, bev=0.03, seg=5)
    strap = mat('packstrap', '#2E2E2E', 0.6)
    for s in (-1, 1):
        box((0.04, 0.3, 0.02), (s * 0.1, 0.02, 0.255), strap, bev=0.008)
    mat_roll = fabric('packmat', '#E8B44C', 0.3, 0.7, 0.04, 90.0)
    o = cyl(0.07, 0.56, (0, 0, 0), mat_roll, bev=0.02, verts=24)
    o.rotation_euler = (0, math.radians(90), 0); o.location = (0, 0.24, 0.3)


def stumpcocoa():
    bark = rough_mat('stumpbark', '#6E4A30', '#4A3020', 25.0, 0.8)
    cyl(0.33, 0.6, (0, 0, 0.3), bark, bev=0.02, verts=40)
    top = mat('stumptop', '#D9B98A', 0.7)
    radial_ramp(top, [(0.0, '#C9A06A'), (0.25, '#E2C79A'), (0.27, '#B98E5C'), (0.5, '#E2C79A'), (0.52, '#B98E5C'), (0.75, '#E2C79A'), (0.77, '#B98E5C'), (0.94, '#D9B98A'), (1.0, '#6E4A30')], 0.33)
    cyl(0.325, 0.02, (0, 0, 0.6), top, bev=0.005, verts=40)
    for (x, y, c) in ((-0.1, 0.06, '#E86A5A'), (0.12, -0.07, '#5FA8A0')):
        m = mat('stumpmug' + c, c, 0.3, 0.0, 0.4)
        cup(0.07, 0.075, 0.14, (x, y, 0.61), m, 0.012)
        cyl(0.068, 0.008, (x, y, 0.72), mat('stumpcocoa', '#6B3E26', 0.2, 0.0, 0.4), bev=0.0)


def pine(seed, tiers=5, radius=1.0):
    r = random.Random(seed)
    needles_m = leafy('pine%d' % seed, '#3F7A4A', '#24553A')
    for t in range(tiers):
        f = t / max(1, tiers - 1)
        R = radius * (1.0 - 0.72 * f)
        z0 = 0.25 + 1.2 * f * radius
        bm = bmesh.new()
        top = bm.verts.new((0, 0, z0 + 0.35 * radius))
        n = 48; rim = []
        for i in range(n):
            a = i / n * 2 * math.pi
            rr = R * (0.72 + 0.28 * abs(math.cos(a * 7 / 2 + r.uniform(0, 0.4)))) * r.uniform(0.94, 1.04)
            rim.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, z0 - 0.05 * radius * r.uniform(0.5, 1.5))))
        for i in range(n):
            bm.faces.new([top, rim[i], rim[(i + 1) % n]])
        me = bpy.data.meshes.new('tier'); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new('tier', me); scene.collection.objects.link(o)
        sol = o.modifiers.new('Thick', 'SOLIDIFY'); sol.thickness = 0.05 * radius
        finish(o, needles_m, sub=1)
        o.rotation_euler = (0, 0, r.uniform(0, 2 * math.pi))


def fern(seed):
    r = random.Random(seed)
    g = mat('fern%d' % seed, '#5C9A48', 0.55, 0.1)
    for k in range(7):
        a = k / 7 * 360 + r.uniform(-12, 12)
        ar = math.radians(a)
        L = r.uniform(0.38, 0.5)
        tube([Vector((0, 0, 0.02)), Vector((math.cos(ar) * L * 0.5, math.sin(ar) * L * 0.5, 0.12)), Vector((math.cos(ar) * L, math.sin(ar) * L, 0.04))], 0.008, g)
        for j in range(1, 9):
            t = j / 9.0
            px, py = math.cos(ar) * L * t, math.sin(ar) * L * t
            z = 0.02 + 0.1 * math.sin(math.pi * t)
            ln = 0.09 * (1 - t * 0.7)
            for s in (-1, 1):
                flat_leaf((px, py, z), ln, 0.03, a + s * 65, 0, g, 0.005)


def mossyrock(seed):
    r = random.Random(seed)
    m = mat('rock%d' % seed, '#9A9A92', 0.85)
    nt = m.node_tree
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(geo.outputs['Normal'], sep.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].position = 0.55; ramp.color_ramp.elements[0].color = lin('#8E8E86')
    ramp.color_ramp.elements[1].position = 0.75; ramp.color_ramp.elements[1].color = lin('#6E9A44')
    nt.links.new(sep.outputs['Z'], ramp.inputs['Fac']); nt.links.new(ramp.outputs['Color'], bsdf(m).inputs['Base Color'])
    nz = noise(m, 30.0, 8.0); bump(m, nz.outputs['Fac'], 0.6, 0.02)
    displaced_ball(1.0, (0, 0, 0.12), m, scale=(0.32, 0.26, 0.17), strength=0.08, size=0.25, seed=seed)
    displaced_ball(1.0, (0.24, -0.12, 0.07), m, scale=(0.14, 0.12, 0.09), strength=0.04, size=0.15, seed=seed + 1)


def mushroom(cap_col, dots, name):
    stem = mat('mstem' + name, '#F4EDE0', 0.6, 0.2)
    capm = mat('mcap' + name, cap_col, 0.4, 0.0, 0.3)
    for (x, y, s) in ((0, 0, 1.0), (0.17, -0.1, 0.65), (-0.13, -0.12, 0.5)):
        cyl(0.045 * s, 0.16 * s, (x, y, 0.08 * s), stem, bev=0.01, verts=20)
        ball(1.0, (x, y, 0.17 * s), capm, scale=(0.13 * s, 0.13 * s, 0.08 * s))
        if dots:
            d = mat('mdot' + name, '#FFFFFF', 0.5)
            for k in range(6):
                a = k / 6 * 2 * math.pi + 0.3
                ball(0.018 * s, (x + math.cos(a) * 0.075 * s, y + math.sin(a) * 0.075 * s, 0.225 * s), d, scale=(1, 1, 0.5))


def pinecone():
    m = rough_mat('cone', '#8A5A36', '#5A3820', 40.0, 0.8)
    for (x, y, rz) in ((0, 0, 20), (0.16, 0.08, -40), (-0.12, 0.1, 75)):
        o = ball(1.0, (x, y, 0.06), m, scale=(0.06, 0.1, 0.06), rot=(0, 0, rz))


# ================================================================== big pieces
# Tall pieces are pictured from the game camera's angle (degrees above the floor) instead of straight down, so their
# fronts show; the game lays the picture flat, stretched up the screen by 1 / sin(angle), and the camera sees them as
# if they stood there. sizes.txt gives the stretch as a third number.
TILT = {'fireplace': 67.0, 'tent': 67.0}


def emissive(name, color, strength):
    m = mat(name, color, 0.6)
    setin(bsdf(m), 'Emission Color', lin(color)); setin(bsdf(m), 'Emission Strength', strength)
    return m


def roundrug():
    """The bedroom's round rug under the waiting cats (radius 2, the game scales it): a thick lilac shag, a paler
    middle with a ring of little paw prints, pom-poms all round the edge."""
    R = 2.0
    outer = fabric('rugout', '#D9C2EE', 0.95, 0.95, 0.45, 70.0)
    inner = fabric('rugin', '#F1E6FB', 0.95, 0.95, 0.4, 70.0)
    paw = fabric('rugpaw', '#C7A8E6', 0.9, 0.9, 0.3, 90.0)
    cyl(R, 0.045, (0, 0, 0.0225), outer, bev=0.02, verts=160)
    cyl(R * 0.74, 0.014, (0, 0, 0.05), inner, bev=0.007, verts=160)
    torus(R * 0.74, 0.022, (0, 0, 0.052), outer, scale=(1, 1, 0.6))
    for k in range(8):
        a = 2 * math.pi * k / 8 + 0.2
        c = Vector((math.cos(a) * R * 0.5, math.sin(a) * R * 0.5, 0.058))
        fwd = Vector((math.cos(a + 1.1), math.sin(a + 1.1), 0))
        side = Vector((-fwd.y, fwd.x, 0))
        ball(1.0, tuple(c), paw, scale=(0.075, 0.062, 0.006), rot=(0, 0, math.degrees(a + 1.1)))
        for t, (u, v) in enumerate(((-0.075, 0.07), (-0.026, 0.1), (0.026, 0.1), (0.075, 0.07))):
            q = c + side * u + fwd * v
            ball(1.0, tuple(q), paw, scale=(0.026, 0.026, 0.006))
    pom = fabric('rugpom', '#E9D8F7', 1.0, 0.95, 0.5, 120.0)
    n = 44
    for k in range(n):
        a = 2 * math.pi * k / n
        displaced_ball(0.085, (math.cos(a) * (R + 0.02), math.sin(a) * (R + 0.02), 0.06), pom, strength=0.025, size=0.08, seed=200 + k)


def pillow(color, trim, name):
    """A plump bed pillow (1.35 x 0.56, the game scales it): a soft superellipsoid with piping round its edge and
    a dimpled middle."""
    W, D, H = 1.35, 0.56, 0.26
    m = fabric('pil' + name, color, 0.85, 0.8, 0.07, 240.0)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=1.0, segments=96, ring_count=48)
    o = bpy.context.active_object
    for v in o.data.vertices:
        x, y, z = v.co
        sx = math.copysign(abs(x) ** 0.45, x); sy = math.copysign(abs(y) ** 0.45, y); sz = math.copysign(abs(z) ** 0.8, z)
        # a dimple across the middle of the top and pinched corners
        dimple = 1.0 - 0.18 * math.exp(-(sx * 3.2) ** 2) * max(0.0, sz)
        corner = 1.0 - 0.35 * (abs(sx) * abs(sy)) ** 3
        v.co = (sx * W / 2, sy * D / 2, (sz * dimple * corner) * H / 2 + H / 2)
    finish(o, m, smooth=True)
    pts = []
    for k in range(64):
        a = 2 * math.pi * k / 64
        cx, cy = math.cos(a), math.sin(a)
        pts.append(Vector((math.copysign(abs(cx) ** 0.45, cx) * W / 2 * 0.995, math.copysign(abs(cy) ** 0.45, cy) * D / 2 * 0.99, H / 2)))
    pts.append(pts[0])
    tube(pts, 0.022, fabric('pip' + name, trim, 0.7, 0.7, 0.03, 260.0), res=4)


def stones_ring(cols, R, n, size, seed, z=0.07):
    r = random.Random(seed)
    for i in range(n):
        a = 2 * math.pi * (i + r.uniform(-0.15, 0.15)) / n
        rr = R + r.uniform(-0.02, 0.03)
        c = cols[i % len(cols)]
        st = rough_mat('ringstone%d_%d' % (seed, i), c[0], c[1], 14.0, 0.7, 0.8)
        sx, sy, sz = size[0] * r.uniform(0.85, 1.15), size[1] * r.uniform(0.85, 1.15), size[2] * r.uniform(0.85, 1.2)
        o = displaced_ball(1.0, (math.cos(a) * rr, math.sin(a) * rr, z), st, scale=(sx, sy, sz), strength=0.12, size=0.45, seed=seed * 50 + i)
        o.rotation_euler = (0, 0, a + math.pi / 2 + r.uniform(-0.3, 0.3))


def firepit():
    """The campfire (the game's flames go on top): a ring of eleven rounded stones (radius 0.56) round a bed of ash
    and charcoal with a few embers, five logs leaning in like a teepee, their tips burnt black."""
    stones_ring([('#A39A92', '#6E6660'), ('#B8AFA6', '#7E766F'), ('#8E857F', '#5C5550'), ('#ABA196', '#73695F')], 0.56, 11, (0.15, 0.12, 0.1), 3)
    ash = rough_mat('pitash', '#6A605A', '#2E2624', 34.0, 0.5, 0.95)
    cyl(0.47, 0.024, (0, 0, 0.012), ash, bev=0.01, verts=72)
    coal = rough_mat('pitcoal', '#2E2826', '#121010', 40.0, 0.6, 0.9)
    ember = emissive('pitember', '#FF8A3A', 0.9)
    r = random.Random(17)
    for k in range(18):
        a = r.uniform(0, 2 * math.pi); d = 0.4 * math.sqrt(r.random())
        s = r.uniform(0.03, 0.06)
        hot = k % 4 == 0
        if hot: s *= 0.6
        displaced_ball(1.0, (math.cos(a) * d, math.sin(a) * d, 0.03), ember if hot else coal, scale=(s, s * 0.8, s * 0.6), strength=0.02, size=0.05, seed=300 + k)
    bark = rough_mat('pitbark', '#6B4226', '#3A2414', 24.0, 0.8, 0.9)
    char = rough_mat('pitchar', '#2B2220', '#100B0A', 30.0, 0.6, 0.9)
    for i in range(5):
        a = math.radians(i * 72 + 10 + r.uniform(-6, 6))
        b = Vector((math.cos(a) * 0.36, math.sin(a) * 0.36, 0.03)); t = Vector((math.cos(a) * 0.05, math.sin(a) * 0.05, 0.4))
        mid = b.lerp(t, 0.62)
        tube([b, b.lerp(mid, 0.5), mid], 0.045, bark, res=4)
        tube([mid, mid.lerp(t, 0.5), t], 0.04, char, res=4)


def clearing():
    """Bare trodden earth round the campfire (radius 1.55): ash grey toward the pit, warm dirt further out, a wobbly
    edge that fades into the forest floor, pebbles, twigs and pine needles."""
    R = 1.55
    r = random.Random(7)
    ph = [r.uniform(0, 6.28) for _ in range(4)]
    bm = bmesh.new()
    seg, rings = 96, 14
    centre = bm.verts.new((0, 0, 0.004))
    prev = None
    for j in range(1, rings + 1):
        t = j / rings
        cur = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            wob = 1 + 0.1 * math.sin(a * 3 + ph[0]) + 0.07 * math.sin(a * 7 + ph[1]) + 0.04 * math.sin(a * 13 + ph[2])
            rr = R * t * (1 + (wob - 1) * t)
            cur.append(bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, 0.004 + 0.006 * (1 - t))))
        for i in range(seg):
            k = (i + 1) % seg
            if prev is None: bm.faces.new((centre, cur[i], cur[k]))
            else: bm.faces.new((prev[i], prev[k], cur[k], cur[i]))
        prev = cur
    me = bpy.data.meshes.new('clearing'); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('clearing', me); scene.collection.objects.link(o)
    m = bpy.data.materials.new('dirt'); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value = 0.95
    tc = nt.nodes.new('ShaderNodeTexCoord')
    nz = nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 9.0; nz.inputs['Detail'].default_value = 10.0
    nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
    mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1 / R, 1 / R, 1 / R)
    nt.links.new(tc.outputs['Object'], mp.inputs['Vector'])
    gr = nt.nodes.new('ShaderNodeTexGradient'); gr.gradient_type = 'SPHERICAL'
    nt.links.new(mp.outputs['Vector'], gr.inputs['Vector'])
    # colour: ash in the middle, dirt further out, mottled
    cr = nt.nodes.new('ShaderNodeValToRGB')
    cr.color_ramp.elements[0].position = 0.0; cr.color_ramp.elements[0].color = lin('#7A5A3E')
    cr.color_ramp.elements[1].position = 0.72; cr.color_ramp.elements[1].color = lin('#5E5450')
    e = cr.color_ramp.elements.new(0.42); e.color = lin('#6A4C34')
    nt.links.new(gr.outputs['Fac'], cr.inputs['Fac'])
    mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'
    sock(mx.inputs, 'Factor_Float').default_value = 0.55
    nt.links.new(cr.outputs['Color'], sock(mx.inputs, 'A_Color'))
    rr_ = nt.nodes.new('ShaderNodeValToRGB')
    rr_.color_ramp.elements[0].position = 0.3; rr_.color_ramp.elements[0].color = (0.55, 0.5, 0.45, 1)
    rr_.color_ramp.elements[1].position = 0.7; rr_.color_ramp.elements[1].color = (1.15, 1.1, 1.0, 1)
    nt.links.new(nz.outputs['Fac'], rr_.inputs['Fac']); nt.links.new(rr_.outputs['Color'], sock(mx.inputs, 'B_Color'))
    nt.links.new(sock(mx.outputs, 'Result_Color'), b.inputs['Base Color'])
    bn = nt.nodes.new('ShaderNodeBump'); bn.inputs['Strength'].default_value = 0.5
    nt.links.new(nz.outputs['Fac'], bn.inputs['Height']); nt.links.new(bn.outputs['Normal'], b.inputs['Normal'])
    # the edge fades out (alpha) with a ragged noise
    al = nt.nodes.new('ShaderNodeMath'); al.operation = 'MULTIPLY_ADD'
    nt.links.new(nz.outputs['Fac'], al.inputs[0]); al.inputs[1].default_value = 0.22; al.inputs[2].default_value = -0.11
    ad = nt.nodes.new('ShaderNodeMath'); ad.operation = 'ADD'
    nt.links.new(gr.outputs['Fac'], ad.inputs[0]); nt.links.new(al.outputs[0], ad.inputs[1])
    ss = nt.nodes.new('ShaderNodeMapRange'); ss.interpolation_type = 'SMOOTHSTEP'
    ss.inputs['From Min'].default_value = 0.02; ss.inputs['From Max'].default_value = 0.3
    nt.links.new(ad.outputs[0], ss.inputs['Value']); nt.links.new(ss.outputs['Result'], b.inputs['Alpha'])
    me.materials.append(m)
    peb = [('#9C958F', '#6E6862'), ('#B1A9A2', '#7C756F'), ('#857D78', '#5A5450')]
    for i in range(22):
        a = r.uniform(0, 6.28); d = R * (0.5 + 0.42 * r.random()); s = r.uniform(0.025, 0.055)
        pc = peb[i % 3]
        displaced_ball(1.0, (math.cos(a) * d, math.sin(a) * d, 0.012), rough_mat('peb%d' % i, pc[0], pc[1], 20.0, 0.5), scale=(s, s * 0.8, s * 0.5), strength=0.03, size=0.08, seed=400 + i)
    twig = rough_mat('twig', '#7A5638', '#4E3624', 40.0, 0.5)
    for i in range(9):
        a = r.uniform(0, 6.28); d = R * (0.55 + 0.35 * r.random()); L = r.uniform(0.16, 0.34); h = r.uniform(0, 6.28)
        p0 = Vector((math.cos(a) * d, math.sin(a) * d, 0.012)); dv = Vector((math.cos(h), math.sin(h), 0)) * L
        tube([p0, p0 + dv * 0.5 + Vector((0, 0, 0.004)), p0 + dv], 0.011, twig, res=3)
    needle = mat('needle', '#7A6A3A', 0.8)
    for i in range(70):
        a = r.uniform(0, 6.28); d = R * (0.45 + 0.5 * r.random())
        flat_leaf((math.cos(a) * d, math.sin(a) * d, 0.008), r.uniform(0.08, 0.13), 0.008, r.uniform(0, 360), 0, needle, thick=0.003)


def tent():
    """The orange tent (2 wide, 1.7 long, 1.15 high): its door open toward the camera with the flaps rolled back,
    seams down the canvas, a cream trim along the ridge and edges, guy ropes and pegs, a pennant on the front pole.
    Turned 16 degrees like the game's (the game lays it flat, unturned)."""
    W, L, Ht = 1.0, 1.7, 1.15
    pivot = bpy.data.objects.new('TentPivot', None); scene.collection.objects.link(pivot)
    made = []
    canvas = mat('canvas', '#F28A3D', 0.82, 0.25)
    nz = noise(canvas, 160.0, 6.0); bump(canvas, nz.outputs['Fac'], 0.12, 0.003)
    canvasL = mat('canvasL', '#F6A15C', 0.82, 0.25)
    nz2 = noise(canvasL, 160.0, 6.0); bump(canvasL, nz2.outputs['Fac'], 0.12, 0.003)
    inside = mat('tentin', '#4A2A1C', 0.9)
    trim = mat('tenttrim', '#FFE3B0', 0.7, 0.2)
    seam = mat('tentseam', '#C9601F', 0.8)
    rope = mat('rope', '#E8D9B8', 0.8)
    ridge0, ridge1 = Vector((0, -L / 2, Ht)), Vector((0, L / 2, Ht))
    bl0, bl1, br0, br1 = Vector((-W, -L / 2, 0)), Vector((-W, L / 2, 0)), Vector((W, -L / 2, 0)), Vector((W, L / 2, 0))
    apex, dl, dr = Vector((0, -L / 2, 0.7)), Vector((-0.43, -L / 2, 0)), Vector((0.43, -L / 2, 0))

    def mesh(name, verts, faces, m):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
        o = bpy.data.objects.new(name, me); scene.collection.objects.link(o); me.materials.append(m)
        sol = o.modifiers.new('Solid', 'SOLIDIFY'); sol.thickness = 0.02; sol.offset = -1
        made.append(o); return o

    def grid(a, b, c, d, nu, nv):
        # a quad a(ridge front) b(ridge back) c(base back) d(base front), subdivided, faces wound outward
        vs, fs = [], []
        for j in range(nv + 1):
            for i in range(nu + 1):
                u, v = i / nu, j / nv
                top = a.lerp(b, u); bot = d.lerp(c, u)
                vs.append(top.lerp(bot, v))
        for j in range(nv):
            for i in range(nu):
                k = j * (nu + 1) + i
                fs.append((k, k + nu + 1, k + nu + 2, k + 1))
        return vs, fs
    vs, fs = grid(ridge0, ridge1, bl1, bl0, 16, 8); mesh('SlopeL', vs, fs, canvasL)
    vs, fs = grid(ridge1, ridge0, br0, br1, 16, 8); mesh('SlopeR', vs, fs, canvas)
    mesh('Front', [bl0, dl, apex, ridge0, dr, br0], [(0, 1, 2, 3), (2, 4, 5, 3)], canvasL)
    mesh('Back', [br1, ridge1, bl1], [(0, 1, 2)], canvas)
    inner = [dl + Vector((0, 0.35, 0)), apex + Vector((0, 0.35, 0)), dr + Vector((0, 0.35, 0))]
    mesh('Inside', inner, [(0, 1, 2)], inside)
    for o in (mesh('InL', [dl, apex, inner[1], inner[0]], [(0, 1, 2, 3)], inside), mesh('InR', [apex, dr, inner[2], inner[1]], [(0, 1, 2, 3)], inside)):
        pass
    # rolled-back door flaps along the door's edges
    for (p, q) in ((dl, apex), (dr, apex)):
        side = 1 if p.x > 0 else -1
        off = Vector((side * 0.06, -0.02, 0))
        made.append(tube([p + off, (p + q) * 0.5 + off * 1.3, q + off * 0.3], 0.045, canvas, res=6))
        tie = (p + q) * 0.5 + off * 1.3
        made.append(torus(0.05, 0.012, tuple(tie), trim, rot=(90, 0, 0)))
    # seams down the slopes, trims along the ridge and the base
    for y in (-0.42, 0.0, 0.42):
        for sx in (-1, 1):
            a = Vector((0, y, Ht)); b = Vector((sx * W, y, 0)); nrm = Vector((sx * Ht, 0, W)).normalized() * 0.012
            made.append(tube([a + nrm, (a + b) * 0.5 + nrm, b + nrm], 0.008, seam, res=2))
    made.append(tube([ridge0 + Vector((0, -0.02, 0.02)), (ridge0 + ridge1) * 0.5 + Vector((0, 0, 0.02)), ridge1 + Vector((0, 0.02, 0.02))], 0.03, trim, res=4))
    for (a, b) in ((bl0, bl1), (br0, br1)):
        made.append(tube([a + Vector((0, 0, 0.02)), (a + b) * 0.5 + Vector((0, 0, 0.02)), b + Vector((0, 0, 0.02))], 0.025, trim, res=4))
    # the front pole with its pennant, guy ropes to pegs
    pole = mat('pole', '#8A5A3A', 0.6)
    made.append(cyl(0.016, 0.4, tuple(ridge0 + Vector((0, 0, 0.2))), pole, bev=0, verts=12))
    flag = mat('pennant', '#FFD23F', 0.6)
    made.append(mesh('Pennant', [ridge0 + Vector((0, 0, 0.38)), ridge0 + Vector((0.3, -0.01, 0.3)), ridge0 + Vector((0, 0, 0.22))], [(0, 1, 2)], flag))
    peg = mat('peg', '#B0B6BE', 0.4)
    for (top, foot) in ((ridge0 + Vector((0, 0, 0.1)), Vector((0, -L / 2 - 0.55, 0))), (ridge1 + Vector((0, 0, 0.05)), Vector((0, L / 2 + 0.55, 0))),
                        (Vector((-W * 0.5, -L / 2, Ht * 0.5)), Vector((-W - 0.45, -L / 2 - 0.25, 0))), (Vector((W * 0.5, -L / 2, Ht * 0.5)), Vector((W + 0.45, -L / 2 - 0.25, 0))),
                        (Vector((-W * 0.5, L / 2, Ht * 0.5)), Vector((-W - 0.45, L / 2 + 0.25, 0))), (Vector((W * 0.5, L / 2, Ht * 0.5)), Vector((W + 0.45, L / 2 + 0.25, 0)))):
        made.append(tube([top, top.lerp(foot, 0.5) + Vector((0, 0, -0.02)), foot + Vector((0, 0, 0.04))], 0.007, rope, res=2))
        made.append(cyl(0.018, 0.08, tuple(foot + Vector((0, 0, 0.03))), peg, bev=0, verts=10))
    for o in list(scene.objects):
        if o.type in ('MESH', 'CURVE') and o.parent is None and o.name not in ('Floor',):
            o.parent = pivot
    pivot.rotation_euler = (0, 0, math.radians(-16))


def fireplace():
    """The cabin hearth (3 wide, the game scales it; the game's flames burn 0.52 in front of its origin): a chimney
    breast of rounded river stones round an arched, soot-dark firebox with logs laid in it, a chunky timber mantel
    with candles, books and a little plant, a flagstone hearth in front."""
    r = random.Random(23)
    hw, yf, yb = 1.5, -0.62, 0.4
    mortar = rough_mat('mortar', '#9C928A', '#776D66', 40.0, 0.4, 0.95)
    soot = rough_mat('soot', '#2A201E', '#120C0C', 30.0, 0.4, 0.95)
    # the backing: a block with the arched firebox cut through it, a soot box behind the opening
    # (shallow, so the mantel hides its top)
    box((2 * hw, 0.36, 1.47), (0, yf + 0.05 + 0.18, 0.735), mortar, bev=0.0)
    back = bpy.context.active_object
    back.data.materials.append(soot)
    cut1 = box((1.4, 0.9, 0.7), (0, yf + 0.4, 0.33), soot, bev=0.0)
    bpy.ops.mesh.primitive_cylinder_add(radius=0.7, depth=0.9, location=(0, yf + 0.4, 0.66), rotation=(math.radians(90), 0, 0), vertices=64)
    cut2 = bpy.context.active_object; cut2.data.materials.append(soot)
    for c in (cut1, cut2):
        md = back.modifiers.new('Cut', 'BOOLEAN'); md.operation = 'DIFFERENCE'; md.object = c
        try: md.solver = 'EXACT'
        except Exception: pass
        try: md.material_mode = 'TRANSFER'
        except Exception: pass
        c.hide_render = True; c.display_type = 'WIRE'
    # the firebox: soot walls, a back wall, an ash floor
    box((1.46, 0.05, 1.06), (0, yf + 0.43, 0.53), soot, bev=0.0)
    ashm = rough_mat('fbash', '#5C524C', '#2A2220', 40.0, 0.4, 0.95)
    box((1.4, 0.4, 0.03), (0, yf + 0.22, 0.015), ashm, bev=0.0)
    # river stones over the face, leaving the arch open, and voussoirs round the arch
    cols = [('#BDB3A8', '#8E857C'), ('#A89D93', '#7A7068'), ('#D0C6BA', '#9E958B'), ('#988D85', '#6A615B'), ('#C4B49F', '#94846F')]
    mats = [rough_mat('fpstone%d' % i, c[0], c[1], 12.0, 0.6, 0.85) for i, c in enumerate(cols)]

    def opening(x, z, pad):
        R = 0.7 + pad
        return abs(x) < R and z < 0.66 + math.sqrt(max(0.0, R * R - x * x))

    def stone_rows(z0, z1, xmax, yface):
        z = z0
        row = 0
        while z < z1 - 0.05:
            h = r.uniform(0.2, 0.27)
            h = min(h, z1 - z)
            x = -xmax + (row % 2) * 0.13 * r.random()
            while x < xmax - 0.06:
                w = r.uniform(0.26, 0.46)
                w = min(w, xmax - x)
                cx, cz = x + w / 2, z + h / 2
                x += w
                if any(opening(px, cz, 0.12) for px in (cx - w / 2 + 0.03, cx, cx + w / 2 - 0.03)): continue
                o = box((w - 0.035, 0.16, h - 0.035), (cx, yface - 0.02 + r.uniform(-0.015, 0.01), cz), mats[r.randrange(len(mats))], bev=0.06, seg=4)
                o.rotation_euler = (math.radians(r.uniform(-3, 3)), 0, math.radians(r.uniform(-2, 2)))
            z += h
            row += 1
    stone_rows(0.0, 1.45, hw, yf)
    for k in range(11):
        a = math.pi * (k + 0.5) / 11
        cx, cz = math.cos(a) * 0.8, 0.66 + math.sin(a) * 0.8
        o = box((0.2, 0.17, 0.26), (cx, yf - 0.025, cz), mats[k % len(mats)], bev=0.05, seg=4)
        o.rotation_euler = (0, -(a - math.pi / 2), 0)
    for sx in (-1, 1):
        box((0.22, 0.17, 0.3), (sx * 0.81, yf - 0.025, 0.15), mats[(sx + 2) % len(mats)], bev=0.05, seg=4)
        box((0.22, 0.17, 0.3), (sx * 0.81, yf - 0.025, 0.47), mats[(sx + 3) % len(mats)], bev=0.05, seg=4)
    # the mantel
    beam = wood('mantel', '#9A5A34', '#6E3E22', 0.8)
    box((2 * hw + 0.3, 0.5, 0.17), (0, yf + 0.14, 1.535), beam, bev=0.03, seg=3)
    # on the mantel: three candles, two books, a little plant
    wax = mat('wax', '#FFF4E0', 0.5, 0.1)
    wick = mat('wick', '#2A2020', 0.8)
    for i, (x, hgt) in enumerate(((-1.22, 0.22), (-1.06, 0.3), (-0.9, 0.17))):
        cyl(0.045, hgt, (x, yf + 0.02, 1.62 + hgt / 2), wax, bev=0.01, verts=24)
        cyl(0.006, 0.03, (x, yf + 0.02, 1.62 + hgt + 0.015), wick, bev=0, verts=8)
    bk = [mat('fpbook0', '#3E8A87', 0.55), mat('fpbook1', '#E07A5F', 0.55)]
    box((0.36, 0.26, 0.06), (0.62, yf + 0.06, 1.65), bk[0], rot=(0, 0, 8), bev=0.01, seg=2)
    box((0.32, 0.24, 0.05), (0.63, yf + 0.06, 1.705), bk[1], rot=(0, 0, -6), bev=0.01, seg=2)
    potm = mat('fppot', '#C9734E', 0.6)
    cyl(0.1, 0.14, (1.15, yf + 0.06, 1.69), potm, r2=0.12, bev=0.02, verts=32)
    leaf = leafy('fpleaf', '#4E9A58', '#2E6A3A')
    for k in range(7):
        a = 2 * math.pi * k / 7
        flat_leaf((1.15, yf + 0.06, 1.78), 0.2, 0.09, math.degrees(a), 35, leaf)
    # the logs laid in the firebox (the game's flames burn on them), cut ends pale
    bark = rough_mat('fplog', '#6B4226', '#3E2614', 24.0, 0.8, 0.9)
    endm = mat('fplogend', '#E3B47C', 0.7)
    for i in range(3):
        a = math.radians(20 + i * 60)
        d = Vector((math.cos(a), math.sin(a) * 0.55, 0)) * 0.34
        c = Vector((0, -0.5, 0.075 + i * 0.04))
        tube([c - d, c, c + d], 0.068, bark, res=4)
        for e in (c - d, c + d):
            o = cyl(0.064, 0.01, tuple(e), endm, bev=0, verts=20)
            o.rotation_euler = (0, math.radians(90), a)
    # the flagstone hearth in front
    flag = [rough_mat('flag%d' % i, c[0], c[1], 10.0, 0.4, 0.85) for i, c in enumerate((('#A7A09A', '#7D7670'), ('#B5ACA2', '#857C73'), ('#9A938D', '#6E6862')))]
    x = -1.25
    k = 0
    while x < 1.2:
        w = min(r.uniform(0.6, 0.95), 1.25 - x)
        box((w - 0.03, 0.5, 0.07), (x + w / 2, yf - 0.27, 0.035), flag[k % 3], rot=(0, 0, r.uniform(-1.5, 1.5)), bev=0.02, seg=3)
        x += w; k += 1


# ================================================================== cat cafe
def latte(at=(0, 0, 0), saucer=True, color='#F6F1E6'):
    x, y, z = at
    c = mat('lattecup' + color, color, 0.2, 0.0, 0.6)
    if saucer:
        cyl(0.24, 0.025, (x, y, z + 0.013), c, bev=0.012); torus(0.215, 0.014, (x, y, z + 0.03), c)
        cyl(0.012, 0.2, (x + 0.05, y - 0.19, z + 0.045), mat('spoon', '#D9D9DE', 0.2, 0.0, 0.6), rot=(0, 90, 18), bev=0.004)
    cup(0.1, 0.155, 0.16, (x, y, z + 0.02), c, 0.016)
    cyl(0.142, 0.012, (x, y, z + 0.155), mat('coffee', '#B4753F', 0.25, 0.0, 0.4), bev=0.0)
    foam = mat('foam', '#FFF1DC', 0.5, 0.2)
    # a cat's face in the milk foam
    ball(1.0, (x, y - 0.008, z + 0.163), foam, scale=(0.078, 0.066, 0.006))
    for sx in (-1, 1):
        slab([(x + sx * 0.072, y + 0.02), (x + sx * 0.062, y + 0.09), (x + sx * 0.012, y + 0.05)], 0.006, foam, z + 0.16)
        ball(1.0, (x + sx * 0.03, y + 0.004, z + 0.169), mat('coffeeeye', '#6B3E26', 0.4), scale=(0.009, 0.013, 0.004))
    ball(1.0, (x, y - 0.016, z + 0.169), mat('coffeeeye', '#6B3E26', 0.4), scale=(0.009, 0.006, 0.004))
    torus(0.062, 0.018, (x - 0.19, y, z + 0.1), c, rot=(90, 0, 0))


def croissant(at=(0, 0, 0), s=1.0, plate=True, turn=0.0):
    x, y, z = at
    if plate:
        p = mat('plate', '#BFE3DC', 0.2, 0.0, 0.6)
        cyl(0.31 * s, 0.03, (x, y, z + 0.016), p, bev=0.014); torus(0.285 * s, 0.018, (x, y, z + 0.036), p)
    c = mat('pastry', '#D98E3F', 0.38, 0.0, 0.35)
    nz = noise(c, 14.0, 5.0); tint_by(c, nz.outputs['Fac'], '#B9661F', '#F2BE6B'); bump(c, nz.outputs['Fac'], 0.25, 0.01)
    for k in range(9):
        a = math.radians(turn + 200 + k * 17.5); t = abs(k - 4) / 4.0
        r = 0.19 * s; w = (0.098 - 0.056 * t * t) * s
        o = ball(1.0, (0, 0, 0), c, scale=(0.034 * s + 0.004, w, w * 0.86))
        o.rotation_euler = (0, 0, a + math.pi / 2 * 0 + 0.0); o.rotation_euler[2] = a + math.pi / 2
        o.location = (x + math.cos(a) * r, y + math.sin(a) * r + 0.1 * s, z + 0.04 + w * 0.8)


def cafe_table():
    w = wood('cafewood', '#C98E58', '#8A5530')
    cyl(0.78, 0.07, (0, 0, 0.62), w, bev=0.03)
    rim = mat('caferim', '#7A4A2E', 0.4, 0.0, 0.3); torus(0.775, 0.03, (0, 0, 0.62), rim)
    cyl(0.07, 0.6, (0, 0, 0.3), rim); cyl(0.36, 0.05, (0, 0, 0.03), rim)
    latte((-0.28, 0.16, 0.655)); croissant((0.26, -0.18, 0.655), 0.95, True, 20)
    v = mat('budvase', '#F2A7A0', 0.25, 0.0, 0.5); cup(0.05, 0.06, 0.15, (0.24, 0.34, 0.655), v, 0.012)
    fl = mat('budflower', '#FFD45E', 0.5, 0.3)
    for k in range(6):
        a = k / 6 * 2 * math.pi; ball(1.0, (0.24 + math.cos(a) * 0.055, 0.34 + math.sin(a) * 0.055, 0.87), mat('budpetal', '#FFF8F0', 0.5, 0.3), scale=(0.038, 0.038, 0.014))
    ball(0.03, (0.24, 0.34, 0.88), fl)


def cafe_stool(color, name):
    leg = mat('stoolleg', '#8A5A38', 0.45, 0.0, 0.2)
    for k in range(4):
        a = math.radians(45 + 90 * k); cyl(0.03, 0.42, (math.cos(a) * 0.25, math.sin(a) * 0.25, 0.21), leg)
    f = fabric('stool' + name, color)
    ball(1.0, (0, 0, 0.45), f, scale=(0.37, 0.37, 0.1)); torus(0.34, 0.022, (0, 0, 0.44), mat('piping' + name, '#FFF3E0', 0.7, 0.4))
    ball(0.028, (0, 0, 0.55), mat('stoolbutton' + name, '#FFF3E0', 0.6, 0.3))


def cake_stand():
    st = mat('cakestand', '#F6D3DD', 0.18, 0.0, 0.7)
    cyl(0.07, 0.2, (0, 0, 0.1), st); cyl(0.42, 0.03, (0, 0, 0.21), st, bev=0.014); torus(0.41, 0.02, (0, 0, 0.225), st)
    sponge = mat('sponge', '#FFF4E4', 0.55, 0.3); cyl(0.29, 0.18, (0, 0, 0.32), sponge, bev=0.045)
    drip = mat('drip', '#F48FB1', 0.3, 0.0, 0.5); cyl(0.27, 0.04, (0, 0, 0.42), drip, bev=0.018)
    r = random.Random(3)
    for k in range(8):
        a = k / 8 * 2 * math.pi
        ball(1.0, (math.cos(a) * 0.205, math.sin(a) * 0.205, 0.455), mat('cream', '#FFFDF8', 0.5, 0.3), scale=(0.05, 0.05, 0.036))
        ball(0.031, (math.cos(a) * 0.205, math.sin(a) * 0.205, 0.5), mat('strawb', '#E0344A', 0.3, 0.0, 0.5))
    ink = mat('choco', '#6B3E26', 0.4)
    # a chocolate paw in the middle
    ball(1.0, (0, -0.025, 0.442), ink, scale=(0.058, 0.046, 0.01))
    for sx, sy in ((-0.062, 0.03), (-0.022, 0.058), (0.022, 0.058), (0.062, 0.03)): ball(1.0, (sx, sy, 0.442), ink, scale=(0.019, 0.022, 0.009))


def cat_tree():
    base = fabric('treebase', '#F3E3CC'); rope = mat('sisal', '#D9B98A', 0.9, 0.3)
    nt = noise(rope, 40.0, 4.0); bump(rope, nt.outputs['Fac'], 0.5, 0.02)
    box((0.95, 0.95, 0.08), (0, 0, 0.04), base, bev=0.04)
    cyl(0.09, 0.7, (-0.2, 0.15, 0.4), rope); cyl(0.09, 0.4, (0.25, -0.2, 0.25), rope)
    teal = fabric('treeteal', '#7CCBBE'); cream = fabric('treecream', '#FFF6E8')
    cyl(0.34, 0.07, (-0.2, 0.15, 0.78), base, bev=0.03); torus(0.29, 0.07, (-0.2, 0.15, 0.84), teal); ball(1.0, (-0.2, 0.15, 0.82), cream, scale=(0.27, 0.27, 0.05))
    cyl(0.29, 0.06, (0.25, -0.2, 0.47), base, bev=0.03); ball(1.0, (0.25, -0.2, 0.5), fabric('treepink', '#F6B5C4'), scale=(0.25, 0.25, 0.05))
    ball(0.055, (0.42, 0.25, 0.2), mat('pompom', '#F2C14E', 0.9, 0.9)); tube([Vector((0.1, 0.3, 0.76)), Vector((0.3, 0.3, 0.5)), Vector((0.42, 0.25, 0.25))], 0.008, cream)


def bean_sack():
    s = fabric('burlap', '#C9A26B', 0.3, 0.95, 0.5, 90.0)
    ball(1.0, (0, 0, 0.17), s, scale=(0.36, 0.33, 0.2)); torus(0.225, 0.055, (0, 0, 0.33), s)
    b = mat('bean', '#5B3420', 0.3, 0.0, 0.4); r = random.Random(8)
    cyl(0.21, 0.04, (0, 0, 0.32), b)
    for k in range(70):
        a = r.uniform(0, 6.283); d = math.sqrt(r.random()) * 0.2
        o = ball(1.0, (0, 0, 0), b, scale=(0.034, 0.023, 0.017), segs=16); o.location = (math.cos(a) * d, math.sin(a) * d, 0.35 + r.uniform(0, 0.02)); o.rotation_euler = (r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(0, 6))


# ================================================================== snowy balcony
def snow_mat():
    if 'snow' in bpy.data.materials: return bpy.data.materials['snow']
    m = mat('snow', '#F4F9FF', 0.55, 0.5, 0.0, 0.3); nz = noise(m, 9.0, 8.0); bump(m, nz.outputs['Fac'], 0.18, 0.03); return m


def snow_pile(seed):
    r = random.Random(seed); s = snow_mat()
    for k in range(7):
        a = r.uniform(0, 6.283); d = r.uniform(0.0, 0.42)
        o = ball(1.0, (0, 0, 0), s); q = r.uniform(0.2, 0.42) * (1 - d * 0.7)
        o.scale = (q * r.uniform(1.0, 1.5), q * r.uniform(0.8, 1.2), q * 0.42); o.location = (math.cos(a) * d * 1.3, math.sin(a) * d, 0.02)


def snowman():
    s = snow_mat()
    ball(0.42, (0, -0.02, 0.3), s); ball(0.3, (0, 0.2, 0.72), s)
    ink = mat('coal', '#33282C', 0.5)
    for sx in (-1, 1):
        slab([(sx * 0.27, 0.32), (sx * 0.25, 0.56), (sx * 0.07, 0.45)], 0.12, s, 0.76, 0.03)
        slab([(sx * 0.235, 0.36), (sx * 0.225, 0.5), (sx * 0.12, 0.44)], 0.02, mat('snowear', '#F6A9B8', 0.6), 0.885)
        ball(0.032, (sx * 0.1, 0.17, 0.995), ink)
        for k in (-1, 1): tube([Vector((sx * 0.16, 0.1 + k * 0.012, 0.95)), Vector((sx * 0.34, 0.09 + k * 0.05, 0.86))], 0.007, ink)
    ball(1.0, (0, 0.11, 1.01), mat('snownose', '#F2807F', 0.4), scale=(0.032, 0.024, 0.02))
    sc = knit('snowscarf', '#E0455A', '#A82A3E')
    torus(0.27, 0.075, (0, 0.05, 0.55), sc, scale=(1, 0.95, 1)); box((0.13, 0.34, 0.05), (0.2, -0.22, 0.6), sc, rot=(30, 0, 12), bev=0.02)
    for y in (-0.14, -0.27): ball(0.032, (0, y, 0.67 + y * 0.3), ink)


def fir_pot():
    pot(0.27, 0.26, '#C96F4A', name='firpot')
    g = mat('firgreen', '#3F8A5C', 0.7, 0.3); s = snow_mat(); r = random.Random(4)
    for ring, (rad, z, n) in enumerate(((0.62, 0.42, 13), (0.47, 0.66, 11), (0.31, 0.9, 9), (0.15, 1.1, 6))):
        for k in range(n):
            a = (k + ring * 0.5) / n * 2 * math.pi
            o = ball(1.0, (0, 0, 0), g, scale=(rad * 0.5, 0.085, 0.06)); o.location = (math.cos(a) * rad * 0.5, math.sin(a) * rad * 0.5, z); o.rotation_euler = (0, 0.32, a)
            if (k + ring) % 2 == 0:
                q = ball(1.0, (0, 0, 0), s, scale=(rad * 0.17, 0.062, 0.03)); q.location = (math.cos(a) * rad * 0.76, math.sin(a) * rad * 0.76, z + 0.0); q.rotation_euler = (0, 0.32, a)
    cols = ['#FFC93C', '#FF6F8E', '#6FC3F2', '#FF9F5A']
    for k in range(15):
        t = k / 14; a = t * 6.283 * 2.6; rad = 0.52 * (1 - t) + 0.05
        ball(0.036, (math.cos(a) * rad, math.sin(a) * rad, 0.55 + t * 0.55), mat('firlight%d' % (k % 4), cols[k % 4], 0.2, 0.0, 0.7))
    st = mat('firstar', '#FFD03A', 0.25, 0.0, 0.6); pts = []
    for k in range(10):
        a = math.pi / 2 + k * math.pi / 5; q = 0.14 if k % 2 == 0 else 0.062; pts.append((math.cos(a) * q, math.sin(a) * q))
    slab(pts, 0.05, st, 1.2, 0.012)


def mittens():
    c = knit('mitten', '#5AA9D6', '#35749E'); w = knit('mittencuff', '#FFF6EA', '#D9CBB8')
    for sx, rz in ((-1, 14), (1, -26)):
        cx = sx * 0.2
        o = ball(1.0, (cx, 0.06, 0.07), c, scale=(0.13, 0.19, 0.07)); t = ball(1.0, (cx - sx * 0.12, 0.0, 0.06), c, scale=(0.05, 0.095, 0.05), rot=(0, 0, sx * 34))
        b = box((0.24, 0.11, 0.13), (cx, -0.15, 0.07), w, bev=0.05)
    tube([Vector((-0.2, -0.2, 0.05)), Vector((-0.08, -0.36, 0.03)), Vector((0.1, -0.3, 0.03)), Vector((0.2, -0.2, 0.05))], 0.012, w)


def snow_planter():
    w = wood('planterwood', '#A9744A', '#6E4526'); s = snow_mat()
    box((1.5, 0.4, 0.3), (0, 0, 0.15), w, bev=0.03)
    ball(1.0, (0, 0, 0.28), s, scale=(0.74, 0.18, 0.08))
    r = random.Random(12); g = mat('hollyleaf', '#3E8E62', 0.4, 0.0, 0.3); b = mat('berry', '#E0344A', 0.2, 0.0, 0.7)
    for k in range(9):
        x = -0.6 + k * 0.15
        for j in range(3):
            o = ball(1.0, (0, 0, 0), g, scale=(0.1, 0.045, 0.016)); o.location = (x + r.uniform(-.04, .04), r.uniform(-.12, .12), 0.37); o.rotation_euler = (r.uniform(-.4, .4), r.uniform(-.3, .3), r.uniform(0, 6.28))
        ball(0.034, (x + r.uniform(-.04, .04), r.uniform(-.09, .09), 0.4), b)
        if k % 2 == 0: ball(1.0, (x, r.uniform(-.06, .06), 0.41), s, scale=(0.075, 0.055, 0.025))


def sled():
    w = wood('sledwood', '#D08A4E', '#8A5530'); red = mat('sledred', '#D9485A', 0.3, 0.0, 0.5)
    for x in (-0.2, 0.0, 0.2): box((0.17, 1.15, 0.045), (x, 0, 0.24), w, bev=0.018)
    for y in (-0.38, 0.3): box((0.68, 0.09, 0.05), (0, y, 0.2), red, bev=0.015)
    for sx in (-1, 1): tube([Vector((sx * 0.32, -0.6, 0.04)), Vector((sx * 0.32, 0.4, 0.04)), Vector((sx * 0.32, 0.66, 0.14)), Vector((sx * 0.26, 0.74, 0.27))], 0.028, red)
    tube([Vector((-0.26, 0.74, 0.27)), Vector((0, 0.79, 0.29)), Vector((0.26, 0.74, 0.27))], 0.028, red)
    tube([Vector((-0.2, 0.75, 0.27)), Vector((-0.1, 1.0, 0.05)), Vector((0.22, 0.98, 0.03)), Vector((0.2, 0.75, 0.27))], 0.012, mat('sledrope', '#EADBC2', 0.8, 0.4))
    s = snow_mat(); ball(1.0, (0.08, -0.42, 0.27), s, scale=(0.2, 0.11, 0.045))


# ================================================================== the list
PLACES = {
    'den': [
        ('armchair', armchair), ('sidetable', sidetable), ('succulent', succulent), ('cactus', cactus),
        ('knitbasket', knit_basket), ('monstera', monstera), ('catbed', catbed), ('pouf', pouf),
        ('yarn', yarnball), ('mouse', mouse), ('slipper', slipper), ('books', lambda: books(3)), ('books4', lambda: books(4)),
    ],
    'bedroom': [
        ('nightstand', nightstand), ('teddy', teddy), ('yarnblue', lambda: yarnball('#7FB3E8', 'blue')),
        ('roundrug', roundrug), ('pillow_a', lambda: pillow('#FFFDF8', '#A8D8F0', 'a')), ('pillow_b', lambda: pillow('#FFF1D9', '#FFC2D4', 'b')),
    ],
    'beach': [
        ('castle', castle), ('beachball', beachball), ('surfboard', surfboard), ('deckchair', deckchair), ('crab', crab),
        ('starfish_a', lambda: starfish('#E8543E', '#F7B9A8', 'a')), ('starfish_b', lambda: starfish('#F28C3D', '#FFD9A8', 'b')),
        ('starfish_c', lambda: starfish('#6C7FD8', '#C9D2F7', 'c')),
        ('shell_a', lambda: scallop('#FFC9B8', '#F59A8A', 'a')), ('shell_b', lambda: scallop('#FFE6B8', '#F2B860', 'b')),
        ('bucket', bucket), ('melon', melon),
    ],
    'picnic': [
        ('basket', picnic_basket), ('pitcher', pitcher), ('teapot', teapot),
        ('cupcake_a', lambda: cupcake('#F7A8C4', '#7FC4E8', 'cherry', 'a')), ('cupcake_b', lambda: cupcake('#B8E6CF', '#F7C6A8', 'sprinkles', 'b')),
        ('apple_red', lambda: apple('#D7263D', '#A81C2E', 'red')), ('apple_green', lambda: apple('#8CC63F', '#5E9A2A', 'green')),
        ('sunhat', sunhat), ('daisies_a', lambda: daisies(1)), ('daisies_b', lambda: daisies(2)), ('daisies_c', lambda: daisies(3)),
        ('bush_a', lambda: bush(1)), ('bush_b', lambda: bush(2, '#F48FB1')),
    ],
    'tatami': [
        ('lowtable', lowtable), ('zabuton_a', lambda: zabuton('#3E5C8A', '#E8B44C', 'a')), ('zabuton_b', lambda: zabuton('#C8566A', '#F2D27A', 'b')),
        ('bonsai', bonsai), ('fan', fan), ('blossom', blossom), ('andon', andon),
    ],
    'cafe': [
        ('cafetable', cafe_table), ('stool_a', lambda: cafe_stool('#F2A65E', 'a')), ('stool_b', lambda: cafe_stool('#7CCBBE', 'b')), ('latte', latte),
        ('croissant', croissant), ('cakestand', cake_stand), ('cattree', cat_tree), ('beansack', bean_sack),
    ],
    'balcony': [
        ('snowman', snowman), ('firpot', fir_pot), ('mittens', mittens), ('planter', snow_planter), ('sled', sled),
        ('snowpile_a', lambda: snow_pile(1)), ('snowpile_b', lambda: snow_pile(5)),
    ],
    'cabin': [
        ('firewood', firewood), ('cocoa', cocoa), ('fireplace', fireplace),
    ],
    'camp': [
        ('kettle', kettle), ('marshmallow', marshmallow), ('campchair_a', lambda: campchair('#E8833A', 'a')),
        ('campchair_b', lambda: campchair('#4C8A6A', 'b')), ('logseat', logseat), ('sleepingbag', sleepingbag),
        ('backpack', backpack), ('stumpcocoa', stumpcocoa),
        ('pine_a', lambda: pine(1, 5, 1.0)), ('pine_b', lambda: pine(2, 6, 1.1)), ('pine_c', lambda: pine(3, 5, 0.9)),
        ('fern_a', lambda: fern(1)), ('fern_b', lambda: fern(2)), ('rock_a', lambda: mossyrock(1)), ('rock_b', lambda: mossyrock(7)),
        ('mushroom_a', lambda: mushroom('#D7263D', True, 'a')), ('mushroom_b', lambda: mushroom('#B07A48', False, 'b')),
        ('pinecone', pinecone), ('firepit', firepit), ('clearing', clearing), ('tent', tent),
    ],
}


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

failed = []
for place, props in PLACES.items():
    if PLACES_WANTED and place not in PLACES_WANTED: continue
    out = os.path.join(work, 'out', place)
    os.makedirs(out, exist_ok=True)
    sizes = []
    for name, build in props:
        if ONLY and name not in ONLY: continue
        for o in list(scene.objects):
            if o.name not in keep: bpy.data.objects.remove(o, do_unlink=True)
        try:
            build()
        except Exception as e:
            import traceback; traceback.print_exc()
            failed.append(place + '/' + name); print('FAILED', place, name, e, flush=True)
            continue
        dg = bpy.context.evaluated_depsgraph_get()
        lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
        tilt = TILT.get(name) if 'TILT' in globals() else None
        up = Vector((0, math.sin(math.radians(tilt)), math.cos(math.radians(tilt)))) if tilt else None
        hv = 0.0
        for o in scene.objects:
            if o.name in keep or o.type not in ('MESH', 'CURVE') or o.hide_render: continue
            oe = o.evaluated_get(dg)
            me = oe.to_mesh()
            mw = oe.matrix_world
            for v in me.vertices:
                w = mw @ v.co
                lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z))); hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
                if up is not None: hv = max(hv, abs(w.dot(up)))
            oe.to_mesh_clear()
        if tilt:
            # seen from the game camera's angle: frame what that camera sees, centred on the prop's foot
            half = max(abs(lo.x), abs(hi.x), hv) + 0.3
            cam_o.rotation_euler = (math.radians(90.0 - tilt), 0, 0)
            fwd = Vector((0, math.cos(math.radians(tilt)), -math.sin(math.radians(tilt))))
            cam_o.location = -fwd * 20.0
        else:
            half = max(abs(lo.x), abs(hi.x), abs(lo.y), abs(hi.y)) + 0.18 + 0.22 * min(hi.z, 1.5)
            cam_o.location = (0, 0, 12); cam_o.rotation_euler = (0, 0, 0)
        res = int(math.ceil(2 * half * PPU / 4.0)) * 4
        res = min(res, 1600 if not FAST else 400)
        cam.ortho_scale = max(res / PPU, 2 * half) if res >= 1600 else res / PPU
        scene.render.resolution_x = scene.render.resolution_y = res
        scene.render.filepath = os.path.join(out, name + '.png')
        bpy.ops.render.render(write_still=True)
        sizes.append('%s %.4f' % (name, cam.ortho_scale) + (' %.4f' % (1.0 / math.sin(math.radians(tilt))) if tilt else ''))
        print('prop', place, name, res, 'px', '%.2f units' % cam.ortho_scale, flush=True)
    if sizes:
        with open(os.path.join(out, 'sizes.txt'), 'a' if ONLY else 'w') as f:
            f.write('\n'.join(sizes) + '\n')
print('failed:', failed)
print('rendered')
