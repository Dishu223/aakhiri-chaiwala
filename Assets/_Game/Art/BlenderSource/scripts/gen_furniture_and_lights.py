"""
gen_furniture_and_lights.py
---------------------------
Generates stylized mid-poly Indian chai-tapri furniture, warm dusk lamps & props:
  - Furn_PlasticStool   (H=0.43m, D=0.34m; ribbed underside & center finger hole)
  - Furn_FoldingChair   (SeatH=0.46m, BackH=0.84m; tubular steel + curved slat seat/back)
  - Furn_TeaTable       (H=0.58m, Top=0.76x0.76m; folding steel + beveled laminate top)
  - Furn_CharpaiBench   (1.42x0.44x0.64m; lathe legs + cross-woven rope grid!)
  - Lamp_BrassLantern   (H=0.245m)
  - Lamp_Hurricane      (H=0.245m)
  - Lamp_ClayDiya       (D=0.088m; pinched spout + glowing flame!)
  - Prop_Dustbin        (H=0.56m)
  - Prop_Chatai_Mat     (woven striped mat + rolled edge)
  - Prop_Smartphone     (0.078x0.162x0.011m; rounded body, camera bump, brass rim)
"""

from __future__ import annotations

import math
from typing import Dict, List

import bpy
import bmesh
from mathutils import Matrix, Vector

from asset_scale_spec import (
    AssetScaleSpec,
    build_palette_materials,
    finalize_bmesh,
    get_or_create_collection,
    join_objects_into_mesh,
    make_beveled_box,
    make_cylinder,
    make_lathe,
    make_sphere_uv,
    make_torus,
    make_tube_along_points,
    sample_bezier_quad,
    sample_catenary,
)


