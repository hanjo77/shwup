"""
Prepares a rigged character (e.g. from Quaternius' CC0 "Ultimate Animated Character Pack") as a hoverbike rider
for SHWUP on Meta Quest. Runs in Blender or with the "bpy" pip module, no Unity needed.

What it does:
  1. Imports the glTF/FBX, drops props (weapons ...), animations and helper objects.
  2. Puts the character into a riding pose: hips on the seat, upper body bent forward, hands on the grips,
     feet on the foot rests (inverse kinematics), fingers curled. This pose becomes the new REST pose,
     so the model sits correctly in Unity even without any script. In the game, RiderRig only adds
     small changes on top (hands to the grips of the actual bike or to the VR controllers, leaning).
  3. Joins the meshes into two: <Name>_Body and <Name>_Head (the head is hidden for the player's own rider,
     so it never blocks the VR camera).
  4. Replaces all flat-colour materials by ONE material with a tiny palette texture (one draw call per mesh)
     and writes a mask whose green channel marks the "paint" colours, so the "HoverRacer/Bike Paint" shader
     can recolour the suit in the bike's ZX Spectrum colour.
  5. Builds LODs (Decimate) named <Mesh>_LOD0, _LOD1 ... and exports an FBX with the skeleton
     (+Z forward, Y up, 1 unit = 1 metre in Unity, like the bikes).

Usage:
  blender -b -P prepare_rider.py -- config.json
All positions in the config are in UNITY bike space (x right, y up, z forward, metres, origin = bike centre),
so they can be compared directly with the Bike Definition's rider mount points. See pilot.json.
"""
import bpy, bmesh, sys, json, math, mathutils, os

cfg = json.load(open(sys.argv[sys.argv.index('--') + 1]))
name = cfg['name']
out_dir = os.path.dirname(cfg['out'])


def u2b(u):
    """Unity bike space -> Blender space (Blender: -Y = front, Z up, +X = the rider's LEFT)."""
    return mathutils.Vector((-u[0], -u[2], u[1]))


# ---------- 1. Import and clean up ----------
bpy.ops.wm.read_factory_settings(use_empty=True)
if cfg['src'].lower().endswith('.fbx'):
    bpy.ops.import_scene.fbx(filepath=cfg['src'])
else:
    bpy.ops.import_scene.gltf(filepath=cfg['src'])
scene = bpy.context.scene
arm = next(o for o in scene.objects if o.type == 'ARMATURE')
for o in list(scene.objects):
    if o.type not in ('ARMATURE', 'MESH') or o.name in cfg.get('drop', []) or (o.type == 'MESH' and o.parent != arm):
        bpy.data.objects.remove(o)
if arm.animation_data:
    arm.animation_data.action = None
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
for pb in arm.pose.bones:
    pb.location = (0, 0, 0)
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = (1, 0, 0, 0)
    pb.scale = (1, 1, 1)
    for c in list(pb.constraints):
        pb.constraints.remove(c)
bpy.context.view_layer.update()

bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
pose = arm.pose.bones
M = arm.matrix_world


def world_head(bone):
    return M @ pose[bone].head


def rotate_world(bone, axis, degrees, pivot=None):
    """Rotates a pose bone around a world axis through its own head.
    Around X, positive degrees tip the bone FORWARD (towards the bike's front, Blender -Y)."""
    pb = pose[bone]
    m = pb.matrix.copy()
    p = m.to_translation() if pivot is None else pivot
    r = mathutils.Matrix.Rotation(math.radians(degrees), 4, axis)
    pb.matrix = mathutils.Matrix.Translation(p) @ r @ mathutils.Matrix.Translation(-p) @ m
    bpy.context.view_layer.update()


def move_world(bone, delta):
    pb = pose[bone]
    pb.matrix = mathutils.Matrix.Translation(delta) @ pb.matrix
    bpy.context.view_layer.update()


def empty(n, loc):
    e = bpy.data.objects.new(n, None)
    scene.collection.objects.link(e)
    e.location = loc
    return e


p = cfg['pose']
# Hips onto the seat
move_world(p.get('root_bone', 'Body'), u2b(p['hips']) - world_head(p.get('hips_bone', 'Hips')))
# Upper body forward (around the rider's left-right axis = Blender X; positive = bend forward)
for bone, deg in p['spine'].items():
    rotate_world(bone, 'X', deg)
