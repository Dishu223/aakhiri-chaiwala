import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy
from spec_common import clear_scene, get_mat, new_root, add_empty, add_box, add_cyl, add_hollow_cyl, export_fbx, render_sheet, BLEND_DIR

def build_jug(offset=(0,0,0)):
    r = new_root("Cont_GenericJug"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.72, 0.28)
    brew = get_mat("Mat_Milk", "Milk", 0.0, 0.35)
    add_hollow_cyl("Body", r, 0.065, 0.058, 0.215, verts=20, mat=steel)
    add_box("Spout", r, (0.032, 0.048, 0.052), (0, -0.072, 0.175), rot=(math.radians(32),0,0), mat=steel, bevel=0.003)
    add_box("HandleV", r, (0.018, 0.022, 0.12), (0, 0.088, 0.115), mat=steel, bevel=0.003)
    add_box("HandleT", r, (0.018, 0.035, 0.018), (0, 0.072, 0.17), mat=steel, bevel=0.002)
    add_box("HandleB", r, (0.018, 0.035, 0.018), (0, 0.072, 0.06), mat=steel, bevel=0.002)
    add_cyl("FillMesh", r, 0.056, 0.012, (0, 0, 0.10), verts=18, mat=brew, bevel=0)
    return r

def build_dabba(name, d, h, offset=(0,0,0), handles=False, clamps=False):
    r = new_root(name); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.72, 0.28)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.65, 0.35)
    cream = get_mat("Mat_Cream", "Cream", 0.0, 0.65)
    brass = get_mat("Mat_Brass", "Brass", 0.78, 0.28)
    ro = d*0.5; ri = ro - 0.005
    add_hollow_cyl("Body", r, ro, ri, h, verts=20, mat=steel)
    add_cyl("BeadRim", r, ro+0.003, 0.010, (0,0,h-0.008), verts=20, mat=steel, bevel=0.001)
    add_box("LabelQuad", r, (ro*0.95, 0.006, h*0.42), (0, -ro-0.002, h*0.50), mat=cream, bevel=0.001)
    lp = add_empty("LidPivot", r, (0, ro, h))
    add_cyl("Lid", lp, ro+0.005, 0.016, (0, -ro, 0.006), verts=20, mat=steel, bevel=0.002)
    add_cyl("LidKnob", lp, 0.012, 0.018, (0, -ro, 0.022), verts=12, mat=brass, bevel=0.002)
    if handles:
        for sx in (-1, 1):
            add_box(f"Handle_{sx}", r, (0.016, 0.06, 0.018), (sx*(ro+0.012), 0, h*0.72), mat=sdark, bevel=0.002)
    if clamps:
        for sx in (-1, 1):
            add_box(f"Clamp_{sx}", r, (0.016, 0.022, 0.048), (sx*(ro+0.006), 0, h*0.86), mat=brass, bevel=0.002)
    add_cyl("FillMesh", r, ri-0.003, 0.014, (0, 0, h*0.52), verts=18, mat=brass, bevel=0)
    return r

def build_katori(offset=(0,0,0)):
    r = new_root("Cont_SteelKatori"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.78, 0.24)
    mint = get_mat("Mat_Mint", "Mint", 0.0, 0.45)
    add_hollow_cyl("Body", r, 0.042, 0.038, 0.048, verts=18, mat=steel, flare=0.006)
    add_cyl("FillMesh", r, 0.039, 0.008, (0, 0, 0.030), verts=16, mat=mint, bevel=0)
    return r

def build_dona(offset=(0,0,0)):
    r = new_root("Cont_PaperDona"); r.location = offset
    dona = get_mat("Mat_Dona", "Dona", 0.0, 0.80)
    poha = get_mat("Mat_JhalarY", "JhalarY", 0.0, 0.75)
    add_hollow_cyl("Body", r, 0.048, 0.044, 0.055, verts=14, mat=dona, flare=0.016)
    add_cyl("FillMesh", r, 0.050, 0.014, (0, 0, 0.032), verts=14, mat=poha, bevel=0)
    add_empty("ToppingAnchor", r, (0, 0, 0.046))
    return r

def build_plate_big(offset=(0,0,0)):
    r = new_root("Cont_SteelPlate_Big"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.80, 0.22)
    add_hollow_cyl("Plate", r, 0.12, 0.114, 0.025, verts=24, mat=steel, flare=0.010, bottom_t=0.005)
    return r

def build_thali(offset=(0,0,0)):
    r = new_root("Cont_CompartmentPlate"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.78, 0.24)
    mint = get_mat("Mat_Mint", "Mint", 0.0, 0.5)
    saff = get_mat("Mat_Saffron", "Saffron", 0.0, 0.5)
    add_box("Base", r, (0.28, 0.21, 0.008), (0,0,0.004), mat=steel, bevel=0.002)
    for sy in (-1, 1): add_box(f"RimY_{sy}", r, (0.28, 0.012, 0.028), (0, sy*0.099, 0.014), mat=steel, bevel=0.002)
    for sx in (-1, 1): add_box(f"RimX_{sx}", r, (0.012, 0.21, 0.028), (sx*0.134, 0, 0.014), mat=steel, bevel=0.002)
    add_box("DivV", r, (0.010, 0.19, 0.024), (0.052, 0, 0.012), mat=steel, bevel=0.001)
    add_box("DivH", r, (0.082, 0.010, 0.024), (0.092, 0, 0.012), mat=steel, bevel=0.001)
    add_box("FillMesh_Main", r, (0.16, 0.17, 0.010), (-0.04, 0, 0.014), mat=steel, bevel=0)
    add_box("FillMesh_Chutney1", r, (0.062, 0.075, 0.010), (0.092, 0.048, 0.014), mat=mint, bevel=0)
    add_box("FillMesh_Chutney2", r, (0.062, 0.075, 0.010), (0.092, -0.048, 0.014), mat=saff, bevel=0)
    return r

