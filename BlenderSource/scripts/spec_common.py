import bpy, bmesh, math, os
from mathutils import Vector, Matrix

EXPORT_DIR = r"C:\Users\divya\.gemini\antigravity\scratch\ChaiThelaPrototype\Assets\_Game\Resources\BlenderModels"
QA_DIR = r"C:\Users\divya\.gemini\antigravity\brain\27cff635-70ce-484d-af54-5964cd5db08d\spec_qa"
BLEND_DIR = r"C:\Users\divya\.gemini\antigravity\scratch\ChaiThelaPrototype\BlenderSource"

os.makedirs(EXPORT_DIR, exist_ok=True)
os.makedirs(QA_DIR, exist_ok=True)

PALETTE = {
    "Teak":      (0x7C/255, 0x4E/255, 0x35/255, 1.0),
    "DarkWood":  (0x52/255, 0x34/255, 0x26/255, 1.0),
    "Vermilion": (0xD9/255, 0x4E/255, 0x32/255, 1.0),
    "RoyalTeal": (0x2C/255, 0x6E/255, 0x75/255, 1.0),
    "Marigold":  (0xFF/255, 0xB8/255, 0x30/255, 1.0),
    "Saffron":   (0xF2/255, 0x86/255, 0x27/255, 1.0),
    "Mint":      (0x4F/255, 0x9A/255, 0x5A/255, 1.0),
    "Steel":     (0xC3/255, 0xC9/255, 0xD0/255, 1.0),
    "SteelDark": (0x6B/255, 0x72/255, 0x7E/255, 1.0),
    "Brass":     (0xCF/255, 0xA4/255, 0x59/255, 1.0),
    "Terracotta":(0xB5/255, 0x5A/255, 0x3C/255, 1.0),
    "Cylinder":  (0xC6/255, 0x33/255, 0x2D/255, 1.0),
    "Glass":     (0xB9/255, 0xDC/255, 0xE0/255, 0.35),
    "WarmBulb":  (0xFF/255, 0xCE/255, 0x6B/255, 1.0),
    "ChaiBrew":  (0x9D/255, 0x62/255, 0x38/255, 1.0),
    "Milk":      (0xF5/255, 0xEE/255, 0xDC/255, 1.0),
    "Cream":     (0xF6/255, 0xEA/255, 0xD4/255, 1.0),
    "Tirpal":    (0x2F/255, 0x6F/255, 0xA8/255, 1.0),
    "Rope":      (0xC2/255, 0xA0/255, 0x6B/255, 1.0),
    "Rubber":    (0x2A/255, 0x26/255, 0x35/255, 1.0),
    "JhalarY":   (0xFF/255, 0xD1/255, 0x66/255, 1.0),
    "JhalarO":   (0xFF/255, 0x6E/255, 0x4A/255, 1.0),
    "JhalarG":   (0x6E/255, 0xE7/255, 0xB7/255, 1.0),
    "Dona":      (0xE5/255, 0xD1/255, 0xB0/255, 1.0),
    "Cooler":    (0x4C/255, 0x82/255, 0x88/255, 1.0),
    "Dough":     (0xEF/255, 0xE4/255, 0xCC/255, 1.0),
    "Fried":     (0xD9/255, 0x8E/255, 0x4F/255, 1.0),
    "Pakoda":    (0xE4/255, 0xA8/255, 0x30/255, 1.0),
    "Pistachio": (0x7A/255, 0xA3/255, 0x65/255, 1.0),
    "Black":     (0x16/255, 0x16/255, 0x1A/255, 1.0),
}

def srgb_to_lin(c):
    return tuple((x/1.0)**2.2 for x in c[:3]) + (c[3],)

def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for m in list(bpy.data.meshes):
        if m.users == 0: bpy.data.meshes.remove(m)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0

def get_mat(name, key=None, metallic=0.0, roughness=0.45, alpha=1.0, emission=0.0):
    mat = bpy.data.materials.get(name)
    if mat: return mat
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    col = PALETTE.get(key or name, (0.8, 0.8, 0.8, 1.0))
    if alpha < 1.0:
        col = (col[0], col[1], col[2], alpha)
    elif len(col) == 4 and col[3] < 1.0:
        alpha = col[3]
    lin = srgb_to_lin(col)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = lin
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if alpha < 1.0:
            bsdf.inputs["Alpha"].default_value = alpha
        if emission > 0.0:
            bsdf.inputs["Emission Color"].default_value = lin
            bsdf.inputs["Emission Strength"].default_value = emission
    return mat

