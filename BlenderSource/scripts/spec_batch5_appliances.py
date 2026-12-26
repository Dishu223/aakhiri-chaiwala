import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy
from spec_common import clear_scene, get_mat, new_root, add_empty, add_box, add_cyl, add_hollow_cyl, export_fbx, render_sheet, BLEND_DIR

def build_stove(name, w, d, burners, offset=(0,0,0)):
    r = new_root(name); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.72, 0.28)
    rub = get_mat("Mat_Rubber", "Rubber", 0.0, 0.85)
    brass = get_mat("Mat_Brass", "Brass", 0.80, 0.26)
    verm = get_mat("Mat_Vermilion", "Vermilion", 0.1, 0.45)
    add_box("Body", r, (w, d, 0.085), (0,0,0.0425), mat=steel, bevel=0.006)
    for i, (bx, by) in enumerate(burners, 1):
        add_cyl(f"Ring_{i}", r, 0.068, 0.014, (bx, by, 0.090), verts=18, mat=brass, bevel=0.002)
        add_box(f"GrateA_{i}", r, (0.20, 0.014, 0.014), (bx, by, 0.096), mat=rub, bevel=0.001)
        add_box(f"GrateB_{i}", r, (0.014, 0.20, 0.014), (bx, by, 0.096), mat=rub, bevel=0.001)
        add_empty(f"Burner_0{i}", r, (bx, by, 0.104))
        kx = bx if len(burners) <= 3 else (-w*0.36 + (i-1)*(w*0.72/(len(burners)-1)))
        add_cyl(f"Knob_0{i}", r, 0.022, 0.024, (kx, -d/2-0.010, 0.042), rot=(math.radians(90),0,0), verts=14, mat=verm)
    add_cyl("FuelPort", r, 0.014, 0.036, (0, d/2+0.016, 0.038), rot=(math.radians(90),0,0), verts=12, mat=brass)
    return r

def build_lpg(offset=(0,0,0)):
    r = new_root("Prop_LPGCylinder"); r.location = offset
    red = get_mat("Mat_Cylinder", "Cylinder", 0.15, 0.42)
    brass = get_mat("Mat_Brass", "Brass", 0.80, 0.25)
    add_cyl("BaseRing", r, 0.145, 0.045, (0,0,0.0225), verts=20, mat=red)
    add_cyl("Tank", r, 0.162, 0.40, (0,0,0.245), verts=22, mat=red, bevel=0.035)
    for i in range(3):
        a = 2*math.pi*i/3
        add_box(f"GuardStrut_{i}", r, (0.022, 0.022, 0.11), (0.088*math.cos(a), 0.088*math.sin(a), 0.49), mat=red, bevel=0.002)
    add_hollow_cyl("GuardRing", r, 0.105, 0.092, 0.028, (0,0,0.545), verts=18, mat=red)
    add_cyl("ValvePort", r, 0.022, 0.055, (0,0,0.475), verts=12, mat=brass)
    return r

def build_lighter(offset=(0,0,0)):
    r = new_root("Tool_BrassLighter"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.82, 0.22)
    brass = get_mat("Mat_Brass", "Brass", 0.80, 0.25)
    add_cyl("Neck", r, 0.008, 0.11, (0, -0.04, 0.012), rot=(math.radians(90),0,0), verts=10, mat=steel)
    add_cyl("Grip", r, 0.014, 0.075, (0, 0.05, 0.012), rot=(math.radians(90),0,0), verts=12, mat=brass)
    return r

def build_channi(offset=(0,0,0)):
    r = new_root("Tool_ChanniStrainer"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.80, 0.26)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.65, 0.35)
    add_hollow_cyl("Rim", r, 0.047, 0.042, 0.032, (0, -0.06, 0), verts=18, mat=steel)
    add_cyl("Mesh", r, 0.042, 0.004, (0, -0.06, 0.004), verts=14, mat=sdark, bevel=0)
    add_box("Handle", r, (0.016, 0.13, 0.012), (0, 0.05, 0.026), mat=steel, bevel=0.002)
    return r

def build_jhaara(offset=(0,0,0)):
    r = new_root("Tool_JhaaraLadle"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.80, 0.24)
    add_cyl("Skimmer", r, 0.065, 0.010, (0, -0.10, 0.008), verts=18, mat=steel, bevel=0.002)
    add_box("Handle", r, (0.018, 0.23, 0.010), (0, 0.06, 0.016), mat=steel, bevel=0.002)
    return r

def build_minifridge(offset=(0,0,0)):
    r = new_root("App_MiniFridge"); r.location = offset
    cool = get_mat("Mat_Cooler", "Cooler", 0.15, 0.35)
    steel = get_mat("Mat_Steel", "Steel", 0.82, 0.22)
    add_box("Body", r, (0.48, 0.44, 0.58), (0, 0.02, 0.29), mat=cool, bevel=0.022)
    dp = add_empty("DoorPivot", r, (-0.24, -0.22, 0.29))
    add_box("Door", dp, (0.46, 0.04, 0.54), (0.23, 0, 0), mat=cool, bevel=0.016)
    add_box("Handle", dp, (0.024, 0.04, 0.18), (0.41, -0.032, 0.06), mat=steel, bevel=0.004)
    return r

