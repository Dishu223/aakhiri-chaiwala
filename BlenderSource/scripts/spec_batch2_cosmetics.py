import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy, bmesh
from spec_common import clear_scene, get_mat, new_root, add_empty, add_box, add_cyl, export_fbx, render_sheet, BLEND_DIR

def build_wheel_t1(offset=(0,0,0)):
    r = new_root("Wheel_T1_WoodenSpoked"); r.location = offset
    teak = get_mat("Mat_Teak", "Teak", 0.0, 0.72)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.65, 0.38)
    brass = get_mat("Mat_Brass", "Brass", 0.80, 0.25)
    # Outer iron rim + 8 spokes + brass hub (rotates around local X)
    for i in range(16):
        a = 2*math.pi*i/16
        add_box(f"Rim_{i}", r, (0.06, 0.095, 0.03), (0, 0.205*math.cos(a), 0.205*math.sin(a)), rot=(a,0,0), mat=sdark, bevel=0.002)
    for i in range(8):
        a = math.pi*i/4
        add_box(f"Spoke_{i}", r, (0.035, 0.38, 0.032), (0, 0, 0), rot=(a,0,0), mat=teak, bevel=0.002)
    add_cyl("Hub", r, 0.055, 0.085, (0,0,0), rot=(0,math.radians(90),0), mat=brass)
    return r

def build_wheel_t2(offset=(0,0,0)):
    r = new_root("Wheel_T2_RubberCycle"); r.location = offset
    rub = get_mat("Mat_Rubber", "Rubber", 0.0, 0.88)
    steel = get_mat("Mat_Steel", "Steel", 0.82, 0.22)
    verm = get_mat("Mat_Vermilion", "Vermilion", 0.1, 0.45)
    for i in range(20):
        a = 2*math.pi*i/20
        add_box(f"Tire_{i}", r, (0.055, 0.085, 0.042), (0, 0.232*math.cos(a), 0.232*math.sin(a)), rot=(a,0,0), mat=rub, bevel=0.004)
        add_box(f"Rim_{i}", r, (0.042, 0.075, 0.018), (0, 0.205*math.cos(a), 0.205*math.sin(a)), rot=(a,0,0), mat=steel, bevel=0.001)
    for i in range(12):
        a = math.pi*i/6
        add_cyl(f"Spoke_{i}", r, 0.006, 0.40, (0,0,0), rot=(a+math.pi/2,0,0), verts=8, mat=steel, bevel=0)
    add_cyl("Hub", r, 0.045, 0.078, (0,0,0), rot=(0,math.radians(90),0), mat=verm)
    return r

def build_wheel_t3(offset=(0,0,0)):
    r = new_root("Wheel_T3_HeavyAuto"); r.location = offset
    rub = get_mat("Mat_Rubber", "Rubber", 0.0, 0.90)
    mari = get_mat("Mat_Marigold", "Marigold", 0.25, 0.35)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.70, 0.35)
    for i in range(18):
        a = 2*math.pi*i/18
        add_box(f"Tire_{i}", r, (0.14, 0.10, 0.068), (0, 0.246*math.cos(a), 0.246*math.sin(a)), rot=(a,0,0), mat=rub, bevel=0.006)
    add_cyl("Dish", r, 0.185, 0.10, (0,0,0), rot=(0,math.radians(90),0), verts=20, mat=mari)
    for i in range(4):
        a = math.pi*i/2
        add_cyl(f"Bolt_{i}", r, 0.016, 0.13, (0, 0.08*math.cos(a), 0.08*math.sin(a)), rot=(0,math.radians(90),0), verts=8, mat=sdark, bevel=0)
    return r

def build_awning_striped(offset=(0,0,0)):
    r = new_root("Cosm_Roof_StripedAwning"); r.location = offset
    verm = get_mat("Mat_Vermilion", "Vermilion", 0.0, 0.75)
    cream = get_mat("Mat_Cream", "Cream", 0.0, 0.75)
    n = 10; w = 1.98; sw = w/n
    for i in range(n):
        x = -w/2 + sw*(i+0.5)
        m = verm if i%2==0 else cream
        add_box(f"Stripe_{i}", r, (sw-0.004, 1.18, 0.035), (x, 0, 0.10), rot=(math.radians(14),0,0), mat=m, bevel=0.004)
        add_cyl(f"Scallop_{i}", r, sw*0.50, 0.032, (x, -0.58, -0.06), rot=(math.radians(90),0,0), verts=12, mat=m, bevel=0.002)
    return r

