# Blender: block cats on a quilt. Each cat is its polyomino outline, pulled in a little, extruded and bevelled,
# with a painted texture projected straight down. Run: blender -b -P scene.py -- <workdir>
import bpy, bmesh, json, sys, os, math
from mathutils import Vector
work = sys.argv[sys.argv.index('--') + 1]
tex = os.path.join(work, 'tex')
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
    for k in ('Specular IOR Level', 'Sheen Weight'):
        if k in bsdf.inputs: bsdf.inputs[k].default_value = 0.15 if k.startswith('Spec') else 0.0
    return m

def block(name, cells, height, inset, bevel, mat, z0=0.0):
    bm = bmesh.new()
    vs = {}
    def v(x, y):
        if (x, y) not in vs: vs[(x, y)] = bm.verts.new((x, y, 0.0))
        return vs[(x, y)]
    faces = [bm.faces.new((v(x, y), v(x + 1, y), v(x + 1, y + 1), v(x, y + 1))) for (x, y) in cells]
    bmesh.ops.dissolve_faces(bm, faces=faces)
    bm.faces.ensure_lookup_table()
    r = bmesh.ops.inset_region(bm, faces=bm.faces[:], thickness=inset, use_boundary=True, use_even_offset=True)
    outer = [f for f in bm.faces if f not in set(bm.faces) - set(r['faces'])]
    bmesh.ops.delete(bm, geom=r['faces'], context='FACES')
    ext = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    bmesh.ops.translate(bm, vec=(0, 0, height), verts=[e for e in ext['geom'] if isinstance(e, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob)
    ob.location = (0, 0, z0)
    bv = ob.modifiers.new('Bevel', 'BEVEL'); bv.width = bevel; bv.segments = 6; bv.limit_method = 'ANGLE'; bv.angle_limit = math.radians(40)
    for p in me.polygons: p.use_smooth = True
    ob.data.materials.append(mat)
    return ob

def uv_mat(name, path, rough=0.92):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; bsdf = nt.nodes['Principled BSDF']
    im = nt.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(path); im.extension = 'EXTEND'
    nt.links.new(im.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 1.0
    for k, v in (('Specular IOR Level', 0.0), ('Sheen Weight', 1.0), ('Sheen Roughness', 0.45)):
        if k in bsdf.inputs: bsdf.inputs[k].default_value = v
    noise = nt.nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 260.0; noise.inputs['Detail'].default_value = 2.0
    bump = nt.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = 0.22; bump.inputs['Distance'].default_value = 0.02
    nt.links.new(noise.outputs['Fac'], bump.inputs['Height']); nt.links.new(bump.outputs['Normal'], bsdf.inputs['Normal'])
    return m

def relief(name, z0):
    d = json.load(open(os.path.join(work, 'mesh', name + '.json')))
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in d['verts']], [], [tuple(f) for f in d['faces']]); me.update()
    uv = me.uv_layers.new(name='UVMap')
    for loop in me.loops: uv.data[loop.index].uv = d['uvs'][loop.vertex_index]
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new('Cat_' + name, me); scene.collection.objects.link(ob); ob.location = (0, 0, z0)
    ob.data.materials.append(uv_mat('M_' + name, os.path.join(tex, name + '.png')))
    return ob

cats = json.load(open(os.path.join(tex, 'cats.json')))
for c in cats: relief(c['name'], 0.1)

quilt = block('Quilt', [(x, y) for x in range(-1, 5) for y in range(-1, 5)], 0.1, 0.72, 0.09, image_mat('M_quilt', os.path.join(tex, 'quilt.png'), 6, 6, -1, -1), 0.0)
bpy.ops.mesh.primitive_plane_add(size=40, location=(2, 2, 0))
floor = bpy.context.active_object
fm = image_mat('M_floor', os.path.join(tex, 'floor.png'), 8, 8, 0, 0); floor.data.materials.append(fm)
fm.node_tree.nodes['Image Texture'].extension = 'REPEAT'

# a window frame between the sun and the quilt throws bars of shadow
def bar(loc, size):
    bpy.ops.mesh.primitive_cube_add(location=loc); o = bpy.context.active_object; o.scale = size; return o
sun_dir = Vector((-0.75, 0.6, 0.85)).normalized()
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
bg = world.node_tree.nodes['Background']; bg.inputs['Color'].default_value = (1.0, 0.86, 0.74, 1); bg.inputs['Strength'].default_value = 0.75

cam = bpy.data.cameras.new('Cam'); cam.lens = 85
co = bpy.data.objects.new('Cam', cam); scene.collection.objects.link(co); scene.camera = co
target = Vector((2.0, 1.95, 0.2)); co.location = target + Vector((0.0, -7.2, 13.5))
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
scene.cycles.samples = 96; scene.cycles.use_denoising = True
scene.render.resolution_x = 1100; scene.render.resolution_y = 1100
scene.view_settings.view_transform = 'Standard'
scene.render.filepath = os.path.join(work, 'out', 'board3.png')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(work, 'board3.blend'))
bpy.ops.render.render(write_still=True)
print('rendered')
