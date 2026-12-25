# Blender: real 3D cats. Rounded bodies that fill their squares, a head that stands up, 3D ears, arms, legs, tail,
# and ball eyes whose pupils look at something. Run: blender -b -P scene4.py -- <workdir>
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix
work = sys.argv[sys.argv.index('--') + 1]; tex = os.path.join(work, 'tex')
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
def col(h): h = h.lstrip('#'); return tuple(((int(h[i:i+2], 16) / 255) ** 2.2) for i in (0, 2, 4)) + (1.0,)
_m = {}
def velvet(h):
    if h in _m: return _m[h]
    m = bpy.data.materials.new('V' + h); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = col(h); b.inputs['Roughness'].default_value = 1.0
    for k, v in (('Specular IOR Level', 0.0), ('Sheen Weight', 1.0), ('Sheen Roughness', 0.5)):
        if k in b.inputs: b.inputs[k].default_value = v
    n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 220.0
    bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = 0.25; bp.inputs['Distance'].default_value = 0.02
    nt.links.new(n.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], b.inputs['Normal'])
    _m[h] = m; return m
def shiny(h, emit=0.0):
    k = 'S' + h + str(emit)
    if k in _m: return _m[k]
    m = bpy.data.materials.new(k); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = col(h); b.inputs['Roughness'].default_value = 0.08
    if 'Coat Weight' in b.inputs: b.inputs['Coat Weight'].default_value = 1.0
    if emit > 0 and 'Emission Color' in b.inputs: b.inputs['Emission Color'].default_value = col(h); b.inputs['Emission Strength'].default_value = emit
    _m[k] = m; return m
def tex_mat(name, path, w, h, ox, oy, repeat=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); im = nt.nodes.new('ShaderNodeTexImage')
    im.image = bpy.data.images.load(path); im.extension = 'REPEAT' if repeat else 'EXTEND'
    mp.inputs['Location'].default_value = (-ox / w, -oy / h, 0.0); mp.inputs['Scale'].default_value = (1.0 / w, 1.0 / h, 1.0)
    nt.links.new(tc.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], im.inputs['Vector']); nt.links.new(im.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 0.95
    return m
def obj(name, bm, mat, voxel=0.0, smooth=0, sub=0):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob)
    if voxel > 0:
        r = ob.modifiers.new('R', 'REMESH'); r.mode = 'VOXEL'; r.voxel_size = voxel; r.use_smooth_shade = True
    if smooth > 0:
        s = ob.modifiers.new('S', 'SMOOTH'); s.factor = 0.9; s.iterations = smooth
    ob.data.materials.append(mat); return ob
def ball(bm, loc, scale, rot=None):
    M = Matrix.Translation(Vector(loc)) @ (rot if rot else Matrix.Identity(4)) @ Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
    bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=14, radius=1.0, matrix=M)
def box(bm, loc, half):
    bmesh.ops.create_cube(bm, size=2.0, matrix=Matrix.Translation(Vector(loc)) @ Matrix.Diagonal((half[0], half[1], half[2], 1.0)))
def chain(bm, pts, r0, r1, flat=1.0):
    n = len(pts) - 1
    for i in range(n):
        a, b = Vector(pts[i]), Vector(pts[i + 1]); steps = max(2, int((b - a).length / 0.03))
        for k in range(steps + 1):
            t = (i + k / steps) / n; r = r0 + (r1 - r0) * t
            ball(bm, a.lerp(b, k / steps), (r, r, r * flat))

class Frame:   # a square's own axes: right, forward (towards the head), up
    def __init__(self, cell, fwd):
        self.c = Vector((cell[0] + 0.5, cell[1] + 0.5, 0.0)); self.f = Vector((fwd[0], fwd[1], 0.0)); self.r = Vector((fwd[1], -fwd[0], 0.0))
    def p(self, a, b, z): return self.c + self.r * a + self.f * b + Vector((0, 0, z))
    def rot(self, tilt_side=0.0, tilt_fwd=0.0):
        yaw = math.atan2(-self.r.y, self.r.x) if False else math.atan2(self.r.y, self.r.x)
        return Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Rotation(tilt_side, 4, 'Y') @ Matrix.Rotation(tilt_fwd, 4, 'X')