def build_awning_tin(offset=(0,0,0)):
    r = new_root("Cosm_Roof_RoyalTealTin"); r.location = offset
    teal = get_mat("Mat_RoyalTeal", "RoyalTeal", 0.45, 0.40)
    brass = get_mat("Mat_Brass", "Brass", 0.80, 0.25)
    n = 12; w = 2.02; sw = w/n
    for i in range(n):
        x = -w/2 + sw*(i+0.5)
        z = 0.08 + (0.018 if i%2==0 else -0.018)
        add_box(f"Corrug_{i}", r, (sw+0.01, 1.18, 0.024), (x, 0, z), rot=(math.radians(12),0,0), mat=teal, bevel=0.003)
    for sx in (-0.85, 0, 0.85):
        add_cyl(f"Rivet_{sx}", r, 0.014, 0.02, (sx, -0.52, -0.02), mat=brass, bevel=0)
    return r

def build_awning_tirpal(offset=(0,0,0)):
    r = new_root("Cosm_Roof_BlueTirpal"); r.location = offset
    tirp = get_mat("Mat_Tirpal", "Tirpal", 0.0, 0.58)
    rope = get_mat("Mat_Rope", "Rope", 0.0, 0.88)
    add_box("TarpMain", r, (2.06, 1.24, 0.028), (0, 0, 0.08), rot=(math.radians(13),0,0), mat=tirp, bevel=0.006)
    for sx in (-1, 1):
        add_box(f"Flap_{sx}", r, (0.028, 1.20, 0.22), (sx*1.02, 0, -0.02), rot=(0,sx*math.radians(12),0), mat=tirp, bevel=0.004)
        add_cyl(f"Rope_{sx}", r, 0.010, 0.34, (sx*1.02, -0.58, -0.14), mat=rope, bevel=0)
    return r

def build_cloth_skirt(offset=(0,0,0)):
    r = new_root("Cosm_Cloth_FullSkirt"); r.location = offset
    mari = get_mat("Mat_Marigold", "Marigold", 0.0, 0.78)
    verm = get_mat("Mat_Vermilion", "Vermilion", 0.0, 0.78)
    add_box("Skirt_F", r, (1.96, 0.028, 0.62), (0, -0.47, 0.64), mat=mari, bevel=0.004)
    add_box("Trim_F", r, (1.98, 0.032, 0.08), (0, -0.475, 0.36), mat=verm, bevel=0.003)
    for sx in (-1, 1):
        add_box(f"Skirt_S_{sx}", r, (0.028, 0.96, 0.62), (sx*0.97, 0, 0.64), mat=mari, bevel=0.004)
        add_box(f"Trim_S_{sx}", r, (0.032, 0.98, 0.08), (sx*0.975, 0, 0.36), mat=verm, bevel=0.003)
    add_box("Runner", r, (0.85, 0.42, 0.012), (0, 0.08, 0.985), mat=verm, bevel=0.002)
    return r