def build_plastic_stool(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    h = AssetScaleSpec.PLASTIC_STOOL_HEIGHT      # 0.43
    d = AssetScaleSpec.PLASTIC_STOOL_DIAMETER    # 0.34
    r_top = d * 0.5
    parts: List[bpy.types.Object] = []
    mat_blue = mats["PlasticBlue"]

    # Molded round top seat WITH actual center finger hole (lathe inner/outer loop!)
    hole_r = 0.022
    seat_bot = h - 0.042
    profile = [
        (hole_r, seat_bot + 0.012),
        (hole_r, h - 0.008),
        (hole_r + 0.008, h),
        (r_top - 0.022, h),
        (r_top, h - 0.010),
        (r_top + 0.003, seat_bot + 0.010),
        (r_top - 0.006, seat_bot),
        (r_top - 0.020, seat_bot + 0.002),
        (r_top - 0.022, h - 0.024),
        (hole_r + 0.014, h - 0.024),
        (hole_r + 0.008, seat_bot + 0.012),
    ]
    parts.append(
        make_lathe("PS_Seat", profile, mat_blue, col, segments=36, close_loop=True)
    )

    # Radial under-seat stiffening ribs (6 clean ribs radiating from center ring)
    for i in range(6):
        ang = math.tau * i / 6.0
        rx = (hole_r + 0.012 + (r_top - 0.026)) * 0.5 * math.cos(ang)
        ry = (hole_r + 0.012 + (r_top - 0.026)) * 0.5 * math.sin(ang)
        rib_len = (r_top - 0.026) - (hole_r + 0.012)
        parts.append(
            make_beveled_box(
                f"PS_Rib{i}", (rib_len, 0.010, 0.026), mat_blue, col,
                loc=(rx, ry, seat_bot + 0.010), rot=(0.0, 0.0, ang), bevel=0.002,
            )
        )

    # Inner stiffening ring collar under seat
    parts.append(
        make_torus(
            "PS_UnderRing", major_radius=r_top * 0.44, minor_radius=0.008,
            mat=mat_blue, col=col, major_segments=28, minor_segments=8, loc=(0.0, 0.0, seat_bot + 0.004),
        )
    )

    # 4 splayed tapered molded plastic legs + non-slip dark rubber foot caps
    top_spread = r_top * 0.62
    bot_spread = r_top * 0.90
    for i in range(4):
        ang = math.pi * 0.25 + math.tau * i / 4.0
        p_top = Vector((top_spread * math.cos(ang), top_spread * math.sin(ang), seat_bot + 0.012))
        p_bot = Vector((bot_spread * math.cos(ang), bot_spread * math.sin(ang), 0.014))
        pts = [p_top, p_top.lerp(p_bot, 0.5), p_bot]
        parts.append(
            make_tube_along_points(
                f"PS_Leg{i}", pts, 0.020, mat_blue, col,
                radial_segments=12, radii=[0.026, 0.021, 0.016],
            )
        )
        # Molded vertical outer rib spine on each leg
        r_top_pt = p_top + Vector((math.cos(ang) * 0.016, math.sin(ang) * 0.016, -0.02))
        r_bot_pt = p_bot + Vector((math.cos(ang) * 0.010, math.sin(ang) * 0.010, 0.02))
        parts.append(
            make_tube_along_points(
                f"PS_LegRib{i}", [r_top_pt, r_bot_pt], 0.007, mat_blue, col, radial_segments=8,
            )
        )
        # Rubber foot pad flush on z=0
        parts.append(
            make_cylinder(
                f"PS_Foot{i}", 0.020, 0.018, 0.018, mats["RubberDark"], col,
                segments=12, loc=(p_bot.x, p_bot.y, 0.009), bevel=0.003,
            )
        )

    # Lower cross-brace perimeter ring linking all 4 legs
    brace_z = h * 0.34
    brace_r = top_spread + (bot_spread - top_spread) * ((seat_bot + 0.012 - brace_z) / (seat_bot - 0.002))
    leg_pts = []
    for i in range(4):
        ang = math.pi * 0.25 + math.tau * i / 4.0
        leg_pts.append(Vector((brace_r * math.cos(ang), brace_r * math.sin(ang), brace_z)))
    for i in range(4):
        p0, p1 = leg_pts[i], leg_pts[(i + 1) % 4]
        parts.append(
            make_tube_along_points(
                f"PS_Brace{i}", [p0, p1], 0.011, mat_blue, col, radial_segments=10,
            )
        )

    return join_objects_into_mesh("Furn_PlasticStool", parts, col, origin_mode="BOTTOM_CENTER")


def build_folding_chair(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    seat_h = AssetScaleSpec.FOLDING_CHAIR_SEAT_HEIGHT   # 0.46
    back_h = AssetScaleSpec.FOLDING_CHAIR_BACK_HEIGHT   # 0.84
    w = 0.43
    d = 0.45
    hw = w * 0.5
    parts: List[bpy.types.Object] = []

    # Tubular steel X-frame on left & right sides
    for s in (-1, 1):
        sx = s * (hw - 0.012)
        # Main long leg curving up into backrest post
        back_pts = [
            (sx, -d * 0.42, 0.012),
            (sx, 0.02, seat_h * 0.56),
            (sx, d * 0.38, seat_h + 0.02),
            (sx, d * 0.46, back_h - 0.02),
        ]
        parts.append(
            make_tube_along_points(f"FC_BackTube_{s:+d}", back_pts, 0.012, mats["SteelDark"], col, radial_segments=12)
        )
        # Crossing front leg
        front_pts = [
            (sx, d * 0.40, 0.012),
            (sx, 0.00, seat_h * 0.56),
            (sx, -d * 0.34, seat_h - 0.01),
        ]
        parts.append(
            make_tube_along_points(f"FC_FrontTube_{s:+d}", front_pts, 0.012, mats["SteelDark"], col, radial_segments=12)
        )
        # Side seat support bar
        parts.append(
            make_tube_along_points(
                f"FC_SeatBar_{s:+d}",
                [(sx, -d * 0.34, seat_h - 0.01), (sx, d * 0.36, seat_h - 0.01)],
                0.010, mats["SteelDark"], col, radial_segments=10,
            )
        )
        # Pivot brass rivet bolt at X intersection
        parts.append(
            make_cylinder(
                f"FC_Pivot_{s:+d}", 0.013, 0.013, 0.036, mats["Brass"], col,
                segments=12, loc=(sx, 0.01, seat_h * 0.56), rot=(0.0, math.pi * 0.5, 0.0), bevel=0.003,
            )
        )
        # Rubber foot caps
        for fy in (-d * 0.42, d * 0.40):
            parts.append(
                make_cylinder(
                    f"FC_Cap_{s:+d}_{fy:+.2f}", 0.016, 0.014, 0.022, mats["RubberDark"], col,
                    segments=12, loc=(sx, fy, 0.011), bevel=0.003,
                )
            )

    # Top curved arch linking backrest tubes
    arch_pts = sample_bezier_quad(
        (-hw + 0.012, d * 0.46, back_h - 0.02),
        (0.0, d * 0.48, back_h + 0.015),
        (hw - 0.012, d * 0.46, back_h - 0.02),
        steps=10,
    )
    parts.append(
        make_tube_along_points("FC_TopArch", arch_pts, 0.012, mats["SteelDark"], col, radial_segments=10)
    )
    # Front & rear horizontal stretcher bars
    for (sy, sz) in ((-d * 0.33, 0.14), (d * 0.31, 0.14)):
        parts.append(
            make_cylinder(
                f"FC_Stretch_{sy:+.2f}", 0.009, 0.009, w - 0.024, mats["SteelDark"], col,
                segments=10, loc=(0.0, sy, sz), rot=(0.0, math.pi * 0.5, 0.0),
            )
        )

    # Curved slat/canvas seat pan (4 gently contoured rounded slats)
    seat_mat = mats["RoyalTeal"]
    for i in range(4):
        t = (i + 0.5) / 4.0
        sy = -d * 0.32 + t * (d * 0.64)
        dip = -0.012 * math.sin(math.pi * t)
        parts.append(
            make_beveled_box(
                f"FC_SeatSlat{i}", (w - 0.048, 0.068, 0.018), seat_mat, col,
                loc=(0.0, sy, seat_h + 0.002 + dip), bevel=0.006, segments=2,
            )
        )
    # Slightly curved backrest band (2 horizontal contoured panels)
    for i, bz in enumerate((back_h - 0.21, back_h - 0.09)):
        by = d * 0.42 + i * 0.025
        # Build gentle arc of 3 segments or curved beveled bar
        parts.append(
            make_beveled_box(
                f"FC_BackSlat{i}", (w - 0.036, 0.024, 0.092), seat_mat, col,
                loc=(0.0, by, bz), rot=(math.radians(-11.0), 0.0, 0.0), bevel=0.008, segments=3,
            )
        )
        for s in (-1, 1):
            parts.append(
                make_sphere_uv(
                    f"FC_BackRiv_{i}_{s:+d}", 0.0065, mats["Brass"], col,
                    loc=(s * (hw - 0.034), by - 0.013, bz),
                )
            )

    return join_objects_into_mesh("Furn_FoldingChair", parts, col, origin_mode="BOTTOM_CENTER")


def build_tea_table(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    h = AssetScaleSpec.TEA_TABLE_HEIGHT           # 0.58
    tw, td = AssetScaleSpec.TEA_TABLE_TOP_SIZE    # 0.76, 0.76
    top_thick = 0.030
    parts: List[bpy.types.Object] = []

    # Beveled laminate tabletop (WallCream) + brushed aluminum protective edge band
    parts.append(
        make_beveled_box(
            "TT_Top", (tw, td, top_thick), mats["WallCream"], col,
            loc=(0.0, 0.0, h - top_thick * 0.5), bevel=0.009, segments=3,
        )
    )
    parts.append(
        make_beveled_box(
            "TT_EdgeBand", (tw + 0.008, td + 0.008, top_thick * 0.56), mats["Steel"], col,
            loc=(0.0, 0.0, h - top_thick * 0.5), bevel=0.006, segments=2,
        )
    )
    # Recessed decorative wooden trim inset underneath top
    parts.append(
        make_beveled_box(
            "TT_UnderFrame", (tw - 0.14, td - 0.14, 0.024), mats["AgedTeak"], col,
            loc=(0.0, 0.0, h - top_thick - 0.010), bevel=0.004,
        )
    )

    # Folding tubular steel X-legs on both ±X sides
    leg_z_top = h - top_thick - 0.014
    for s in (-1, 1):
        lx = s * (tw * 0.36)
        parts.append(
            make_tube_along_points(
                f"TT_LegA_{s:+d}", [(lx, -td * 0.38, 0.014), (lx, td * 0.36, leg_z_top)],
                0.014, mats["SteelDark"], col, radial_segments=12,
            )
        )
        parts.append(
            make_tube_along_points(
                f"TT_LegB_{s:+d}", [(lx, td * 0.38, 0.014), (lx, -td * 0.36, leg_z_top)],
                0.014, mats["SteelDark"], col, radial_segments=12,
            )
        )
        # Pivot bolt
        parts.append(
            make_cylinder(
                f"TT_Pivot_{s:+d}", 0.015, 0.015, 0.042, mats["Brass"], col,
                segments=12, loc=(lx, 0.0, leg_z_top * 0.5), rot=(0.0, math.pi * 0.5, 0.0), bevel=0.003,
            )
        )
        # Rubber foot caps
        for fy in (-td * 0.38, td * 0.38):
            parts.append(
                make_cylinder(
                    f"TT_Foot_{s:+d}_{fy:+.2f}", 0.019, 0.016, 0.024, mats["RubberDark"], col,
                    segments=12, loc=(lx, fy, 0.012), bevel=0.003,
                )
            )
    # Cross stabilizer bar linking X pivots
    parts.append(
        make_cylinder(
            "TT_CrossBar", 0.012, 0.012, tw * 0.72, mats["SteelDark"], col,
            segments=12, loc=(0.0, 0.0, leg_z_top * 0.5), rot=(0.0, math.pi * 0.5, 0.0),
        )
    )
    # Upper mounting bars under tabletop
    for sy in (-1, 1):
        parts.append(
            make_cylinder(
                f"TT_TopBar_{sy:+d}", 0.011, 0.011, tw * 0.74, mats["IronDark"], col,
                segments=10, loc=(0.0, sy * td * 0.36, leg_z_top), rot=(0.0, math.pi * 0.5, 0.0),
            )
        )

    return join_objects_into_mesh("Furn_TeaTable", parts, col, origin_mode="BOTTOM_CENTER")


def build_charpai_bench(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    w, h, d = AssetScaleSpec.CHARPAI_BENCH_SIZE   # 1.42, 0.44, 0.64
    hw, hd = w * 0.5, d * 0.5
    leg_x = hw - 0.065
    leg_y = hd - 0.055
    rail_z = h - 0.032
    parts: List[bpy.types.Object] = []

    # 4 lathe-turned wooden charpai legs (classic rounded Indian paya silhouette!)
    leg_prof = [
        (0.0, 0.0),
        (0.024, 0.0),
        (0.028, 0.018),
        (0.020, 0.055),
        (0.036, 0.140),
        (0.022, 0.215),
        (0.032, 0.250),
        (0.028, rail_z - 0.06),
        (0.034, rail_z + 0.042),
        (0.028, rail_z + 0.060),
        (0.0, rail_z + 0.068),
    ]
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(
                make_lathe(
                    f"CP_Leg_{sx:+d}_{sy:+d}", leg_prof, mats["DarkWood"], col,
                    segments=20, loc=(sx * leg_x, sy * leg_y, 0.0),
                )
            )
            # Decorative brass band collar
            parts.append(
                make_torus(
                    f"CP_Ring_{sx:+d}_{sy:+d}", 0.032, 0.0055, mats["Brass"], col,
                    major_segments=18, minor_segments=8, loc=(sx * leg_x, sy * leg_y, 0.14),
                )
            )

    # Heavy chamfered timber rails (long sides & end rails)
    for sy in (-1, 1):
        parts.append(
            make_beveled_box(
                f"CP_RailLong_{sy:+d}", (w, 0.056, 0.064), mats["AgedTeak"], col,
                loc=(0.0, sy * leg_y, rail_z), bevel=0.010, segments=2,
            )
        )
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"CP_RailEnd_{sx:+d}", (0.056, d, 0.064), mats["AgedTeak"], col,
                loc=(sx * leg_x, 0.0, rail_z), bevel=0.010, segments=2,
            )
        )

    # Genuine CROSS-WOVEN rope grid (slightly sagging catenary weave with alternating over/under!)
    rope_z = rail_z + 0.030
    inner_x = leg_x - 0.028
    inner_y = leg_y - 0.028
    num_long = 7    # ropes along X
    num_cross = 15  # ropes along Y

    for i in range(num_long):
        ry = -inner_y + (2.0 * inner_y) * (i + 0.5) / num_long
        pts = []
        steps = 16
        for k in range(steps + 1):
            t = k / steps
            x = -inner_x + 2.0 * inner_x * t
            sag = 0.022 * 4.0 * t * (1.0 - t)
            weave = 0.0045 * (1.0 if (k + i) % 2 == 0 else -1.0)
            pts.append(Vector((x, ry, rope_z - sag + weave)))
        parts.append(
            make_tube_along_points(f"CP_RopeX_{i}", pts, 0.0085, mats["RopeTan"], col, radial_segments=7)
        )

    for j in range(num_cross):
        rx = -inner_x + (2.0 * inner_x) * (j + 0.5) / num_cross
        pts = []
        steps = 10
        for k in range(steps + 1):
            t = k / steps
            y = -inner_y + 2.0 * inner_y * t
            sag = 0.018 * 4.0 * t * (1.0 - t)
            weave = 0.0045 * (-1.0 if (k + j) % 2 == 0 else 1.0)
            pts.append(Vector((rx, y, rope_z - sag + weave)))
        r_mat = mats["RopeTan"] if (j % 3 != 1) else mats["Vermilion"]
        parts.append(
            make_tube_along_points(f"CP_RopeY_{j}", pts, 0.0085, r_mat, col, radial_segments=7)
        )

    return join_objects_into_mesh("Furn_CharpaiBench", parts, col, origin_mode="BOTTOM_CENTER")


def build_brass_lantern(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    h = AssetScaleSpec.LANTERN_HEIGHT  # 0.245
    parts: List[bpy.types.Object] = []

    # Stepped lathe brass oil base
    base_prof = [
        (0.0, 0.0),
        (0.068, 0.0),
        (0.072, 0.008),
        (0.064, 0.022),
        (0.056, 0.044),
        (0.042, 0.056),
        (0.046, 0.064),
        (0.0, 0.064),
    ]
    parts.append(make_lathe("BL_Base", base_prof, mats["Brass"], col, segments=28))

    # Inner glass chimney globe
    glass_prof = [
        (0.038, 0.062),
        (0.052, 0.112),
        (0.046, 0.156),
        (0.034, 0.178),
        (0.028, 0.178),
        (0.040, 0.154),
        (0.046, 0.112),
        (0.032, 0.062),
    ]
    parts.append(make_lathe("BL_Glass", glass_prof, mats["GlassTint"], col, segments=24, close_loop=True))

    # Glowing wick flame core
    parts.append(
        make_sphere_uv("BL_Flame", 0.014, mats["FlameOrange"], col, loc=(0.0, 0.0, 0.105), scale=(0.8, 0.8, 1.8))
    )

    # 4 protective vertical brass cage wires
    for i in range(4):
        ang = math.tau * i / 4.0
        pts = [
            (0.056 * math.cos(ang), 0.056 * math.sin(ang), 0.052),
            (0.064 * math.cos(ang), 0.064 * math.sin(ang), 0.115),
            (0.052 * math.cos(ang), 0.052 * math.sin(ang), 0.178),
        ]
        parts.append(
            make_tube_along_points(f"BL_Cage{i}", pts, 0.0038, mats["Brass"], col, radial_segments=8)
        )
    parts.append(
        make_torus("BL_CageRing", 0.064, 0.0038, mats["Brass"], col, major_segments=24, minor_segments=8, loc=(0, 0, 0.115))
    )

    # Domed louvered vent cap
    cap_prof = [
        (0.0, h - 0.025),
        (0.054, 0.174),
        (0.060, 0.180),
        (0.044, 0.198),
        (0.032, 0.212),
        (0.018, 0.220),
        (0.0, h - 0.018),
    ]
    parts.append(make_lathe("BL_Cap", cap_prof, mats["Brass"], col, segments=26))

    # Top hanging ring + arched wire bail handle
    parts.append(
        make_torus("BL_TopRing", 0.018, 0.004, mats["Brass"], col, major_segments=16, minor_segments=8, loc=(0, 0, h - 0.014), rot=(math.pi * 0.5, 0, 0))
    )
    bail_pts = sample_bezier_quad((-0.054, 0.0, 0.176), (0.0, -0.072, h + 0.032), (0.054, 0.0, 0.176), steps=14)
    parts.append(
        make_tube_along_points("BL_Bail", bail_pts, 0.004, mats["Brass"], col, radial_segments=8)
    )

    return join_objects_into_mesh("Lamp_BrassLantern", parts, col, origin_mode="BOTTOM_CENTER")


def build_hurricane_lamp(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    h = AssetScaleSpec.LANTERN_HEIGHT  # 0.245
    parts: List[bpy.types.Object] = []

    # Iconic painted vermilion fuel tank base
    tank_prof = [
        (0.0, 0.0),
        (0.070, 0.0),
        (0.076, 0.010),
        (0.074, 0.038),
        (0.052, 0.058),
        (0.026, 0.064),
        (0.0, 0.064),
    ]
    parts.append(make_lathe("HL_Tank", tank_prof, mats["Vermilion"], col, segments=28))
    # Brass filler cap & wick thumbwheel
    parts.append(
        make_cylinder("HL_FillerCap", 0.010, 0.010, 0.012, mats["Brass"], col, segments=12, loc=(0.044, -0.022, 0.052), rot=(0.4, 0.5, 0.0))
    )
    parts.append(
        make_cylinder("HL_WickStem", 0.003, 0.003, 0.028, mats["Brass"], col, segments=8, loc=(0.034, -0.01, 0.068), rot=(0.0, math.pi * 0.5, 0.0))
    )
    parts.append(
        make_cylinder("HL_ThumbWheel", 0.010, 0.010, 0.004, mats["Brass"], col, segments=12, loc=(0.050, -0.01, 0.068), rot=(0.0, math.pi * 0.5, 0.0))
    )

    # Twin curved side air tubes (classic hurricane lamp silhouette!)
    for s in (-1, 1):
        tube_pts = sample_bezier_quad(
            (s * 0.058, 0.0, 0.042),
            (s * 0.092, 0.0, 0.130),
            (s * 0.032, 0.0, 0.194),
            steps=14,
        )
        parts.append(
            make_tube_along_points(f"HL_AirTube_{s:+d}", tube_pts, 0.0105, mats["Vermilion"], col, radial_segments=10)
        )

    # Bulbous hurricane glass globe
    glass_prof = [
        (0.032, 0.064),
        (0.056, 0.096),
        (0.058, 0.130),
        (0.042, 0.166),
        (0.030, 0.178),
        (0.026, 0.178),
        (0.036, 0.162),
        (0.052, 0.130),
        (0.050, 0.096),
        (0.028, 0.064),
    ]
    parts.append(make_lathe("HL_Glass", glass_prof, mats["GlassTint"], col, segments=26, close_loop=True))
    parts.append(
        make_sphere_uv("HL_Flame", 0.015, mats["FlameOrange"], col, loc=(0.0, 0.0, 0.104), scale=(0.8, 0.8, 1.9))
    )

    # Top chimney hood
    hood_prof = [
        (0.0, 0.174),
        (0.040, 0.176),
        (0.042, 0.196),
        (0.054, 0.204),
        (0.046, 0.214),
        (0.026, 0.228),
        (0.0, h - 0.012),
    ]
    parts.append(make_lathe("HL_Hood", hood_prof, mats["Vermilion"], col, segments=24))
    bail_pts = sample_bezier_quad((-0.072, 0.0, 0.145), (0.0, 0.0, h + 0.036), (0.072, 0.0, 0.145), steps=14)
    parts.append(
        make_tube_along_points("HL_Bail", bail_pts, 0.0038, mats["Steel"], col, radial_segments=8)
    )

    return join_objects_into_mesh("Lamp_Hurricane", parts, col, origin_mode="BOTTOM_CENTER")


def build_clay_diya(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    diam = AssetScaleSpec.DIYA_DIAMETER  # 0.088
    r_max = diam * 0.5
    parts: List[bpy.types.Object] = []

    # Lathe-turned terracotta bowl deformed smoothly at -Y to form pinched pouring spout!
    bm = bmesh.new()
    segs = 32
    prof = [
        (0.0, 0.0),
        (r_max * 0.48, 0.0),
        (r_max * 0.68, 0.007),
        (r_max * 0.90, 0.018),
        (r_max, 0.027),
        (r_max * 0.92, 0.029),
        (r_max * 0.78, 0.020),
        (r_max * 0.50, 0.009),
        (0.0, 0.008),
    ]
    rings = []
    for r, z in prof:
        if r <= 1e-5:
            rings.append([bm.verts.new((0.0, 0.0, z))])
        else:
            ring = []
            for s in range(segs):
                ang = math.tau * s / segs
                x = r * math.cos(ang)
                y = r * math.sin(ang)
                # Pinch spout toward -Y (ang ≈ 3*pi/2)
                spout_dir = max(0.0, -math.sin(ang))
                pinch = spout_dir ** 5
                y -= pinch * r_max * 0.44 * (r / r_max)
                x *= (1.0 - pinch * 0.28)
                z_out = z + pinch * 0.008 * (r / r_max)
                ring.append(bm.verts.new((x, y, z_out)))
            rings.append(ring)

    # Connect rings
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        if len(r0) == 1:
            for s in range(segs):
                sn = (s + 1) % segs
                bm.faces.new((r0[0], r1[sn], r1[s]))
        elif len(r1) == 1:
            for s in range(segs):
                sn = (s + 1) % segs
                bm.faces.new((r0[s], r0[sn], r1[0]))
        else:
            for s in range(segs):
                sn = (s + 1) % segs
                bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))

    parts.append(finalize_bmesh(bm, "Diya_Bowl", mats["TerracottaCup"], col, smooth=True))

    # Ghee / oil pool inside bowl
    parts.append(
        make_cylinder("Diya_Oil", r_max * 0.68, r_max * 0.72, 0.004, mats["FoilGold"], col, segments=22, loc=(0.0, 0.0, 0.015))
    )
    # Cotton wick stretching into pinched spout
    wick_pts = [(0.0, -0.010, 0.016), (0.0, -r_max * 0.85, 0.024), (0.0, -r_max * 1.12, 0.036)]
    parts.append(
        make_tube_along_points("Diya_Wick", wick_pts, 0.0032, mats["PaperCream"], col, radial_segments=8)
    )
    # Outer glowing orange teardrop flame + warm bright core
    flame_y = -r_max * 1.12
    parts.append(
        make_sphere_uv("Diya_FlameOuter", 0.011, mats["FlameOrange"], col, loc=(0.0, flame_y, 0.052), scale=(0.75, 0.75, 1.85))
    )
    parts.append(
        make_sphere_uv("Diya_FlameCore", 0.006, mats["WarmBulbGlow"], col, loc=(0.0, flame_y, 0.048), scale=(0.75, 0.75, 1.6))
    )

    return join_objects_into_mesh("Lamp_ClayDiya", parts, col, origin_mode="BOTTOM_CENTER")


def build_dustbin(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    h = AssetScaleSpec.DUSTBIN_HEIGHT  # 0.56
    r_bot = 0.142
    r_top = 0.178
    body_h = h * 0.80
    parts: List[bpy.types.Object] = []

    # Fluted plastic drum body with thick reinforced top lip
    prof = [
        (0.0, 0.0),
        (r_bot * 0.94, 0.0),
        (r_bot, 0.012),
        (r_bot + 0.016, body_h * 0.45),
        (r_top - 0.006, body_h - 0.028),
        (r_top + 0.014, body_h - 0.020),
        (r_top + 0.016, body_h),
        (r_top - 0.008, body_h),
        (r_top - 0.012, body_h - 0.030),
        (r_bot - 0.010, 0.016),
        (0.0, 0.016),
    ]
    parts.append(make_lathe("DB_Body", prof, mats["PlasticBlue"], col, segments=28))

    # Molded vertical stiffening ribs around outer barrel
    for i in range(8):
        ang = math.tau * i / 8.0
        p0 = ((r_bot + 0.002) * math.cos(ang), (r_bot + 0.002) * math.sin(ang), 0.04)
        p1 = ((r_top - 0.006) * math.cos(ang), (r_top - 0.006) * math.sin(ang), body_h - 0.04)
        parts.append(
            make_tube_along_points(f"DB_Rib{i}", [p0, p1], 0.0065, mats["PlasticBlue"], col, radial_segments=6)
        )

    # Side carry handles
    for sx in (-1, 1):
        hp = sample_bezier_quad(
            (sx * (r_top - 0.006), -0.045, body_h - 0.055),
            (sx * (r_top + 0.032), 0.0, body_h - 0.045),
            (sx * (r_top - 0.006), 0.045, body_h - 0.055),
            steps=8,
        )
        parts.append(
            make_tube_along_points(f"DB_Handle_{sx:+d}", hp, 0.009, mats["SteelDark"], col, radial_segments=8)
        )

    # Domed swing lid rim + pivoting angled flap door
    lid_prof = [
        (r_top + 0.010, body_h - 0.006),
        (r_top + 0.012, body_h + 0.020),
        (r_top * 0.86, h * 0.94),
        (r_top * 0.62, h),
        (r_top * 0.56, h - 0.010),
        (r_top * 0.78, h * 0.91),
    ]
    parts.append(make_lathe("DB_Dome", lid_prof, mats["SteelDark"], col, segments=26, close_loop=True))
    parts.append(
        make_beveled_box(
            "DB_SwingFlap", (r_top * 1.05, r_top * 0.86, 0.016), mats["Steel"], col,
            loc=(0.0, -0.012, h - 0.032), rot=(math.radians(14.0), 0.0, 0.0), bevel=0.006,
        )
    )
    parts.append(
        make_cylinder(
            "DB_HingePin", 0.008, 0.008, r_top * 1.24, mats["Brass"], col,
            segments=10, loc=(0.0, 0.0, h - 0.022), rot=(0.0, math.pi * 0.5, 0.0),
        )
    )

    return join_objects_into_mesh("Prop_Dustbin", parts, col, origin_mode="BOTTOM_CENTER")


def build_chatai_mat(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Woven striped Indian chatai floor mat with bound fabric edges & tied rolled end."""
    parts: List[bpy.types.Object] = []
    mw, md, mt = 1.65, 0.92, 0.012
    stripes = 11
    sw = md / stripes

    # Flat woven striped body
    for i in range(stripes):
        sy = -md * 0.5 + sw * (i + 0.5)
        m = mats["ChataiStripe"] if i in (1, 2, 5, 8, 9) else mats["ChataiNatural"]
        parts.append(
            make_beveled_box(
                f"CM_Stripe{i}", (mw - 0.14, sw + 0.002, mt), m, col,
                loc=(-0.07, sy, mt * 0.5), bevel=0.004,
            )
        )
    # Bound edge fabric tape along all edges
    for sy in (-1, 1):
        parts.append(
            make_beveled_box(
                f"CM_TrimY_{sy:+d}", (mw - 0.12, 0.028, mt + 0.004), mats["Vermilion"], col,
                loc=(-0.07, sy * (md * 0.5), mt * 0.5), bevel=0.004,
            )
        )
    parts.append(
        make_beveled_box(
            "CM_TrimEnd", (0.028, md + 0.028, mt + 0.004), mats["Vermilion"], col,
            loc=(-mw * 0.5, 0.0, mt * 0.5), bevel=0.004,
        )
    )

    # Charming rolled end along +X edge with spiral look + twine ties
    roll_r = 0.068
    roll_x = mw * 0.5 - 0.07
    parts.append(
        make_cylinder(
            "CM_RollOuter", roll_r, roll_r, md, mats["ChataiNatural"], col,
            segments=24, loc=(roll_x, 0.0, roll_r), rot=(math.pi * 0.5, 0.0, 0.0), bevel=0.008,
        )
    )
    parts.append(
        make_cylinder(
            "CM_RollInner", roll_r * 0.72, roll_r * 0.72, md + 0.006, mats["ChataiStripe"], col,
            segments=20, loc=(roll_x, 0.0, roll_r), rot=(math.pi * 0.5, 0.0, 0.0), bevel=0.004,
        )
    )
    parts.append(
        make_cylinder(
            "CM_RollCore", roll_r * 0.36, roll_r * 0.36, md + 0.012, mats["DarkWood"], col,
            segments=16, loc=(roll_x, 0.0, roll_r), rot=(math.pi * 0.5, 0.0, 0.0),
        )
    )
    for ty in (-md * 0.28, md * 0.28):
        parts.append(
            make_torus(
                f"CM_Tie_{ty:+.2f}", roll_r + 0.002, 0.006, mats["RopeTan"], col,
                major_segments=20, minor_segments=8, loc=(roll_x, ty, roll_r), rot=(math.pi * 0.5, 0.0, 0.0),
            )
        )

    return join_objects_into_mesh("Prop_Chatai_Mat", parts, col, origin_mode="BOTTOM_CENTER")


def build_smartphone(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Stylized UPI/order smartphone matching AssetScaleSpec (0.078 W x 0.162 H x 0.011 T)."""
    w, h, t = AssetScaleSpec.SMARTPHONE_SIZE  # 0.078, 0.162, 0.011
    parts: List[bpy.types.Object] = []

    # Brass rim outer frame
    parts.append(
        make_beveled_box(
            "SP_Rim", (w, t, h), mats["Brass"], col,
            loc=(0.0, 0.0, h * 0.5), bevel=0.0042, segments=3,
        )
    )
    # Dark slate back & bezel body slightly inset along Y
    parts.append(
        make_beveled_box(
            "SP_Body", (w - 0.004, t + 0.0012, h - 0.004), mats["RubberDark"], col,
            loc=(0.0, 0.0, h * 0.5), bevel=0.0036, segments=3,
        )
    )
    # Glowing front screen (-Y face)
    parts.append(
        make_beveled_box(
            "SP_Screen", (w - 0.010, 0.002, h - 0.016), mats["ScreenGlow"], col,
            loc=(0.0, -t * 0.5 - 0.0005, h * 0.5), bevel=0.002,
        )
    )
    # Stylized UI notification tile & payment button accents
    parts.append(
        make_beveled_box(
            "SP_TileTop", (w - 0.024, 0.0018, 0.042), mats["WallCream"], col,
            loc=(0.0, -t * 0.5 - 0.0012, h * 0.68), bevel=0.0015,
        )
    )
    parts.append(
        make_beveled_box(
            "SP_TileBtn", (w - 0.028, 0.0018, 0.022), mats["MintFresh"], col,
            loc=(0.0, -t * 0.5 - 0.0012, h * 0.30), bevel=0.0015,
        )
    )
    # Rear camera bump island (+Y back) with twin lenses + flash dot
    parts.append(
        make_beveled_box(
            "SP_CamBump", (0.030, 0.005, 0.038), mats["IronDark"], col,
            loc=(-w * 0.22, t * 0.5 + 0.002, h * 0.80), bevel=0.003,
        )
    )
    for lz in (h * 0.84, h * 0.76):
        parts.append(
            make_cylinder(
                f"SP_Lens_{lz:.3f}", 0.007, 0.006, 0.004, mats["GlassTint"], col,
                segments=14, loc=(-w * 0.22, t * 0.5 + 0.005, lz), rot=(math.pi * 0.5, 0.0, 0.0),
            )
        )
    parts.append(
        make_sphere_uv("SP_Flash", 0.003, mats["WarmBulbGlow"], col, loc=(-w * 0.12, t * 0.5 + 0.005, h * 0.84))
    )
    # Side power & volume buttons
    for (bz, blen) in ((h * 0.68, 0.026), (h * 0.58, 0.014)):
        parts.append(
            make_beveled_box(
                f"SP_Btn_{bz:.3f}", (0.003, 0.004, blen), mats["Brass"], col,
                loc=(w * 0.5 + 0.001, 0.0, bz), bevel=0.001,
            )
        )

    return join_objects_into_mesh("Prop_Smartphone", parts, col, origin_mode="BOTTOM_CENTER")


def generate_all(mats: Dict[str, bpy.types.Material] | None = None) -> Dict[str, bpy.types.Object]:
    mats = mats or build_palette_materials()
    col = get_or_create_collection("Furniture_Lights")

    return {
        "Furn_PlasticStool": build_plastic_stool(mats, col),
        "Furn_FoldingChair": build_folding_chair(mats, col),
        "Furn_TeaTable": build_tea_table(mats, col),
        "Furn_CharpaiBench": build_charpai_bench(mats, col),
        "Lamp_BrassLantern": build_brass_lantern(mats, col),
        "Lamp_Hurricane": build_hurricane_lamp(mats, col),
        "Lamp_ClayDiya": build_clay_diya(mats, col),
        "Prop_Dustbin": build_dustbin(mats, col),
        "Prop_Chatai_Mat": build_chatai_mat(mats, col),
        "Prop_Smartphone": build_smartphone(mats, col),
    }