def make_cat(name, cells, coat, belly, mark, eye, look, tabby=False, lids=0.0, brows=False, tongue=False, ear_in='#FF9FB6', paw=None, pupil=1.0):
    paw = paw or belly
    n = len(cells)
    hd = (cells[0][0] - cells[1][0], cells[0][1] - cells[1][1]) if n > 1 else (0, 1)
    H = Frame(cells[0], hd)
    # body: one round tube through the squares, like a long cushion roll, with rounded bends
    R = 0.43
    xs = sorted(set(c[0] for c in cells)); ys = sorted(set(c[1] for c in cells))
    curl = n == 4 and len(xs) == 2 and len(ys) == 2
    if curl:
        cs = [Vector((c[0] + 0.5, c[1] + 0.5, R * 0.94)) for c in cells]; mid = sum(cs, Vector()) / 4
        bm = bmesh.new(); chain(bm, cs + [cs[0]], R, R, 0.94); ball(bm, mid, (0.5, 0.5, 0.42))
        obj(name + '_body', bm, velvet(coat), 0.03, 8)
        pt = bmesh.new()
        ball(pt, cs[1] + Vector((0.05, 0.08, 0.3)), (0.3, 0.24, 0.12)); ball(pt, cs[2] + Vector((-0.1, 0.05, 0.31)), (0.22, 0.3, 0.12))
        obj(name + '_patch', pt, velvet(mark), 0.02, 3)
        pt = bmesh.new(); ball(pt, cs[3] + Vector((-0.12, -0.14, 0.26)), (0.3, 0.26, 0.14)); obj(name + '_patch2', pt, velvet('#4A3F4A'), 0.02, 3)
        o = [(c - mid) for c in cs]; tb = bmesh.new()
        chain(tb, [cs[2] + o[2] * 0.42 + Vector((0, 0, 0.12)), (cs[2] + cs[3]) / 2 + (o[2] + o[3]) * 0.4 + Vector((0, 0, 0.2)), cs[3] + o[3] * 0.5 + Vector((0, 0, 0.26)), (cs[3] + cs[0]) / 2 + (o[3] + o[0]) * 0.36 + Vector((0, 0, 0.2))], 0.11, 0.085)
        obj(name + '_tail', tb, velvet(mark), 0.02, 4)
        pw = bmesh.new()
        for s in (-1, 1): ball(pw, H.p(s * 0.17, -0.47, 0.72), (0.11, 0.13, 0.09), H.rot())
        obj(name + '_paws', pw, velvet(paw), 0, 0)
    if n == 1:
        pw = bmesh.new()
        for s in (-1, 1): ball(pw, H.p(s * 0.2, -0.4, 0.5), (0.1, 0.11, 0.1), H.rot())
        obj(name + '_paws', pw, velvet('#F3E9E0'), 0, 0)
        tb = bmesh.new(); chain(tb, [H.p(0.3, 0.3, 0.2), H.p(0.46, 0.0, 0.2), H.p(0.4, -0.3, 0.22)], 0.08, 0.06); obj(name + '_tail', tb, velvet(mark), 0.02, 3)
    if n > 1 and not curl:
        bm = bmesh.new()
        cs = [Vector((c[0] + 0.5, c[1] + 0.5, R * 0.94)) for c in cells]
        path = [cs[0]]
        for i in range(1, n):
            a, b = cs[i - 1], cs[i]
            if i + 1 < n and (cs[i + 1] - b).normalized().dot((b - a).normalized()) < 0.5:
                c2 = cs[i + 1]; path += [b.lerp(a, 0.3), (b.lerp(a, 0.3) + b.lerp(c2, 0.3) + b) / 3, b.lerp(c2, 0.3)]   # round the corner
            else: path.append(b)
        path.append(cs[-1] + (cs[-1] - cs[-2]).normalized() * 0.06)
        chain(bm, path, R, R, 0.94); obj(name + '_body', bm, velvet(coat), 0.03, 6)
    if n > 1 and not curl:
        bm = bmesh.new()
        pts = [H.p(0, -0.42, 0.62)] + [Vector((c[0] + 0.5, c[1] + 0.5, 0.62)) for c in cells[1:]]
        if len(pts) == 2: pts.append(pts[1] + (pts[1] - pts[0]).normalized() * 0.05)
        chain(bm, pts, 0.25, 0.25, 0.8); obj(name + '_belly', bm, velvet(belly), 0.03, 4)
        if tabby:
            bm = bmesh.new()
            for i in range(1, n):
                d = (cells[i - 1][0] - cells[i][0], cells[i - 1][1] - cells[i][1])
                if i + 1 < n and (cells[i][0] - cells[i + 1][0], cells[i][1] - cells[i + 1][1]) != d: continue
                F = Frame(cells[i], d)
                for b in (-0.3, 0.0, 0.3):
                    ball(bm, F.p(0, b, R * 0.94 - 0.03), (R + 0.014, 0.085, R * 0.94 - 0.03), F.rot())
            obj(name + '_stripes', bm, velvet(mark), 0, 0)
        # arms: from the shoulders, folded on the chest
        A = Frame(cells[1], hd); bm = bmesh.new(); pw = bmesh.new()
        for s in (-1, 1):
            chain(bm, [A.p(s * 0.34, 0.42, 0.55), A.p(s * 0.45, 0.16, 0.76), A.p(s * 0.2, 0.02, 0.9)], 0.105, 0.1)
            ball(pw, A.p(s * 0.17, 0.0, 0.92), (0.12, 0.13, 0.1), A.rot())
        obj(name + '_arms', bm, velvet(coat), 0.02, 4); obj(name + '_paws', pw, velvet(paw), 0, 0)
        # legs, feet up with pink pads, and the tail curled over one hip
        ld = (cells[-2][0] - cells[-1][0], cells[-2][1] - cells[-1][1]); L = Frame(cells[-1], ld)
        bm = bmesh.new(); pw = bmesh.new(); pads = bmesh.new()
        for s in (-1, 1):
            chain(bm, [L.p(s * 0.3, 0.08, 0.6), L.p(s * 0.27, -0.12, 0.8)], 0.13, 0.11)
            ball(pw, L.p(s * 0.25, -0.18, 0.88), (0.12, 0.155, 0.1), L.rot())
            ball(pads, L.p(s * 0.25, -0.2, 0.975), (0.058, 0.052, 0.02), L.rot())
            for k in (-1, 0, 1): ball(pads, L.p(s * 0.25 + k * 0.058, -0.09 + abs(k) * -0.02, 0.965), (0.025, 0.027, 0.016))
        chain(bm, [L.p(0.0, -0.44, 0.4), L.p(0.3, -0.46, 0.52), L.p(0.45, -0.24, 0.66), L.p(0.4, 0.04, 0.78)], 0.09, 0.07)
        obj(name + '_legs', bm, velvet(coat), 0.02, 4); obj(name + '_feet', pw, velvet(paw), 0, 0); obj(name + '_pads', pads, velvet('#FF8FA8'), 0, 0)
    # head: a rounded block that stands well above the body
    bm = bmesh.new(); ball(bm, H.p(0, 0.0, 0.47), (0.49, 0.48, 0.45))
    for s in (-1, 1): ball(bm, H.p(s * 0.22, -0.14, 0.42), (0.29, 0.3, 0.36))      # cheeks
    obj(name + '_head', bm, velvet(coat), 0.025, 8)
    bm = bmesh.new(); inn = bmesh.new()
    for s in (-1, 1):
        M = Matrix.Translation(H.p(s * 0.29, 0.26, 0.9)) @ H.rot(s * 0.42, -0.55)
        bmesh.ops.create_cone(bm, cap_ends=True, segments=24, radius1=0.17, radius2=0.012, depth=0.34, matrix=M @ Matrix.Diagonal((1.0, 0.6, 1.0, 1.0)))
        bmesh.ops.create_cone(inn, cap_ends=True, segments=24, radius1=0.105, radius2=0.008, depth=0.25, matrix=Matrix.Translation(H.f * -0.045 + Vector((0, 0, 0.02))) @ M @ Matrix.Diagonal((1.0, 0.45, 1.0, 1.0)))
    obj(name + '_ears', bm, velvet(coat), 0.012, 2); obj(name + '_earin', inn, velvet(ear_in), 0.012, 2)
    eb = bmesh.new(); pb = bmesh.new(); hb = bmesh.new(); lb = bmesh.new()
    for s in (-1, 1):
        e = H.p(s * 0.215, 0.02, 0.79)
        ball(eb, e, (0.185, 0.185, 0.17))
        g = ((Vector(look) - e).normalized() * 0.75 + Vector((0, 0, 1.0))).normalized()
        pc = e + g * 0.085
        ball(pb, pc, (0.125 * pupil, 0.125 * pupil, 0.1))
        ball(hb, pc + Vector((-0.045, 0.055, 0.085)), (0.042, 0.042, 0.03)); ball(hb, pc + Vector((0.05, -0.04, 0.08)), (0.02, 0.02, 0.014))
        if lids > 0: ball(lb, e + H.f * (0.2 * (1 - lids)) + Vector((0, 0, 0.012)), (0.195, 0.195, 0.178))
        if brows: ball(lb, H.p(s * 0.2, 0.24, 0.95), (0.12, 0.034, 0.035), H.rot() @ Matrix.Rotation(-s * 0.5, 4, 'Z'))
    obj(name + '_eyes', eb, shiny(eye)); obj(name + '_pupils', pb, shiny('#17121A')); obj(name + '_glints', hb, shiny('#FFFFFF', 2.0))
    if lids > 0 or brows: obj(name + '_lids', lb, velvet(mark if brows and lids == 0 else coat))
    else: lb.free()
    mz = bmesh.new()
    for s in (-1, 1): ball(mz, H.p(s * 0.08, -0.24, 0.78), (0.11, 0.095, 0.085))
    obj(name + '_muzzle', mz, velvet(belly), 0.012, 3)
    nb = bmesh.new(); ball(nb, H.p(0, -0.17, 0.875), (0.05, 0.038, 0.034)); obj(name + '_nose', nb, velvet('#F2849A'))
    bl = bmesh.new()
    for s in (-1, 1): ball(bl, H.p(s * 0.37, -0.2, 0.7), (0.08, 0.055, 0.035))
    obj(name + '_blush', bl, velvet('#FF9DB4'))
    if tongue:
        tb = bmesh.new(); ball(tb, H.p(0, -0.34, 0.79), (0.045, 0.06, 0.03)); obj(name + '_tongue', tb, velvet('#FF6F91'))

