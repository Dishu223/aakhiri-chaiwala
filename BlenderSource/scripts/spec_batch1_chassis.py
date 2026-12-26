import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
import bpy
from spec_common import clear_scene, get_mat, new_root, add_empty, add_box, add_cyl, export_fbx, render_sheet, BLEND_DIR

def build_t1(offset=(0,0,0)):
    root = new_root("Thela_T1_CrateCart")
    root.location = offset
    teak = get_mat("Mat_Teak", "Teak", 0.0, 0.72)
    dark = get_mat("Mat_DarkWood", "DarkWood", 0.0, 0.78)
    steel = get_mat("Mat_Steel", "Steel", 0.55, 0.35)

    W, H, D = 1.35, 0.88, 0.78
    # Slatted lower shelf (for 1 LPG cylinder)
    for i in range(4):
        y = -D*0.36 + i*(D*0.24)
        add_box(f"Slat_{i}", root, (W-0.10, 0.08, 0.03), (0, y, 0.28), mat=teak)
    # Crate side planks
    for side in (-1, 1):
        for r in range(3):
            add_box(f"SidePlank_{side}_{r}", root, (0.04, D-0.06, 0.14), (side*(W/2-0.02), 0, 0.42+r*0.16), mat=teak)
    for face in (-1, 1):
        for r in range(3):
            add_box(f"FacePlank_{face}_{r}", root, (W-0.04, 0.04, 0.14), (0, face*(D/2-0.02), 0.42+r*0.16), mat=teak)
    # Top deck
    add_box("TopDeck", root, (W, D, 0.04), (0, 0, H-0.02), mat=teak)
    # 4 corner posts rising to 1.88m
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx*(W/2-0.035), sy*(D/2-0.035)
            add_box(f"Post_{sx}_{sy}", root, (0.065, 0.065, 1.88-0.22), (px, py, 0.22+(1.88-0.22)/2), mat=dark)
    # Twin rear wooden push handles (+Y rear)
    for sx in (-1, 1):
        add_cyl(f"HandleArm_{sx}", root, 0.022, 0.34, (sx*0.42, D/2+0.15, H-0.10), rot=(math.radians(90),0,0), mat=teak)
    add_cyl("HandleBar", root, 0.026, 0.90, (0, D/2+0.30, H-0.10), rot=(0,math.radians(90),0), mat=dark)

    # Required sockets
    add_empty("Socket_Root", root, (0,0,0))
    add_empty("Socket_Wheel_FL", root, (-0.62, -0.28, 0.22))
    add_empty("Socket_Wheel_FR", root, ( 0.62, -0.28, 0.22))
    add_empty("Socket_Wheel_RL", root, (-0.62,  0.28, 0.22))
    add_empty("Socket_Wheel_RR", root, ( 0.62,  0.28, 0.22))
    add_empty("Mount_Shelf_Rear_1", root, (-0.30, -0.34, H))
    add_empty("Mount_Shelf_Rear_2", root, ( 0.30, -0.34, H))
    add_empty("Socket_Awning", root, (0, 0, 1.88))
    add_empty("Socket_Signboard", root, (0, -0.38, 1.76))
    return root

def build_t2(offset=(0,0,0)):
    root = new_root("Thela_T2_ClassicIron")
    root.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.65, 0.32)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.55, 0.42)
    verm  = get_mat("Mat_Vermilion", "Vermilion", 0.05, 0.48)
    teal  = get_mat("Mat_RoyalTeal", "RoyalTeal", 0.05, 0.48)
    brass = get_mat("Mat_Brass", "Brass", 0.78, 0.28)

    W, H, D = 1.92, 0.98, 0.92
    # Lower painted body
    add_box("BodyBox", root, (W-0.08, D-0.08, 0.64), (0, 0, 0.60), mat=verm)
    add_box("TrimBand", root, (W-0.04, D-0.04, 0.08), (0, 0, 0.32), mat=teal)
    # Lockable double doors on rear (+Y side)
    door_l = add_empty("Door_L", root, (-0.36, D/2-0.02, 0.60))
    add_box("Door_L_Panel", door_l, (0.38, 0.03, 0.46), (0.19, 0, 0), mat=teal)
    add_cyl("Door_L_Knob", door_l, 0.018, 0.04, (0.32, 0.025, 0), rot=(math.radians(90),0,0), mat=brass)
    door_r = add_empty("Door_R", root, (0.36, D/2-0.02, 0.60))
    add_box("Door_R_Panel", door_r, (0.38, 0.03, 0.46), (-0.19, 0, 0), mat=teal)
    add_cyl("Door_R_Knob", door_r, 0.018, 0.04, (-0.32, 0.025, 0), rot=(math.radians(90),0,0), mat=brass)
    # Brushed steel top deck
    add_box("SteelDeck", root, (W, D, 0.05), (0, 0, H-0.025), mat=steel)
    # 4 tubular steel canopy poles to 2.24m
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx*(W/2-0.04), sy*(D/2-0.04)
            add_cyl(f"Pole_{sx}_{sy}", root, 0.026, 2.24-0.28, (px, py, 0.28+(2.24-0.28)/2), mat=sdark)
    # Push handle on -X side
    for sy in (-1, 1):
        add_cyl(f"PushBar_{sy}", root, 0.022, 0.28, (-W/2-0.12, sy*0.26, H-0.08), rot=(0,math.radians(90),0), mat=sdark)
    add_cyl("PushGrip", root, 0.026, 0.62, (-W/2-0.26, 0, H-0.08), rot=(math.radians(90),0,0), mat=verm)

    add_empty("Socket_Wheel_FL", root, (-0.88, -0.36, 0.25))
    add_empty("Socket_Wheel_FR", root, ( 0.88, -0.36, 0.25))
    add_empty("Socket_Wheel_RL", root, (-0.88,  0.36, 0.25))
    add_empty("Socket_Wheel_RR", root, ( 0.88,  0.36, 0.25))
    for i, x in enumerate((-0.66, -0.22, 0.22, 0.66), 1):
        add_empty(f"Mount_Shelf_Rear_{i}", root, (x, -0.38, H))
    add_empty("Mount_SideWing_L", root, (-0.96, 0, H))
    add_empty("Socket_Awning", root, (0, 0, 2.24))
    add_empty("Socket_Lights", root, (0, -0.44, 2.12))
    add_empty("Socket_Garland", root, (0, -0.46, 2.08))
    add_empty("Socket_Tablecloth", root, (0, 0, 0))
    add_empty("Socket_Signboard", root, (0, -0.44, 2.10))
    return root

