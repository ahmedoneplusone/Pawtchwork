# Blender: 2D cut-out cats (painted, transparent PNGs) lying on the quilt, in the warm room with window light.
import bpy, bmesh, json, sys, os, math
from mathutils import Vector
work = sys.argv[sys.argv.index('--') + 1]
tex = os.path.join(work, 'tex'); cut = os.path.join(work, 'cut')
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

def image_mat(name, path, w, h, ox=0.0, oy=0.0, rough=0.9):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes['Principled BSDF']
    tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); im = nt.nodes.new('ShaderNodeTexImage')
    im.image = bpy.data.images.load(path); im.extension = 'EXTEND'
    mp.inputs['Location'].default_value = (-ox / w, -oy / h, 0.0)
    mp.inputs['Scale'].default_value = (1.0 / w, 1.0 / h, 1.0)
    nt.links.new(tc.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], im.inputs['Vector'])
    nt.links.new(im.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = rough
    if 'Specular IOR Level' in bsdf.inputs: bsdf.inputs['Specular IOR Level'].default_value = 0.15
    return m

def cut_mat(name, path, sheen=0.25):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes['Principled BSDF']
    im = nt.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(path); im.extension = 'CLIP'; im.interpolation = 'Cubic'
    nt.links.new(im.outputs['Color'], b.inputs['Base Color']); nt.links.new(im.outputs['Alpha'], b.inputs['Alpha'])
    b.inputs['Roughness'].default_value = 0.92
    if 'Specular IOR Level' in b.inputs: b.inputs['Specular IOR Level'].default_value = 0.08
    if 'Sheen Weight' in b.inputs: b.inputs['Sheen Weight'].default_value = sheen
    return m

def quad(name, x0, y0, w, h, z, mat):
    bm = bmesh.new(); uv = bm.loops.layers.uv.new()
    vs = [bm.verts.new((x0, y0, z)), bm.verts.new((x0 + w, y0, z)), bm.verts.new((x0 + w, y0 + h, z)), bm.verts.new((x0, y0 + h, z))]
    f = bm.faces.new(vs)
    for l, c in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[uv].uv = c
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob); ob.data.materials.append(mat); return ob

