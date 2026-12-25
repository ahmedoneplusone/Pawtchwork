# Blender (Cycles): the light that falls on the floor round the blanket, baked as greyscale "stamps".
# Each stamp is a straight-down picture of a white floor lit by one light through the things in its way (a window
# frame and a curtain, a houseplant, a lattice and bamboo, a fireplace, a ring of stones, a lantern, a tree), divided
# by the same floor with nothing in the way. So it holds only the light that gets through: 1 = full light, 0 = all of
# it blocked, with real soft edges (a shadow gets softer the further it falls from what casts it). The game adds the
# fall-off and the brightness. Sun stamps are lit from the upper right (the game mirrors them for the morning).
# 1 Blender unit = 1 game unit; Blender +Y = up the screen; every stamp is centred on the origin.
# Output: out/light/<name>.png (8-bit, grey in RGB) and out/light/sizes.txt (name, width in units).
# lights.txt (optional) lists the stamps to render; fast.flag gives quick low-quality renders.
import bpy, bmesh, sys, os, math, random, zlib, struct
import numpy as np
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
work = argv[0]

# the props' helpers (props.py up to its list): the real monstera casts the houseplant's shadow
_src = open(os.path.join(work, 'props.py'), encoding='utf-8').read()
exec(_src.split('# ================================================================== the list')[0], globals())

FAST = os.path.exists(os.path.join(work, 'fast.flag'))
WANT = open(os.path.join(work, 'lights.txt')).read().split() if os.path.exists(os.path.join(work, 'lights.txt')) else None
OUT = os.path.join(work, 'out', 'light')
TMP = os.path.join(work, 'out', 'light_tmp')
os.makedirs(OUT, exist_ok=True); os.makedirs(TMP, exist_ok=True)
scene = bpy.context.scene

# afternoon sun from the upper right, as in the den picture the game's look came from
SUN_ROOM = Vector((0.45, 0.6, 1.0)).normalized()


# ------------------------------------------------------------------ output
def write_png(path, a):
    """a: rows x cols, 0..1, row 0 = top. Written as 8-bit RGB with r = g = b (Unity reads it the same everywhere)."""
    h, w = a.shape
    g = (np.clip(a, 0.0, 1.0) * 255.0 + 0.5).astype(np.uint8)
    rgb = np.repeat(g[:, :, None], 3, axis=2)
    raw = b''.join(b'\x00' + rgb[y].tobytes() for y in range(h))

    def chunk(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    with open(path, 'wb') as f: f.write(png)


def render_linear(tag, res):
    scene.render.resolution_x = scene.render.resolution_y = res
    path = os.path.join(TMP, tag + '.exr')
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path, check_existing=False)
    n = len(img.pixels); ch = img.channels
    px = np.empty(n, dtype=np.float32); img.pixels.foreach_get(px)
    w, h = img.size[0], img.size[1]
    bpy.data.images.remove(img)
    a = px.reshape(h, w, ch)[:, :, :3].mean(axis=2)
    return a[::-1]          # Blender rows start at the bottom


# ------------------------------------------------------------------ scene: a white floor, a straight-down camera
def white():
    m = bpy.data.materials.new('white'); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    d = nt.nodes.new('ShaderNodeBsdfDiffuse'); d.inputs['Color'].default_value = (1, 1, 1, 1)
    o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(d.outputs['BSDF'], o.inputs['Surface'])
    return m


def dark(name='occ'):
    return mat(name, '#333333', 0.9, 0.0, 0.0, 0.0)


def sheer(name, transmit, stripes=0.0, freq=14.0):
    """A thin cloth that lets `transmit` of the light through (stripes: gathered folds, denser in bands)."""
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    tr = nt.nodes.new('ShaderNodeBsdfTransparent')
    df = nt.nodes.new('ShaderNodeBsdfDiffuse')
    mix = nt.nodes.new('ShaderNodeMixShader')
    if stripes > 0:
        tc = nt.nodes.new('ShaderNodeTexCoord')
        wv = nt.nodes.new('ShaderNodeTexWave'); wv.wave_type = 'BANDS'; wv.bands_direction = 'X'
        wv.inputs['Scale'].default_value = freq; wv.inputs['Distortion'].default_value = 1.5
        mr = nt.nodes.new('ShaderNodeMapRange')
        mr.inputs['To Min'].default_value = 1 - transmit - stripes; mr.inputs['To Max'].default_value = 1 - transmit + stripes
        nt.links.new(tc.outputs['Object'], wv.inputs['Vector']); nt.links.new(wv.outputs['Fac'], mr.inputs['Value'])
        nt.links.new(mr.outputs['Result'], mix.inputs['Fac'])
    else:
        mix.inputs['Fac'].default_value = 1 - transmit
    nt.links.new(tr.outputs['BSDF'], mix.inputs[1]); nt.links.new(df.outputs['BSDF'], mix.inputs[2])
    nt.links.new(mix.outputs['Shader'], out.inputs['Surface'])
    return m