cam_pos = Vector((2.0, -8.0, 12.0))
make_cat('ink', [(0, 3), (0, 2), (0, 1), (0, 0)], '#2B2732', '#3F394A', '#2B2732', '#FFD23F', cam_pos, paw='#3F394A', pupil=0.8)
make_cat('ginger', [(1, 3), (1, 2), (1, 1), (2, 1)], '#F6A03A', '#FFEBCB', '#D96F22', '#49B8E8', (4.5, 3.6, 2.0), tabby=True, tongue=True)
make_cat('calico', [(2, 3), (3, 3), (3, 2), (2, 2)], '#FFF9F1', '#FFFFFF', '#EE8A35', '#6CC56A', (0.5, 0.5, 3.0), ear_in='#F6A03A', tabby=True)
make_cat('smoke', [(1, 0), (2, 0), (3, 0)], '#8E9BBB', '#EEF2FA', '#66728F', '#FF9A3D', (3.5, 1.5, 1.4), tabby=True, brows=True)
make_cat('snow', [(3, 1)], '#FFFFFF', '#FFFFFF', '#E6DCD2', '#58A6F0', cam_pos, pupil=1.15)

# quilt, floor, light
bm = bmesh.new(); box(bm, (2, 2, 0.04), (2.3, 2.3, 0.04)); q = obj('Quilt', bm, tex_mat('M_quilt', os.path.join(tex, 'quilt.png'), 6, 6, -1, -1), 0, 0)
bv = q.modifiers.new('B', 'BEVEL'); bv.width = 0.06; bv.segments = 4
bpy.ops.mesh.primitive_plane_add(size=60, location=(2, 2, 0)); bpy.context.active_object.data.materials.append(tex_mat('M_floor', os.path.join(tex, 'floor.png'), 8, 8, 0, 0, True))
sun_dir = Vector((-0.75, 0.55, 0.9)).normalized()
def bar(loc, size, parent):
    bpy.ops.mesh.primitive_cube_add(location=loc); o = bpy.context.active_object; o.scale = size; o.parent = parent; o.visible_camera = False