def block(name, cells, height, inset, bevel, mat, z0=0.0):
    bm = bmesh.new(); vs = {}
    def v(x, y):
        if (x, y) not in vs: vs[(x, y)] = bm.verts.new((x, y, 0.0))
        return vs[(x, y)]
    faces = [bm.faces.new((v(x, y), v(x + 1, y), v(x + 1, y + 1), v(x, y + 1))) for (x, y) in cells]
    bmesh.ops.dissolve_faces(bm, faces=faces); bm.faces.ensure_lookup_table()
    r = bmesh.ops.inset_region(bm, faces=bm.faces[:], thickness=inset, use_boundary=True, use_even_offset=True)
    bmesh.ops.delete(bm, geom=r['faces'], context='FACES')
    ext = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    bmesh.ops.translate(bm, vec=(0, 0, height), verts=[e for e in ext['geom'] if isinstance(e, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob); ob.location = (0, 0, z0)
    bv = ob.modifiers.new('Bevel', 'BEVEL'); bv.width = bevel; bv.segments = 6; bv.limit_method = 'ANGLE'; bv.angle_limit = math.radians(40)
    for p in me.polygons: p.use_smooth = True
    ob.data.materials.append(mat); return ob

TOP = 0.1
quilt = block('Quilt', [(x, y) for x in range(-1, 5) for y in range(-1, 5)], TOP, 0.72, 0.09, image_mat('M_quilt', os.path.join(tex, 'quilt.png'), 6, 6, -1, -1), 0.0)
bpy.ops.mesh.primitive_plane_add(size=40, location=(2, 2, 0))
floor = bpy.context.active_object
fm = image_mat('M_floor', os.path.join(tex, 'floor.png'), 8, 8, 0, 0); floor.data.materials.append(fm)
fm.node_tree.nodes['Image Texture'].extension = 'REPEAT'

PAD = 60 / 400
for i, c in enumerate(json.load(open(os.path.join(cut, 'cutcats.json')))):   # each picture at its own height: overlapping see-through corners must not share a plane
    quad('Shadow_' + c['name'], c['x0'] - PAD + 0.035, c['y0'] - PAD - 0.045, c['W'] + 2 * PAD, c['H'] + 2 * PAD, TOP + 0.002 + i * 0.002, cut_mat('S_' + c['name'], os.path.join(cut, 'shadow_' + c['name'] + '.png'), 0.0))
    quad('Cat_' + c['name'], c['x0'], c['y0'], c['W'], c['H'], TOP + 0.03 + i * 0.006, cut_mat('M_' + c['name'], os.path.join(cut, 'cut_' + c['name'] + '.png')))

def bar(loc, size):
    bpy.ops.mesh.primitive_cube_add(location=loc); o = bpy.context.active_object; o.scale = size; return o
sun_dir = Vector((-0.55, 0.45, 1.0)).normalized()
centre = Vector((2, 2, 0)) + sun_dir * 9
frame = []
for i in range(-2, 3):
    frame.append(bar((0, 0, 0), (0.16, 4.2, 0.05))); frame[-1].location = (i * 1.9, 0, 0)
for j in range(-2, 3):
    frame.append(bar((0, 0, 0), (4.2, 0.16, 0.05))); frame[-1].location = (0, j * 1.9, 0)
for side in (-1, 1):
    frame.append(bar((0, 0, 0), (6, 30, 0.05))); frame[-1].location = (side * 9.9, 0, 0)
    frame.append(bar((0, 0, 0), (30, 6, 0.05))); frame[-1].location = (0, side * 9.9, 0)
empty = bpy.data.objects.new('Window', None); scene.collection.objects.link(empty)
for o in frame: o.parent = empty; o.visible_camera = False
empty.location = centre; empty.rotation_mode = 'QUATERNION'; empty.rotation_quaternion = sun_dir.to_track_quat('Z', 'Y')
sun = bpy.data.lights.new('Sun', 'SUN'); sun.energy = 4.2; sun.color = (1.0, 0.9, 0.72); sun.angle = math.radians(2.5)
so = bpy.data.objects.new('Sun', sun); scene.collection.objects.link(so)
so.rotation_mode = 'QUATERNION'; so.rotation_quaternion = sun_dir.to_track_quat('Z', 'Y')
world = bpy.data.worlds.new('W'); world.use_nodes = True; scene.world = world
bg = world.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (1.0, 0.86, 0.74, 1); bg.inputs['Strength'].default_value = 0.85

cam = bpy.data.cameras.new('Cam'); cam.lens = 85
co = bpy.data.objects.new('Cam', cam); scene.collection.objects.link(co); scene.camera = co
target = Vector((2.0, 1.95, 0.1)); co.location = target + Vector((0.0, -2.2, 15.5))
co.rotation_mode = 'QUATERNION'; co.rotation_quaternion = (target - co.location).to_track_quat('-Z', 'Y')

scene.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    for t in ('OPTIX', 'CUDA'):
        try:
            prefs.compute_device_type = t; prefs.get_devices()
            if any(d.type == t for d in prefs.devices):
                for d in prefs.devices: d.use = True
                scene.cycles.device = 'GPU'; print('gpu', t); break
        except Exception as e: print('no', t, e)
except Exception as e: print('cpu', e)
scene.cycles.samples = 128; scene.cycles.use_denoising = True; scene.cycles.transparent_max_bounces = 16
scene.render.resolution_x = 1200; scene.render.resolution_y = 1200
scene.view_settings.view_transform = 'Standard'
scene.render.filepath = os.path.join(work, 'out', 'board12.png')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(work, 'board12.blend'))
bpy.ops.render.render(write_still=True)
print('rendered')