def build_garland(offset=(0,0,0)):
    r = new_root("Cosm_Garland_MarigoldNimbu"); r.location = offset
    mari = get_mat("Mat_Marigold", "Marigold", 0.0, 0.65)
    saff = get_mat("Mat_Saffron", "Saffron", 0.0, 0.65)
    mint = get_mat("Mat_Mint", "Mint", 0.0, 0.62)
    for i in range(15):
        u = (i/14)*2 - 1
        x = u*0.92; z = -(1-u*u)*0.12
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.045)
        m = bpy.data.meshes.new(f"Marig_{i}"); bm.to_mesh(m); bm.free()
        o = bpy.data.objects.new(f"Marig_{i}", m); o.location = (x,0,z); o.parent = r
        o.data.materials.append(mari if i%2==0 else saff); bpy.context.collection.objects.link(o)
        if i%3==0:
            add_box(f"Leaf_{i}", r, (0.032, 0.012, 0.075), (x, 0, z-0.055), rot=(0,math.radians(8 if i%2 else -8),0), mat=mint, bevel=0.002)
    nm = add_empty("NimbuMirchi_Swing", r, (0.94, 0, -0.02))
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.032)
    m = bpy.data.meshes.new("Nimbu"); bm.to_mesh(m); bm.free()
    o = bpy.data.objects.new("Nimbu", m); o.location = (0,0,-0.04); o.parent = nm
    o.data.materials.append(mari); bpy.context.collection.objects.link(o)
    for c in range(5):
        add_cyl(f"Mirchi_{c}", nm, 0.009, 0.045, (0, 0, -0.09 - c*0.036), rot=(0,math.radians((c-2)*12),0), verts=8, mat=mint, bevel=0)
    return r

def build_jhalar(offset=(0,0,0)):
    r = new_root("Cosm_Lights_DiwaliJhalar"); r.location = offset
    blk = get_mat("Mat_Black", "Black", 0.1, 0.8)
    cols = [get_mat("Mat_JhalarY", "JhalarY", emission=3.0), get_mat("Mat_JhalarO", "JhalarO", emission=3.0), get_mat("Mat_JhalarG", "JhalarG", emission=3.0)]
    for i in range(16):
        u = (i/15)*2 - 1
        x = u*0.94; z = -(1-u*u)*0.10
        add_cyl(f"Socket_{i}", r, 0.012, 0.025, (x,0,z-0.015), verts=8, mat=blk, bevel=0)
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.028)
        m = bpy.data.meshes.new(f"LED_{i}"); bm.to_mesh(m); bm.free()
        o = bpy.data.objects.new(f"LED_{i}", m); o.location = (x,0,z-0.045); o.parent = r
        o.data.materials.append(cols[i%3]); bpy.context.collection.objects.link(o)
    return r

def build_signboard(offset=(0,0,0)):
    r = new_root("Cosm_Signboard_BrassFrame"); r.location = offset
    brass = get_mat("Mat_Brass", "Brass", 0.82, 0.25)
    dark = get_mat("Mat_DarkWood", "DarkWood", 0.0, 0.72)
    add_box("Border", r, (1.10, 0.04, 0.32), (0,0,0), mat=brass, bevel=0.008)
    add_box("Sign_TextCanvas", r, (1.00, 0.018, 0.24), (0,-0.022,0), mat=dark, bevel=0.002)
    return r

def run():
    clear_scene()
    items = [
        (build_wheel_t1((-2.8, 0, 0.25)), "Wheel_T1_WoodenSpoked"),
        (build_wheel_t2((-2.0, 0, 0.25)), "Wheel_T2_RubberCycle"),
        (build_wheel_t3((-1.1, 0, 0.28)), "Wheel_T3_HeavyAuto"),
        (build_awning_striped((-1.6, 0, 1.5)), "Cosm_Roof_StripedAwning"),
        (build_awning_tin((0.6, 0, 1.5)), "Cosm_Roof_RoyalTealTin"),
        (build_awning_tirpal((2.8, 0, 1.5)), "Cosm_Roof_BlueTirpal"),
        (build_cloth_skirt((0.8, 0, 0)), "Cosm_Cloth_FullSkirt"),
        (build_garland((-1.4, -1.0, 0.9)), "Cosm_Garland_MarigoldNimbu"),
        (build_jhalar((1.4, -1.0, 0.9)), "Cosm_Lights_DiwaliJhalar"),
        (build_signboard((0.0, -1.0, 0.4)), "Cosm_Signboard_BrassFrame"),
    ]
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "spec_batch2_cosmetics.blend"))
    png = render_sheet("batch2_cosmetics.png", cam_loc=(1.2, -5.8, 2.2), target=(0.2, 0, 0.9))
    exported = []
    for root, name in items:
        root.location = (0,0,0)
        exported.append(export_fbx(root, name))
    return {"exported": exported, "preview": png}
