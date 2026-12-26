import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from spec_common import clear_scene, get_mat, new_root, add_box, add_cyl, add_hollow_cyl, export_fbx, render_sheet, BLEND_DIR

def build_samosa(name, mat_key, offset=(0,0,0)):
    r = new_root(name); r.location = offset
    m = get_mat(f"Mat_{mat_key}", mat_key, 0.0, 0.68)
    bm = bmesh.new()
    v1 = bm.verts.new((-0.042, -0.036, 0.0))
    v2 = bm.verts.new(( 0.042, -0.036, 0.0))
    v3 = bm.verts.new(( 0.0,    0.040, 0.0))
    vt = bm.verts.new(( 0.0,    0.0,   0.055))
    bm.faces.new((v1, v3, v2))
    bm.faces.new((v1, v2, vt))
    bm.faces.new((v2, v3, vt))
    bm.faces.new((v3, v1, vt))
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.006, segments=2, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new("SamosaMesh"); bm.to_mesh(mesh); bm.free()
    o = bpy.data.objects.new("SamosaMesh", mesh); o.parent = r
    o.data.materials.append(m); bpy.context.collection.objects.link(o)
    return r

def build_bread_pakoda(offset=(0,0,0)):
    r = new_root("Food_BreadPakoda"); r.location = offset
    pak = get_mat("Mat_Pakoda", "Pakoda", 0.0, 0.72)
    pot = get_mat("Mat_Marigold", "Marigold", 0.0, 0.80)
    bm = bmesh.new()
    b = [( -0.055, -0.045, 0), (0.055, -0.045, 0), (-0.055, 0.045, 0)]
    vb = [bm.verts.new(p) for p in b]
    vt = [bm.verts.new((p[0], p[1], 0.040)) for p in b]
    bm.faces.new(list(reversed(vb))); bm.faces.new(vt)
    for i in range(3):
        j=(i+1)%3; bm.faces.new((vb[i], vb[j], vt[j], vt[i]))
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.004, segments=1, affect='EDGES', clamp_overlap=True)
    mesh = bpy.data.meshes.new("PakodaMesh"); bm.to_mesh(mesh); bm.free()
    o = bpy.data.objects.new("PakodaMesh", mesh); o.parent = r; o.data.materials.append(pak); bpy.context.collection.objects.link(o)
    add_box("PotatoSeam", r, (0.12, 0.006, 0.012), (0, 0, 0.020), rot=(0,0,math.radians(-39)), mat=pot, bevel=0)
    return r

def build_jalebi(offset=(0,0,0)):
    r = new_root("Food_Jalebi_Spiral"); r.location = offset
    saff = get_mat("Mat_Saffron", "Saffron", 0.1, 0.25)
    pist = get_mat("Mat_Pistachio", "Pistachio", 0.0, 0.7)
    for i in range(28):
        t = i/27.0
        a = t * 5.2 * math.pi
        rad = 0.008 + t * 0.034
        add_cyl(f"Seg_{i}", r, 0.007, 0.014, (rad*math.cos(a), rad*math.sin(a), 0.008), rot=(math.radians(90),0,a), verts=8, mat=saff, bevel=0)
    for i in range(4):
        a = i*1.6
        add_box(f"Pist_{i}", r, (0.008, 0.005, 0.004), (0.02*math.cos(a), 0.02*math.sin(a), 0.016), mat=pist, bevel=0)
    return r

def build_poha(offset=(0,0,0)):
    r = new_root("Food_Poha_Mound"); r.location = offset
    y = get_mat("Mat_JhalarY", "JhalarY", 0.0, 0.80)
    sev = get_mat("Mat_Marigold", "Marigold", 0.0, 0.70)
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=0.056)
    for v in bm.verts:
        if v.co.z < 0: v.co.z = 0
        else: v.co.z *= 0.68
    m = bpy.data.meshes.new("PohaBase"); bm.to_mesh(m); bm.free()
    o = bpy.data.objects.new("PohaBase", m); o.parent = r; o.data.materials.append(y); bpy.context.collection.objects.link(o)
    add_cyl("SevTopping", r, 0.036, 0.010, (0, 0, 0.034), verts=14, mat=sev, bevel=0.002)
    return r

def build_maggi(offset=(0,0,0)):
    r = new_root("Food_Maggi_HillBowl"); r.location = offset
    dona = get_mat("Mat_Dona", "Dona", 0.0, 0.78)
    mari = get_mat("Mat_Marigold", "Marigold", 0.0, 0.45)
    mint = get_mat("Mat_Mint", "Mint", 0.0, 0.6)
    add_hollow_cyl("Bowl", r, 0.048, 0.044, 0.065, verts=18, mat=dona, flare=0.016)
    for i in range(10):
        a = i*0.62
        add_cyl(f"Noodle_{i}", r, 0.008, 0.055, (0.018*math.cos(a), 0.018*math.sin(a), 0.050), rot=(math.radians(82),0,a), verts=8, mat=mari, bevel=0)
    for i in range(4):
        a = i*1.55
        add_box(f"Pea_{i}", r, (0.010, 0.010, 0.010), (0.025*math.cos(a), 0.025*math.sin(a), 0.056), mat=mint, bevel=0.002)
    return r

def run():
    clear_scene()
    items = [
        (build_samosa("Food_Samosa_Raw", "Dough", (-0.30, 0, 0)), "Food_Samosa_Raw"),
        (build_samosa("Food_Samosa_Fried", "Fried", (-0.16, 0, 0)), "Food_Samosa_Fried"),
        (build_bread_pakoda((0.0, 0, 0)), "Food_BreadPakoda"),
        (build_jalebi((0.16, 0, 0)), "Food_Jalebi_Spiral"),
        (build_poha((0.32, 0, 0)), "Food_Poha_Mound"),
        (build_maggi((0.49, 0, 0)), "Food_Maggi_HillBowl"),
    ]
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "spec_batch6_foods.blend"))
    png = render_sheet("batch6_foods.png", cam_loc=(0.1, -0.75, 0.42), target=(0.08, 0, 0.03))
    exported = []
    for root, name in items:
        root.location = (0,0,0)
        exported.append(export_fbx(root, name))
    return {"exported": exported, "preview": png}
