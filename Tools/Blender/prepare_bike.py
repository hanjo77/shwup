"""
Prepares a downloaded hoverbike model for SHWUP on Meta Quest (runs in Blender, no Unity needed).

What it does:
  1. Imports the FBX, applies all transforms and joins every mesh into one object
     (one object = fewer draw calls; the materials stay as separate sub-meshes).
  2. Renames the materials, scales the bike and moves it so the seat sits at the given point.
  3. Builds LODs with the Decimate modifier and names them <Name>_LOD0, _LOD1, ...
     Unity turns these names into a LODGroup automatically when it imports the FBX.
  4. Exports an FBX that Unity imports with +Z forward, Y up and 1 unit = 1 metre.

Usage (Blender 4.2+ / 5.x, or the "bpy" pip module):
  blender -b -P prepare_bike.py -- config.json
Example config.json:
  {
    "src": "path/to/original.fbx",          # model as downloaded
    "out": "Assets/HoverRacer/Content/Bikes/MyBike/MyBike.fbx",
    "name": "MyBike",
    "mats": {"mainMat": "MyBike_Body"},      # source material name -> new name
    "scale": 0.26,                            # source units -> metres
    "offset": [0, 0.185, -0.48],              # metres, Blender axes, applied after scaling (Blender -Y = bike front)
    "lods": [24000, 8000, 2500],              # triangles per LOD (LOD0 = closest)
    "smooth": 40                              # hard-edge angle for the decimated LODs (degrees)
  }
Pick scale and offset so the bike is about 2.5-3 m long and the seat lands near (0, 0.25, 0) in Blender,
i.e. 0.25 m behind and level with the bike's origin: the VR camera rig sits 0.75 m above that point.
"""
import bpy, sys, json, math, mathutils, bmesh

cfg = json.load(open(sys.argv[sys.argv.index('--') + 1]))

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=cfg['src'])
scene = bpy.context.scene

# Only meshes matter: cameras, lights and empties of the source file are dropped
meshes = [o for o in scene.objects if o.type == 'MESH']
for o in list(scene.objects):
    if o.type != 'MESH':
        bpy.data.objects.remove(o)
with bpy.context.temp_override(selected_editable_objects=meshes, selected_objects=meshes, active_object=meshes[0]):
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(meshes) > 1:
        bpy.ops.object.join()
high = meshes[0]

for slot in high.material_slots:
    if slot.material:
        slot.material.name = cfg.get('mats', {}).get(slot.material.name, slot.material.name)

# Scale and position (baked into the vertices, so the object itself stays at the origin)
s = cfg['scale']
high.data.transform(mathutils.Matrix.Translation(mathutils.Vector(cfg['offset'])) @ mathutils.Matrix.Scale(s, 4))
bm = bmesh.new()
bm.from_mesh(high.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)  # welds split vertices so Decimate can collapse them
bm.to_mesh(high.data)
bm.free()

total = sum(len(p.vertices) - 2 for p in high.data.polygons)
print('source triangles:', total)
lods = []
for i, target in enumerate(cfg['lods']):
    o = high.copy()
    o.data = high.data.copy()
    o.name = f"{cfg['name']}_LOD{i}"
    scene.collection.objects.link(o)
    if target < total:
        mod = o.modifiers.new('Decimate', 'DECIMATE')
        mod.ratio = target / total
        mod.use_collapse_triangulate = True
        with bpy.context.temp_override(object=o, active_object=o):
            bpy.ops.object.modifier_apply(modifier=mod.name)
            if o.data.has_custom_normals:
                bpy.ops.mesh.customdata_custom_splitnormals_clear()
        # Rebuild shading: smooth surfaces, hard edges above the angle
        o.data.shade_smooth()
        o.data.set_sharp_from_angle(angle=math.radians(cfg.get('smooth', 40)))
    print(o.name, 'triangles:', sum(len(p.vertices) - 2 for p in o.data.polygons))
    lods.append(o)
bpy.data.objects.remove(high)

for o in scene.objects:
    o.select_set(o in lods)
# Blender is Z-up/-Y-forward, Unity Y-up/+Z-forward: these settings make the bike face +Z in Unity at scale 1
bpy.ops.export_scene.fbx(filepath=cfg['out'], use_selection=True, object_types={'MESH'},
                         apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                         mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, path_mode='STRIP',
                         embed_textures=False, use_tspace=True)
print('exported', cfg['out'])