bpy.ops.mesh.primitive_plane_add(size=400, location=(0, 0, 0))
floor = bpy.context.active_object; floor.name = 'Floor'; floor.data.materials.append(white())
cam = bpy.data.cameras.new('Cam'); cam.type = 'ORTHO'; cam.clip_end = 200
cam_o = bpy.data.objects.new('Cam', cam); scene.collection.objects.link(cam_o); scene.camera = cam_o
cam_o.location = (0, 0, 80); cam_o.rotation_euler = (0, 0, 0)
world = bpy.data.worlds.new('W'); world.use_nodes = True; scene.world = world
world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.0
KEEP = {floor.name, cam_o.name}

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
scene.cycles.samples = 64 if FAST else 256
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 0             # direct light only: the stamp is just what reaches the floor
scene.cycles.diffuse_bounces = 0
scene.cycles.transparent_max_bounces = 32
scene.view_settings.view_transform = 'Standard'
scene.view_settings.look = 'None'
scene.render.film_transparent = False
scene.render.image_settings.file_format = 'OPEN_EXR'
scene.render.image_settings.color_mode = 'RGB'
scene.render.image_settings.color_depth = '32'


def clear():
    for o in list(scene.objects):
        if o.name not in KEEP: bpy.data.objects.remove(o, do_unlink=True)


def sun(d, angle_deg, energy=3.0):
    l = bpy.data.lights.new('Sun', 'SUN'); l.energy = energy; l.angle = math.radians(angle_deg)
    o = bpy.data.objects.new('Sun', l); scene.collection.objects.link(o)
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector(d).normalized().to_track_quat('Z', 'Y')
    return o


def point(loc, radius, power=200.0):
    l = bpy.data.lights.new('Pt', 'POINT'); l.energy = power
    try: l.shadow_soft_size = radius
    except Exception: l.radius = radius
    o = bpy.data.objects.new('Pt', l); scene.collection.objects.link(o); o.location = loc
    try: o.visible_camera = False
    except Exception: pass
    return o


def frame_to_sun(d, dist):
    """An empty square to the sun ray through the origin, `dist` units toward the sun: its x runs level across the
    ray, its y up the window, its -z faces the room."""
    e = bpy.data.objects.new('Window', None); scene.collection.objects.link(e)
    dn = Vector(d).normalized()
    e.location = dn * dist
    e.rotation_mode = 'QUATERNION'; e.rotation_quaternion = dn.to_track_quat('Z', 'Y')
    return e


def slab(parent, cx, cy, sx, sy, cz=0.0, t=0.04, m=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(cx, cy, cz)); o = bpy.context.active_object
    o.scale = (sx, sy, t); o.parent = parent
    o.data.materials.append(m or OCC)
    return o


def window(parent, cols, rows, pw, ph, bar, frame=0.0, wall=40.0):
    """cols x rows panes of pw x ph split by bars `bar` wide, a frame round them, and a wall round that."""
    W = cols * pw + (cols - 1) * bar + 2 * frame; H = rows * ph + (rows - 1) * bar + 2 * frame
    for i in range(1, cols):
        slab(parent, -W / 2 + frame + i * pw + (i - 0.5) * bar, 0, bar, H)
    for j in range(1, rows):
        slab(parent, 0, -H / 2 + frame + j * ph + (j - 0.5) * bar, W, bar)
    if frame > 0:
        slab(parent, -W / 2 + frame / 2, 0, frame, H); slab(parent, W / 2 - frame / 2, 0, frame, H)
        slab(parent, 0, -H / 2 + frame / 2, W, frame); slab(parent, 0, H / 2 - frame / 2, W, frame)
    slab(parent, -W / 2 - wall / 2, 0, wall, H + 2 * wall); slab(parent, W / 2 + wall / 2, 0, wall, H + 2 * wall)
    slab(parent, 0, -H / 2 - wall / 2, W + 0.01, wall); slab(parent, 0, H / 2 + wall / 2, W + 0.01, wall)
    return W, H


def mesh_obj(name, verts, faces, m, parent=None):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    o = bpy.data.objects.new(name, me); scene.collection.objects.link(o)
    me.materials.append(m)
    if parent is not None: o.parent = parent
    return o