# Feet onto the foot rests (IK on the lower legs, knees pointing forward/outward)
for side, s in (('L', -1), ('R', 1)):
    foot = f"Foot.{side}"
    move_world(foot, u2b(p['feet'][side]) - world_head(foot))
    rotate_world(foot, 'X', p.get('foot_pitch', 0))
    pole = empty(f"KneePole.{side}", u2b(p['knee_pole'][side]))
    c = pose[f"LowerLeg.{side}"].constraints.new('IK')
    c.target, c.subtarget, c.chain_count = arm, foot, 2
    c.pole_target, c.pole_angle = pole, math.radians(-90)
    # Hands onto the grips
    tgt = empty(f"Grip.{side}", u2b(p['hands'][side]))
    pole = empty(f"ElbowPole.{side}", u2b(p['elbow_pole'][side]))
    c = pose[f"LowerArm.{side}"].constraints.new('IK')
    c.target, c.chain_count = tgt, 2
    c.pole_target, c.pole_angle = pole, math.radians(p.get('elbow_pole_angle', -90))
bpy.context.view_layer.update()
# Bake the IK result into plain bone rotations
bpy.ops.pose.select_all(action='SELECT')
bpy.ops.pose.visual_transform_apply()
for pb in pose:
    for c in list(pb.constraints):
        pb.constraints.remove(c)
bpy.context.view_layer.update()
# Neck/head: look ahead again after bending forward
for bone, deg in p.get('neck', {}).items():
    rotate_world(bone, 'X', deg)
# Wrists: tilt the hands (positive = knuckles down)
for side in ('L', 'R'):
    rotate_world(f"Wrist.{side}", 'X', p.get('wrist_pitch', 0))
# Wrists: roll each hand around its knuckle direction so the thumb points the given way
# (Unity bike space, left hand; mirrored for the right). Thumbs pointing inwards = palms down on the grips.
if 'thumb_dir' in p:
    for side, mirror in (('L', 1), ('R', -1)):
        wrist = world_head(f"Wrist.{side}")
        knuckles = (world_head(f"Middle2.{side}") - wrist).normalized()
        thumb_now = (world_head(f"Thumb2.{side}") - wrist)
        d = p['thumb_dir']
        thumb_want = u2b((d[0] * mirror, d[1], d[2]))
        a = (thumb_now - knuckles * thumb_now.dot(knuckles)).normalized()
        b = (thumb_want - knuckles * thumb_want.dot(knuckles)).normalized()
        angle = math.degrees(math.atan2(a.cross(b).dot(knuckles), a.dot(b)))
        rotate_world(f"Wrist.{side}", knuckles, angle)
# Curl the fingers around a grip (local X axis of each finger bone)
for pb in pose:
    for prefix, deg in p.get('finger_curl', {}).items():
        if pb.name.startswith(prefix):
            pb.rotation_quaternion = pb.rotation_quaternion @ mathutils.Quaternion((1, 0, 0), math.radians(deg))
bpy.context.view_layer.update()

# ---------- 2. The riding pose becomes the rest pose ----------
bpy.ops.object.mode_set(mode='OBJECT')
meshes = [o for o in scene.objects if o.type == 'MESH']
for o in meshes:
    mod = next(md for md in o.modifiers if md.type == 'ARMATURE')
    with bpy.context.temp_override(object=o, active_object=o):
        bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode='POSE')
bpy.ops.pose.armature_apply(selected=False)
for o in meshes:
    mod = o.modifiers.new('Armature', 'ARMATURE')
    mod.object = arm
bpy.ops.object.mode_set(mode='EDIT')
for b in list(arm.data.edit_bones):
    if b.name in cfg.get('drop_bones', []):
        arm.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT')
for o in list(scene.objects):
    if o.type == 'EMPTY':
        bpy.data.objects.remove(o)

# ---------- 3. Join into body and head ----------
def join(objs, new_name):
    objs = [o for o in objs if o]
    with bpy.context.temp_override(selected_editable_objects=objs, selected_objects=objs, active_object=objs[0]):
        bpy.ops.object.join()
    objs[0].name = objs[0].data.name = new_name
    return objs[0]


parts = {'Body': join([scene.objects.get(n) for n in cfg['body']], f"{name}_Body"),
         'Head': join([scene.objects.get(n) for n in cfg['head']], f"{name}_Head")}

# glTF stores a separate vertex for every UV / normal seam, so the imported surface is cut into many loose patches.
# Weld them back together, otherwise Decimate (LODs) shrinks each patch on its own and opens holes between them.
for o in parts.values():
    bm = bmesh.new()
    bm.from_mesh(o.data)
    before = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=cfg.get('weld', 0.0001))
    print(o.name, 'welded vertices:', before, '->', len(bm.verts))
    bm.to_mesh(o.data)
    bm.free()

# ---------- 4. One material with a palette texture ----------
# material name -> {"paint": bool, "metal": 0..1, "smooth": 0..1, "color": [r, g, b] in sRGB (optional, else the material's own)}
palette = cfg['palette']


def to_srgb(c):
    return 12.92 * c if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


