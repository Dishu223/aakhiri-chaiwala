import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy
from spec_common import clear_scene, get_mat, new_root, add_empty, add_box, add_cyl, export_fbx, render_sheet, BLEND_DIR

def build_mini_riser(offset=(0,0,0)):
    r = new_root("Shelf_Small_MiniRiser"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.68, 0.30)
    W, H, D = 0.62, 0.24, 0.22
    add_box("TopDeck", r, (W, D, 0.02), (0, 0, H-0.01), mat=steel)
    add_box("BackLip", r, (W, 0.015, 0.025), (0, D/2-0.008, H+0.012), mat=steel)
    for sx in (-1, 1):
        for sy in (-1, 1):
            add_cyl(f"Leg_{sx}_{sy}", r, 0.014, H-0.02, (sx*(W/2-0.03), sy*(D/2-0.03), (H-0.02)/2), verts=10, mat=steel)
    for i, x in enumerate((-0.19, 0.0, 0.19), 1):
        add_empty(f"Slot_0{i}", r, (x, 0, H))
    return r

def build_rear_double(offset=(0,0,0)):
    r = new_root("Shelf_Medium_RearDouble"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.68, 0.30)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.60, 0.38)
    W, H, D = 0.86, 0.54, 0.28
    add_box("Tier1", r, (W, D, 0.025), (0, 0, 0.028), mat=steel)
    add_box("Tier2", r, (W, D-0.04, 0.025), (0, 0.02, 0.328), mat=steel)
    for sx in (-1, 1):
        add_box(f"Side_{sx}", r, (0.028, D, H), (sx*(W/2-0.014), 0, H/2), mat=sdark)
        add_box(f"Clamp_{sx}", r, (0.04, 0.08, 0.08), (sx*(W/2-0.08), D/2+0.02, 0.04), mat=sdark)
    for i, x in enumerate((-0.26, 0.0, 0.26), 1):
        add_empty(f"Slot_Med_0{i}", r, (x, 0, 0.04))
    for i, x in enumerate((-0.30, -0.10, 0.10, 0.30), 1):
        add_empty(f"Slot_Sm_0{i}", r, (x, 0.02, 0.34))
    return r

def build_overhead(offset=(0,0,0)):
    r = new_root("Shelf_Big_OverheadRack"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.68, 0.30)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.60, 0.38)
    W, H, D = 1.70, 0.36, 0.36
    add_box("Deck", r, (W, D, 0.03), (0, 0, 0.025), mat=steel)
    for sx in (-1, 1):
        add_box(f"Side_{sx}", r, (0.03, D, H), (sx*(W/2-0.015), 0, H/2), mat=sdark)
    add_box("GuardRail", r, (W, 0.02, 0.025), (0, -D/2+0.01, 0.12), mat=sdark)
    for i, x in enumerate((-0.60, -0.20, 0.20, 0.60), 1):
        add_empty(f"Slot_0{i}", r, (x, 0, 0.04))
    return r

def build_side_wing(offset=(0,0,0)):
    r = new_root("Ext_SideWing_FoldOut"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.68, 0.30)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.60, 0.38)
    add_box("FreePlaceSurface", r, (0.75, 0.55, 0.04), (0, 0, 0.02), mat=steel)
    for sy in (-0.20, 0.20):
        add_box(f"Strut_{sy}", r, (0.48, 0.03, 0.03), (0.12, sy, -0.16), rot=(0,math.radians(34),0), mat=sdark)
    return r

def build_hanging_rail(offset=(0,0,0)):
    r = new_root("Ext_HangingRail_Tools"); r.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.72, 0.26)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.62, 0.36)
    add_cyl("Bar", r, 0.012, 0.55, (0,0,0.03), rot=(0,math.radians(90),0), mat=steel)
    for i, x in enumerate((-0.20, -0.07, 0.07, 0.20), 1):
        add_box(f"HookMesh_{i}", r, (0.012, 0.03, 0.05), (x, -0.02, 0.0), mat=sdark, bevel=0.002)
        add_empty(f"Hook_0{i}", r, (x, -0.035, -0.02))
    return r

def run():
    clear_scene()
    items = [
        (build_mini_riser((-1.8, 0, 0)), "Shelf_Small_MiniRiser"),
        (build_rear_double((-0.7, 0, 0)), "Shelf_Medium_RearDouble"),
        (build_overhead((0.8, 0, 0)), "Shelf_Big_OverheadRack"),
        (build_side_wing((-1.2, -1.0, 0.2)), "Ext_SideWing_FoldOut"),
        (build_hanging_rail((0.5, -1.0, 0.2)), "Ext_HangingRail_Tools"),
    ]
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "spec_batch3_shelves.blend"))
    png = render_sheet("batch3_shelves.png", cam_loc=(0.5, -4.2, 1.8), target=(0.0, -0.3, 0.25))
    exported = []
    for root, name in items:
        root.location = (0,0,0)
        exported.append(export_fbx(root, name))
    return {"exported": exported, "preview": png}