def new_root(name):
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_size = 0.12
    bpy.context.collection.objects.link(empty)
    return empty

def add_empty(name, parent, loc=(0,0,0), size=0.06):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = 'PLAIN_AXES'
    e.empty_display_size = size
    e.location = loc
    e.parent = parent
    bpy.context.collection.objects.link(e)
    return e

def add_box(name, parent, size, loc=(0,0,0), rot=(0,0,0), mat=None, bevel=0.005):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Diagonal((size[0], size[1], size[2], 1.0)))
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel, min(size)*0.22), segments=1, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    obj.parent = parent
    if mat: obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj

def add_cyl(name, parent, radius, depth, loc=(0,0,0), rot=(0,0,0), verts=16, mat=None, bevel=0.002):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=verts, radius1=radius, radius2=radius, depth=depth)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces)==2 and e.calc_face_angle(0) > 0.6], offset=min(bevel, radius*0.18), segments=1, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    obj.parent = parent
    if mat: obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj

def add_hollow_cyl(name, parent, r_out, r_in, h, loc=(0,0,0), verts=20, mat=None, bottom_t=0.008, flare=0.0):
    bm = bmesh.new()
    # Build profile lathe from outer bottom -> outer top -> inner top -> inner bottom
    pts = [
        (r_out, 0.0),
        (r_out + flare, h),
        (r_in + flare, h),
        (r_in, bottom_t),
    ]
    rings = []
    for r, z in pts:
        ring = []
        for i in range(verts):
            a = 2*math.pi*i/verts
            ring.append(bm.verts.new((r*math.cos(a), r*math.sin(a), z)))
        rings.append(ring)
    for k in range(len(rings)-1):
        for i in range(verts):
            j = (i+1)%verts
            bm.faces.new((rings[k][i], rings[k][j], rings[k+1][j], rings[k+1][i]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh); bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.parent = parent
    if mat: obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    return obj

def select_hierarchy(root):
    bpy.ops.object.select_all(action='DESELECT')
    stack = [root]
    while stack:
        o = stack.pop()
        o.select_set(True)
        stack.extend(o.children)

def export_fbx(root, filename):
    select_hierarchy(root)
    path = os.path.join(EXPORT_DIR, filename + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        bake_space_transform=True,
        axis_forward='-Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL',
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
    )
    return path

def render_sheet(png_name, cam_loc=(3.2, -3.6, 2.3), target=(0, 0, 0.7), res=(960, 540)):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.view_settings.view_transform = 'AgX'
    scene.render.resolution_x = res[0]
    scene.render.resolution_y = res[1]
    scene.render.resolution_percentage = 100
    scene.render.filepath = os.path.join(QA_DIR, png_name)

    if scene.world is None:
        scene.world = bpy.data.worlds.new("QA_World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.18, 0.16, 0.15, 1.0)
        bg.inputs["Strength"].default_value = 0.8

    # Key + fill sun lights
    for nm in ("QA_Cam", "QA_Key", "QA_Fill"):
        old = bpy.data.objects.get(nm)
        if old: bpy.data.objects.remove(old, do_unlink=True)

    cam_d = bpy.data.cameras.new("QA_Cam")
    cam_d.lens = 38
    cam = bpy.data.objects.new("QA_Cam", cam_d)
    cam.location = cam_loc
    direction = Vector(target) - Vector(cam_loc)
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    key_d = bpy.data.lights.new("QA_Key", 'SUN')
    key_d.energy = 2.6
    key = bpy.data.objects.new("QA_Key", key_d)
    key.rotation_euler = (math.radians(52), 0, math.radians(-35))
    bpy.context.collection.objects.link(key)

    fill_d = bpy.data.lights.new("QA_Fill", 'SUN')
    fill_d.energy = 0.9
    fill = bpy.data.objects.new("QA_Fill", fill_d)
    fill.rotation_euler = (math.radians(65), 0, math.radians(145))
    bpy.context.collection.objects.link(fill)

    bpy.ops.render.render(write_still=True)
    return scene.render.filepath