for mname, entry in palette.items():
    if 'color' not in entry:
        m = bpy.data.materials.get(mname)
        bsdf = next((nd for nd in m.node_tree.nodes if nd.type == 'BSDF_PRINCIPLED'), None) if m and m.node_tree else None
        lin = bsdf.inputs['Base Color'].default_value if bsdf else (0.5, 0.5, 0.5, 1)
        entry['color'] = [to_srgb(c) for c in lin[:3]]
cells = list(palette.keys())
grid = 4                           # 4x4 cells of 16 px = 64x64 texture
cell_px = 16
size = grid * cell_px
alb = [0.0] * (size * size * 4)
mask = [0.0] * (size * size * 4)
for i, mname in enumerate(cells):
    entry = palette[mname]
    cx, cy = i % grid, i // grid
    for y in range(cy * cell_px, (cy + 1) * cell_px):
        for x in range(cx * cell_px, (cx + 1) * cell_px):
            k = (y * size + x) * 4
            alb[k:k + 4] = list(entry['color']) + [1.0]
            mask[k:k + 4] = [entry.get('metal', 0.0), 1.0 if entry.get('paint') else 0.0, 0.0, entry.get('smooth', 0.3)]


def save_png(pixels, file, srgb):
    img = bpy.data.images.new(os.path.basename(file), size, size, alpha=True)
    img.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'
    img.pixels = pixels
    img.filepath_raw = file
    img.file_format = 'PNG'
    img.save()


save_png(alb, os.path.join(out_dir, f"{name}_Albedo.png"), True)
save_png(mask, os.path.join(out_dir, f"{name}_Mask.png"), False)

mat = bpy.data.materials.new(name)
for key, o in parts.items():
    remap = cfg.get('remap', {}).get(key, {})  # e.g. paint the helmet instead of the face mask
    uv = o.data.uv_layers[0] if o.data.uv_layers else o.data.uv_layers.new()
    while len(o.data.uv_layers) > 1:
        o.data.uv_layers.remove(o.data.uv_layers[-1])
    slots = [s.material.name if s.material else '' for s in o.material_slots]
    for poly in o.data.polygons:
        mname = slots[poly.material_index] if poly.material_index < len(slots) else ''
        mname = remap.get(mname, mname)
        i = cells.index(mname) if mname in cells else 0
        u = ((i % grid) + 0.5) / grid
        v = ((i // grid) + 0.5) / grid
        for li in poly.loop_indices:
            uv.data[li].uv = (u, v)
    o.data.materials.clear()
    o.data.materials.append(mat)

# ---------- 5. LODs and export ----------
lods = []
for key, o in parts.items():
    total = sum(len(pl.vertices) - 2 for pl in o.data.polygons)
    for i, ratio in enumerate(cfg['lods']):
        c = o.copy()
        c.data = o.data.copy()
        c.name = f"{o.name}_LOD{i}"
        scene.collection.objects.link(c)
        if ratio < 1.0:
            mod = c.modifiers.new('Decimate', 'DECIMATE')
            mod.ratio = ratio
            mod.use_collapse_triangulate = True
            c.modifiers.move(len(c.modifiers) - 1, 0)  # before the Armature modifier
            with bpy.context.temp_override(object=c, active_object=c):
                bpy.ops.object.modifier_apply(modifier=mod.name)
        c.data.shade_smooth()
        c.data.set_sharp_from_angle(angle=math.radians(cfg.get('smooth', 50)))
        print(c.name, 'triangles:', sum(len(pl.vertices) - 2 for pl in c.data.polygons), 'of', total)
        lods.append(c)
    bpy.data.objects.remove(o)

if cfg.get('preview'):
    bpy.ops.wm.save_as_mainfile(filepath=cfg['preview'])

for o in scene.objects:
    o.select_set(o in lods or o == arm)
# Unity's FBX axis conversion of a skinned model (armature) differs from the bikes' plain meshes and would make the
# rider face backwards. Turning the finished rider by "export_yaw" degrees around the vertical axis compensates.
yaw = cfg.get('export_yaw', 0)
if yaw:
    bpy.ops.object.mode_set(mode='OBJECT')
    r = mathutils.Matrix.Rotation(math.radians(yaw), 4, 'Z')
    arm.data.transform(r)       # bone rest positions (the skin follows, its bind pose is the rest pose)
    for o in lods:
        o.data.transform(r)     # mesh vertices (in armature space)
    bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=cfg['out'], use_selection=True, object_types={'MESH', 'ARMATURE'},
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=False,
                         mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, path_mode='STRIP',
                         embed_textures=False, use_tspace=False, use_armature_deform_only=False,
                         primary_bone_axis='Y', secondary_bone_axis='X')
print('exported', cfg['out'])