def drape(parent, x0, x1, y0, y1, z, folds, depth, m, taper=0.0):
    """A gathered curtain hanging in the window's plane: pleats `depth` deep, `folds` of them; taper > 0 ties it back
    (narrower toward the bottom)."""
    nx, ny = max(24, folds * 8), 24
    verts, faces = [], []
    for j in range(ny + 1):
        t = j / ny; y = y1 + (y0 - y1) * t
        w0 = x0; w1 = x1 + (x0 - x1) * taper * t
        for i in range(nx + 1):
            u = i / nx
            verts.append((w0 + (w1 - w0) * u, y, z + depth * math.sin(u * folds * 2 * math.pi)))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    return mesh_obj('Curtain', verts, faces, m, parent)


def leaf_cloud(name, leaves, m, sides=7):
    """Many flat leaves as one mesh. Each leaf: (centre, along, normal, length, width)."""
    verts, faces = [], []
    for c, al, nr, ln, wd in leaves:
        al = Vector(al).normalized(); nr = Vector(nr).normalized()
        side = nr.cross(al)
        if side.length < 1e-4: side = nr.orthogonal()
        side.normalize(); al = side.cross(nr).normalized()
        k = len(verts)
        for s in range(sides):
            a = 2 * math.pi * s / sides
            # a pointed oval: fuller toward the stalk, narrowing to the tip (+along)
            u = math.cos(a); v = math.sin(a) * (1 - 0.3 * u)
            p = Vector(c) + al * (u * ln * 0.5) + side * (v * wd * 0.5)
            verts.append(tuple(p))
        faces.append(tuple(range(k, k + sides)))
    return mesh_obj(name, verts, faces, m)


def rand_dir(r):
    while True:
        v = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))
        if 0.05 < v.length <= 1: return v.normalized()


OCC = dark()
LEAF = dark('leafocc')


# ------------------------------------------------------------------ the stamps
def st_window():
    """Living room and bedroom: one big window throws its panes across the floor, a sheer curtain gathered on its
    left side (the same window as the den picture the look came from)."""
    s = sun(SUN_ROOM, 3.0)
    e = frame_to_sun(SUN_ROOM, 9.0)
    W, H = window(e, 6, 6, 1.59, 1.59, 0.26, frame=0.0)
    drape(e, -W / 2 - 0.3, -W / 2 + 1.55, -H / 2 - 0.4, H / 2 + 0.4, -0.25, 5, 0.12, sheer('voile', 0.45, 0.12, 9.0), taper=0.35)
    return [s]


def st_plant():
    """The monstera by the window: its leaves and pot break into the window light (same sun)."""
    s = sun(SUN_ROOM, 3.0)
    monstera()
    return [s]


def st_lattice():
    """Tatami room, window one: a shoji lattice (kumiko) with bamboo leaves swaying outside."""
    d = Vector((0.5, 0.7, 0.75)).normalized()
    s = sun(d, 0.8)
    e = frame_to_sun(d, 7.0)
    W, H = window(e, 3, 5, 0.66, 0.5, 0.07, frame=0.12)
    bamboo(e, 2.6, W, H, 7)
    return [s]


def st_marumado():
    """Tatami room, window two: a round window (marumado) with a light lattice, bamboo outside."""
    d = Vector((0.5, 0.7, 0.75)).normalized()
    s = sun(d, 0.8)
    e = frame_to_sun(d, 7.0)
    R, n = 1.25, 96
    verts, faces = [], []
    for k in range(n):
        a = 2 * math.pi * k / n
        verts.append((R * math.cos(a), R * math.sin(a), 0)); verts.append((40 * math.cos(a), 40 * math.sin(a), 0))
    for k in range(n):
        a, b = 2 * k, 2 * ((k + 1) % n)
        faces.append((a, b, b + 1, a + 1))
    mesh_obj('Wall', verts, faces, OCC, e)
    for x in (-0.42, 0.42): slab(e, x, 0, 0.06, 2 * R)
    slab(e, 0, 0.3, 2 * R, 0.06)
    bamboo(e, 2.8, 2 * R, 2 * R, 11)
    return [s]