def build_t3(offset=(0,0,0)):
    root = new_root("Thela_T3_FlagshipChauraha")
    root.location = offset
    steel = get_mat("Mat_Steel", "Steel", 0.68, 0.30)
    sdark = get_mat("Mat_SteelDark", "SteelDark", 0.60, 0.38)
    teal  = get_mat("Mat_RoyalTeal", "RoyalTeal", 0.08, 0.44)
    mari  = get_mat("Mat_Marigold", "Marigold", 0.05, 0.45)

    W, H, D = 2.85, 1.02, 1.12
    # Twin underside cabinets
    add_box("Cab_L", root, (0.98, D-0.12, 0.64), (-0.84, 0, 0.64), mat=teal)
    add_box("Cab_R", root, (0.98, D-0.12, 0.64), ( 0.84, 0, 0.64), mat=teal)
    add_box("LowerBay", root, (W-0.14, D-0.10, 0.05), (0, 0, 0.30), mat=sdark)
    add_box("TrimAccent", root, (W-0.06, D-0.06, 0.06), (0, 0, 0.94), mat=mari)
    # Deep steel deck + 2cm raised spill lip
    add_box("SteelDeck", root, (W, D, 0.05), (0, 0, H-0.025), mat=steel)
    for sy in (-1, 1):
        add_box(f"LipY_{sy}", root, (W, 0.03, 0.025), (0, sy*(D/2-0.015), H+0.012), mat=steel)
    for sx in (-1, 1):
        add_box(f"LipX_{sx}", root, (0.03, D, 0.025), (sx*(W/2-0.015), 0, H+0.012), mat=steel)
    # Electric extension strip box
    add_box("PowerStripBox", root, (0.28, 0.08, 0.06), (0.0, D/2-0.06, H-0.12), mat=sdark)
    # 4 heavy angle-iron poles to 2.42m
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx*(W/2-0.045), sy*(D/2-0.045)
            add_box(f"Post_{sx}_{sy}", root, (0.06, 0.06, 2.42-0.28), (px, py, 0.28+(2.42-0.28)/2), mat=sdark)
    # Top perimeter tie bars
    add_box("TopBar_F", root, (W-0.06, 0.045, 0.045), (0, -D/2+0.045, 2.40), mat=sdark)
    add_box("TopBar_B", root, (W-0.06, 0.045, 0.045), (0,  D/2-0.045, 2.40), mat=sdark)

    add_empty("Socket_Wheel_FL", root, (-1.30, -0.46, 0.28))
    add_empty("Socket_Wheel_FR", root, ( 1.30, -0.46, 0.28))
    add_empty("Socket_Wheel_RL", root, (-1.30,  0.46, 0.28))
    add_empty("Socket_Wheel_RR", root, ( 1.30,  0.46, 0.28))
    for i, x in enumerate((-1.10, -0.66, -0.22, 0.22, 0.66, 1.10), 1):
        add_empty(f"Mount_Shelf_Rear_{i}", root, (x, -0.46, H))
    add_empty("Mount_Shelf_Overhead", root, (0, -0.22, 2.15))
    add_empty("Mount_SideWing_L", root, (-1.425, 0, H))
    add_empty("Mount_SideWing_R", root, ( 1.425, 0, H))
    add_empty("Socket_PowerStrip", root, (0, 0.50, H-0.12))
    add_empty("Socket_Awning", root, (0, 0, 2.42))
    add_empty("Socket_Lights", root, (0, -0.52, 2.28))
    add_empty("Socket_Garland", root, (0, -0.54, 2.24))
    add_empty("Socket_Tablecloth", root, (0, 0, 0))
    add_empty("Socket_Signboard", root, (0, -0.52, 2.28))
    return root

def run():
    clear_scene()
    a1 = build_t1((-2.8, 0, 0))
    a2 = build_t2(( 0.0, 0, 0))
    a3 = build_t3(( 3.4, 0, 0))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, "spec_batch1_chassis.blend"))
    png = render_sheet("batch1_chassis.png", cam_loc=(1.8, -6.8, 2.7), target=(0.4, 0, 1.0))
    # Export each centered at world origin!
    exported = []
    for root, name in ((a1, "Thela_T1_CrateCart"), (a2, "Thela_T2_ClassicIron"), (a3, "Thela_T3_FlagshipChauraha")):
        root.location = (0, 0, 0)
        exported.append(export_fbx(root, name))
    return {"exported": exported, "preview": png}