win = bpy.data.objects.new('Window', None); scene.collection.objects.link(win)
for i in range(-2, 3): bar((i * 2.0, 0, 0), (0.15, 4.4, 0.05), win); bar((0, i * 2.0, 0), (4.4, 0.15, 0.05), win)
for s in (-1, 1): bar((s * 10.2, 0, 0), (6, 30, 0.05), win); bar((0, s * 10.2, 0), (30, 6, 0.05), win)
win.location = Vector((2, 2, 0)) + sun_dir * 9; win.rotation_mode = 'QUATERNION'; win.rotation_quaternion = sun_dir.to_track_quat('Z', 'Y')
sun = bpy.data.lights.new('Sun', 'SUN'); sun.energy = 4.0; sun.color = (1.0, 0.9, 0.74); sun.angle = math.radians(3)
so = bpy.data.objects.new('Sun', sun); scene.collection.objects.link(so); so.rotation_mode = 'QUATERNION'; so.rotation_quaternion = sun_dir.to_track_quat('Z', 'Y')
fill = bpy.data.lights.new('Fill', 'AREA'); fill.energy = 260; fill.size = 8; fill.color = (0.85, 0.9, 1.0)
fo = bpy.data.objects.new('Fill', fill); scene.collection.objects.link(fo); fo.location = (5, -6, 8); fo.rotation_mode = 'QUATERNION'; fo.rotation_quaternion = (Vector((5, -6, 8)) - Vector((2, 2, 0))).to_track_quat('Z', 'Y')
world = bpy.data.worlds.new('W'); world.use_nodes = True; scene.world = world
bg = world.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (1.0, 0.88, 0.78, 1); bg.inputs['Strength'].default_value = 0.8
cam = bpy.data.cameras.new('Cam'); cam.lens = 85; co = bpy.data.objects.new('Cam', cam); scene.collection.objects.link(co); scene.camera = co
target = Vector((2.0, 1.9, 0.35)); co.location = cam_pos; co.rotation_mode = 'QUATERNION'; co.rotation_quaternion = (target - co.location).to_track_quat('-Z', 'Y')
scene.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    for t in ('OPTIX', 'CUDA'):
        try:
            prefs.compute_device_type = t; prefs.get_devices()
            if any(d.type == t for d in prefs.devices):
                for d in prefs.devices: d.use = True
                scene.cycles.device = 'GPU'; break
        except Exception as e: print('no', t, e)
except Exception as e: print('cpu', e)
scene.cycles.samples = 110; scene.cycles.use_denoising = True
scene.render.resolution_x = 1200; scene.render.resolution_y = 1200
scene.view_settings.view_transform = 'Standard'
scene.render.filepath = os.path.join(work, 'out', 'board8.png')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(work, 'board8.blend'))
bpy.ops.render.render(write_still=True)
print('rendered')