def bamboo(e, out, W, H, seed):
    """Bamboo outside a window (in the window's frame, `out` units further toward the sun): two culms and sprays of
    long thin leaves, mostly across the upper part of the opening."""
    r = random.Random(seed)
    for cx in (r.uniform(-0.7, -0.2) * W, r.uniform(0.25, 0.6) * W):
        bpy.ops.mesh.primitive_cylinder_add(radius=0.045, depth=H * 3, location=(cx, 0, out), vertices=16)
        o = bpy.context.active_object; o.rotation_euler = (math.radians(90), 0, 0); o.parent = e
        o.data.materials.append(OCC)
    leaves = []
    for spray in range(9):
        base = Vector((r.uniform(-0.6, 0.6) * W, r.uniform(-0.1, 0.65) * H, out + r.uniform(-0.3, 0.3)))
        hang = r.uniform(-2.6, -0.6)                     # sprays droop to the sides
        for k in range(r.randint(4, 7)):
            ang = hang + r.uniform(-0.55, 0.55)
            al = Vector((math.cos(ang) * (1 if spray % 2 else -1), math.sin(ang), r.uniform(-0.2, 0.2)))
            ln = r.uniform(0.32, 0.5)
            c = base + al.normalized() * (ln * 0.55 + k * 0.03)
            nr = Vector((r.uniform(-0.3, 0.3), r.uniform(-0.3, 0.3), 1))
            leaves.append((c, al, nr, ln, ln * 0.2))
    o = leaf_cloud('Bamboo', leaves, LEAF)
    o.parent = e


def st_cabinwindow():
    """Cabin: a small two-by-three window with tied-back curtains and a little potted plant on the sill."""
    d = Vector((0.5, 0.65, 0.85)).normalized()
    s = sun(d, 2.2)
    e = frame_to_sun(d, 5.0)
    W, H = window(e, 2, 3, 0.74, 0.6, 0.1, frame=0.12)
    cm = sheer('gingham', 0.18, 0.1, 6.0)
    drape(e, -W / 2 - 0.2, -W / 2 + 0.55, -H / 2, H / 2 + 0.2, -0.2, 3, 0.07, cm, taper=0.75)
    drape(e, W / 2 + 0.2, W / 2 - 0.55, -H / 2, H / 2 + 0.2, -0.2, 3, 0.07, cm, taper=0.75)
    # the plant on the sill: a little pot and round leaves just inside the bottom of the window
    r = random.Random(5)
    leaves = []
    for k in range(14):
        a = r.uniform(0.4, 2.7)
        c = Vector((0.25 + math.cos(a) * r.uniform(0.05, 0.28), -H / 2 + 0.12 + math.sin(a) * r.uniform(0.08, 0.32), -0.3))
        leaves.append((c, (math.cos(a), math.sin(a), 0), (0, 0, 1), r.uniform(0.12, 0.17), r.uniform(0.1, 0.13)))
    o = leaf_cloud('SillPlant', leaves, LEAF); o.parent = e
    slab(e, 0.25, -H / 2 + 0.05, 0.22, 0.2, -0.3, 0.08)
    return [s]


def st_fireplace():
    """Cabin hearth: the fire sits back in the fireplace, so its light fans out across the floor in front, with the
    logs shading the hearth just in front of the fire. The fire is at the origin; the opening faces down the screen."""
    p = point((0, 0.05, 0.48), 0.15)
    # back wall, the two jambs and the lintel (the opening is 1.5 wide, the jambs reach 0.3 in front of the fire)
    box((3.2, 0.3, 1.6), (0, 0.55, 0.8), OCC, bev=0)
    box((0.7, 0.85, 1.6), (-1.1, 0.12, 0.8), OCC, bev=0)
    box((0.7, 0.85, 1.6), (1.1, 0.12, 0.8), OCC, bev=0)
    box((1.6, 0.85, 0.5), (0, 0.12, 1.25), OCC, bev=0)
    # logs on the grate, and the grate's front bars
    for (y, z, rz) in ((-0.06, 0.09, 4), (0.12, 0.09, -6), (0.04, 0.2, 9)):
        cyl(0.09, 1.0, (0, y, z), OCC, rot=(0, 90, rz), bev=0, verts=24)
    for x in (-0.45, -0.15, 0.15, 0.45):
        cyl(0.02, 0.22, (x, -0.2, 0.11), OCC, bev=0, verts=12)
    return [p]


def st_firering():
    """Campfire: the fire burns low inside a ring of stones; the stones shade a ring of ground round the pit and light
    streams out between them; the logs cross under the flames."""
    p = point((0, 0, 0.42), 0.15)
    r = random.Random(3)
    n = 11
    for k in range(n):
        a = 2 * math.pi * (k + r.uniform(-0.12, 0.12)) / n
        rr = 0.62 + r.uniform(-0.03, 0.04)
        sx, sy, sz = r.uniform(0.15, 0.19), r.uniform(0.11, 0.14), r.uniform(0.1, 0.13)
        ball(1.0, (math.cos(a) * rr, math.sin(a) * rr, sz * 0.8), OCC, scale=(sx, sy, sz), rot=(0, 0, math.degrees(a) + 90), segs=24)
    for (ang, z) in ((20, 0.07), (110, 0.07), (65, 0.17), (155, 0.17)):
        cyl(0.055, 0.85, (0, 0, z), OCC, rot=(0, 90, ang), bev=0, verts=16)
    return [p]