def build_cutting_glass(offset=(0,0,0)):
    r = new_root("Cont_CuttingGlass"); r.location = offset
    glass = get_mat("Mat_Glass", "Glass", 0.0, 0.12, alpha=0.35)
    brew = get_mat("Mat_ChaiBrew", "ChaiBrew", 0.0, 0.30)
    add_hollow_cyl("Glass", r, 0.028, 0.024, 0.094, verts=12, mat=glass, bottom_t=0.012, flare=0.006)
    add_cyl("FillMesh", r, 0.025, 0.008, (0, 0, 0.055), verts=12, mat=brew, bevel=0)
    return r

def build_kulhad(offset=(0,0,0)):
    r = new_root("Cont_ClayKulhad"); r.location = offset
    terra = get_mat("Mat_Terracotta", "Terracotta", 0.0, 0.85)
    brew = get_mat("Mat_ChaiBrew", "ChaiBrew", 0.0, 0.30)
    add_hollow_cyl("Kulhad", r, 0.028, 0.024, 0.091, verts=18, mat=terra, bottom_t=0.009, flare=0.008)
    add_cyl("FillMesh", r, 0.027, 0.008, (0, 0, 0.058), verts=16, mat=brew, bevel=0)
    return r

def build_display_case(offset=(0,0,0)):
    r = new_root("Cont_DisplayCase_Glass"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.72, 0.28)
    glass = get_mat("Mat_Glass", "Glass", 0.0, 0.12, alpha=0.32)
    warm = get_mat("Mat_WarmBulb", "WarmBulb", emission=2.0)
    W, H, D = 0.48, 0.34, 0.32
    add_box("Base", r, (W, D, 0.03), (0,0,0.015), mat=steel)
    add_box("Top", r, (W, D*0.72, 0.02), (0, D*0.14, H-0.01), mat=steel)
    add_box("WarmStrip", r, (W-0.06, 0.02, 0.012), (0, 0, 0.034), mat=warm, bevel=0)
    add_box("FrontGlass", r, (W-0.02, 0.010, H-0.02), (0, -D*0.36, H*0.5), rot=(math.radians(-16),0,0), mat=glass, bevel=0)
    add_box("Shelf1", r, (W-0.04, D*0.78, 0.012), (0, 0.02, 0.14), mat=steel)
    add_box("Shelf2", r, (W-0.04, D*0.66, 0.012), (0, 0.04, 0.24), mat=steel)
    for sx in (-1, 1):
        add_box(f"SideGlass_{sx}", r, (0.010, D*0.92, H-0.04), (sx*(W/2-0.01), 0, H*0.5), mat=glass, bevel=0)
    dp = add_empty("DoorPivot", r, (-W/2, D/2, H*0.5))
    add_box("RearDoor", dp, (W-0.02, 0.012, H-0.04), (W/2, 0, 0), mat=glass, bevel=0)
    return r

def build_ketli(offset=(0,0,0)):
    r = new_root("Cont_KetliThermos"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.78, 0.24)
    teak = get_mat("Mat_Teak", "Teak", 0.0, 0.70)
    add_cyl("Body", r, 0.070, 0.21, (0,0,0.105), verts=20, mat=steel, bevel=0.008)
    add_cyl("Lid", r, 0.058, 0.028, (0,0,0.222), verts=18, mat=steel, bevel=0.003)
    add_cyl("Spout", r, 0.014, 0.11, (0,-0.088,0.145), rot=(math.radians(48),0,0), verts=12, mat=steel, bevel=0.002)
    add_box("Handle", r, (0.022, 0.11, 0.022), (0,0,0.258), mat=teak, bevel=0.004)
    for sy in (-0.045, 0.045):
        add_cyl(f"HandlePost_{sy}", r, 0.010, 0.032, (0,sy,0.240), mat=steel, bevel=0)
    return r

def run():
    clear_scene()
    items = [
        (build_jug((-1.5, 0, 0)), "Cont_GenericJug"),
        (build_dabba("Cont_Dabba_Small", 0.11, 0.095, (-1.2, 0, 0)), "Cont_Dabba_Small"),
        (build_dabba("Cont_Dabba_Medium", 0.144, 0.125, (-0.95, 0, 0)), "Cont_Dabba_Medium"),
        (build_dabba("Cont_Dabba_Large", 0.20, 0.18, (-0.65, 0, 0), handles=True), "Cont_Dabba_Large"),
        (build_dabba("Cont_Dabba_XL", 0.26, 0.25, (-0.28, 0, 0), handles=True, clamps=True), "Cont_Dabba_XL"),
        (build_katori((0.05, 0, 0)), "Cont_SteelKatori"),
        (build_dona((0.24, 0, 0)), "Cont_PaperDona"),
        (build_plate_big((0.52, 0, 0)), "Cont_SteelPlate_Big"),
        (build_thali((0.90, 0, 0)), "Cont_CompartmentPlate"),
        (build_cutting_glass((-1.0, -0.5, 0)), "Cont_CuttingGlass"),
        (build_kulhad((-0.78, -0.5, 0)), "Cont_ClayKulhad"),
        (build_display_case((0.0, -0.55, 0)), "Cont_DisplayCase_Glass"),
        (build_ketli((0.55, -0.55, 0)), "Cont_KetliThermos"),
    ]
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "spec_batch4_containers.blend"))
    png = render_sheet("batch4_containers.png", cam_loc=(0.0, -2.5, 1.15), target=(-0.15, -0.25, 0.12))
    exported = []
    for root, name in items:
        root.location = (0,0,0)
        exported.append(export_fbx(root, name))
    return {"exported": exported, "preview": png}