def build_cooler(offset=(0,0,0)):
    r = new_root("App_ColdDrinkCooler"); r.location = offset
    verm = get_mat("Mat_Vermilion", "Vermilion", 0.12, 0.40)
    glass = get_mat("Mat_Glass", "Glass", 0.0, 0.12, alpha=0.35)
    warm = get_mat("Mat_WarmBulb", "WarmBulb", emission=2.2)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.60, 0.38)
    add_box("Cabinet", r, (0.56, 0.48, 0.92), (0, 0.02, 0.46), mat=verm, bevel=0.012)
    add_box("Marquee", r, (0.52, 0.04, 0.12), (0, -0.23, 0.84), mat=warm, bevel=0.004)
    dp = add_empty("DoorPivot", r, (-0.28, -0.24, 0.42))
    add_box("DoorFrame", dp, (0.54, 0.03, 0.72), (0.27, 0, 0), mat=sdark, bevel=0.006)
    add_box("DoorGlass", dp, (0.44, 0.014, 0.62), (0.27, -0.01, 0), mat=glass, bevel=0)
    return r

def build_parleg(offset=(0,0,0)):
    r = new_root("Prop_ParleGJar"); r.location = offset
    glass = get_mat("Mat_Glass", "Glass", 0.0, 0.15, alpha=0.32)
    mari = get_mat("Mat_Marigold", "Marigold", 0.05, 0.42)
    fried = get_mat("Mat_Fried", "Fried", 0.0, 0.72)
    add_hollow_cyl("Jar", r, 0.080, 0.075, 0.21, verts=18, mat=glass)
    add_cyl("Lid", r, 0.074, 0.032, (0,0,0.224), verts=18, mat=mari, bevel=0.003)
    for i in range(4):
        add_box(f"Pack_{i}", r, (0.095, 0.055, 0.038), (0, 0, 0.030 + i*0.042), rot=(0,0,i*0.35), mat=fried, bevel=0.003)
    return r

def build_juicer(offset=(0,0,0)):
    r = new_root("App_JuiceMachine"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.78, 0.24)
    teal = get_mat("Mat_RoyalTeal", "RoyalTeal", 0.15, 0.40)
    add_box("Base", r, (0.42, 0.36, 0.34), (0, 0, 0.17), mat=teal, bevel=0.010)
    add_box("Head", r, (0.34, 0.28, 0.22), (0, 0, 0.45), mat=steel, bevel=0.008)
    for sx in (-0.07, 0.07):
        add_cyl(f"Roller_{sx}", r, 0.05, 0.24, (sx, -0.02, 0.45), rot=(0,math.radians(90),0), mat=steel)
    add_cyl("Spout", r, 0.018, 0.08, (0, -0.20, 0.24), rot=(math.radians(90),0,0), mat=steel)
    add_empty("PourPoint", r, (0, -0.24, 0.22))
    return r

def run():
    clear_scene()
    items = [
        (build_stove("Stove_1Burner", 0.36, 0.34, [(0,0)], (-1.6, 0, 0)), "Stove_1Burner"),
        (build_stove("Stove_2Burner", 0.64, 0.34, [(-0.16,0),(0.16,0)], (-0.95, 0, 0)), "Stove_2Burner"),
        (build_stove("Stove_3Burner", 0.78, 0.42, [(-0.22,-0.06),(0.22,-0.06),(0,0.10)], (-0.1, 0, 0)), "Stove_3Burner"),
        (build_stove("Stove_5Burner", 0.98, 0.52, [(-0.30,-0.12),(0.30,-0.12),(-0.30,0.12),(0.30,0.12),(0,0)], (0.95, 0, 0)), "Stove_5Burner"),
        (build_lpg((-1.4, -0.8, 0)), "Prop_LPGCylinder"),
        (build_lighter((-0.9, -0.8, 0.02)), "Tool_BrassLighter"),
        (build_channi((-0.65, -0.8, 0.02)), "Tool_ChanniStrainer"),
        (build_jhaara((-0.40, -0.8, 0.02)), "Tool_JhaaraLadle"),
        (build_minifridge((0.1, -0.85, 0)), "App_MiniFridge"),
        (build_cooler((0.8, -0.95, 0)), "App_ColdDrinkCooler"),
        (build_parleg((1.4, -0.85, 0)), "Prop_ParleGJar"),
        (build_juicer((1.85, -0.9, 0)), "App_JuiceMachine"),
    ]
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "spec_batch5_appliances.blend"))
    png = render_sheet("batch5_appliances.png", cam_loc=(0.5, -4.6, 2.0), target=(0.2, -0.5, 0.35))
    exported = []
    for root, name in items:
        root.location = (0,0,0)
        exported.append(export_fbx(root, name))
    return {"exported": exported, "preview": png}