def st_lantern():
    """A camp lantern standing on the ground: four corner posts throw soft spokes, the base shades the ground
    under it."""
    p = point((0, 0, 0.34), 0.06)
    cyl(0.17, 0.06, (0, 0, 0.03), OCC, bev=0, verts=32)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box((0.02, 0.02, 0.4), (sx * 0.125, sy * 0.125, 0.26), OCC, bev=0)
    cyl(0.2, 0.08, (0, 0, 0.5), OCC, r2=0.05, bev=0, verts=32)
    return [p]


def st_canopy(seed, radius):
    """Picnic: the shade of a tree overhead, leaf clumps with sun flecks shining through between them. The canopy is
    placed so its shadow is centred on the origin."""
    d = Vector((0.3, 0.42, 1.0)).normalized()
    s = sun(d, 1.3)
    hc = 4.6
    c0 = Vector((d.x / d.z * hc, d.y / d.z * hc, hc))
    r = random.Random(seed)
    leaves = []
    clumps = int(95 * (radius / 3.4) ** 2)
    for k in range(clumps):
        while True:
            q = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))
            if q.length <= 1: break
        cc = c0 + Vector((q.x * radius, q.y * radius, q.z * 0.8))
        cr = r.uniform(0.3, 0.55)
        for j in range(r.randint(18, 28)):
            off = rand_dir(r) * cr * r.random() ** 0.5
            ln = r.uniform(0.2, 0.32)
            nr = Vector((r.uniform(-0.6, 0.6), r.uniform(-0.6, 0.6), 1))
            leaves.append((cc + off, rand_dir(r), nr, ln, ln * 0.55))
    leaf_cloud('Canopy', leaves, LEAF)
    # a few branches through it
    for k in range(5):
        a = r.uniform(0, 2 * math.pi)
        tip = c0 + Vector((math.cos(a) * radius * 0.85, math.sin(a) * radius * 0.85, r.uniform(-0.4, 0.3)))
        tube([c0 + Vector((0, 0, -0.6)), (c0 + tip) * 0.5 + Vector((0, 0, 0.2)), tip], 0.06, OCC)
    return [s]


STAMPS = [
    # name, width in units, resolution, builder
    ('window', 20.0, 1024, st_window),
    ('plant', 6.0, 512, st_plant),
    ('lattice', 8.0, 512, st_lattice),
    ('marumado', 8.0, 512, st_marumado),
    ('cabinwindow', 8.0, 512, st_cabinwindow),
    ('fireplace', 14.0, 1024, st_fireplace),
    ('firering', 18.0, 1024, st_firering),
    ('lantern', 8.0, 512, st_lantern),
    ('canopy_a', 11.0, 1024, lambda: st_canopy(1, 3.4)),
    ('canopy_b', 9.0, 768, lambda: st_canopy(2, 2.7)),
]

sizes = []
for name, size, res, build in STAMPS:
    if WANT and name not in WANT: continue
    clear()
    before = set(o.name for o in scene.objects)
    try:
        lights = build()
    except Exception as e:
        import traceback; traceback.print_exc(); print('FAILED', name, e, flush=True); continue
    lnames = set(l.name for l in lights)
    occ = [o for o in scene.objects if o.name not in before and o.name not in lnames and o.type != 'EMPTY']
    for o in occ:
        try: o.visible_camera = False
        except Exception: pass
    cam.ortho_scale = size
    r = res // 4 if FAST else res
    a = render_linear(name + '_a', r)
    for o in occ: o.hide_render = True
    b = render_linear(name + '_b', r)
    ratio = a / np.maximum(b, 1e-6 * float(b.max()))
    write_png(os.path.join(OUT, name + '.png'), ratio)
    sizes.append('%s %.3f' % (name, size))
    print('stamp', name, r, 'px', size, 'units', 'min %.3f mean %.3f' % (float(ratio.min()), float(np.clip(ratio, 0, 1).mean())), flush=True)

with open(os.path.join(OUT, 'sizes.txt'), 'a' if WANT else 'w') as f:
    f.write('\n'.join(sizes) + '\n')
print('rendered')
