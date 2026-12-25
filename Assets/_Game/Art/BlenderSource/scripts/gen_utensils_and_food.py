"""
gen_utensils_and_food.py
------------------------
Generates detailed stylized mid-poly Indian chai-tapri utensils, vessels, dabbe,
snacks, chutney bottles, and cleaning tools — exact metric scale from AssetScaleSpec:
  - Cup_Kulhad, Cup_CuttingGlass, Cup_Paper, Cup_SteelTumbler, Prop_Saucer
  - Prop_ChaiPatila (with separate child mesh named "ChaiLiquid"!)
  - Prop_Kettle_Aluminum, Prop_MilkJug, Prop_WaterJug
  - Prop_Stove_Gas, Prop_GasCylinder
  - Prop_Spoon_Tea, Prop_Ladle_Chai, Prop_Strainer_Channi, Prop_Tongs_Chimta, Prop_MortarPestle
  - Dabba_ChaiPatti, Dabba_Sugar, Dabba_Adrak, Dabba_Elaichi, Dabba_KaliMirch
  - Prop_SamosaPlate, Prop_BreadPakoda, Prop_BunMaska, Prop_PohaBowl
  - Prop_ChutneyBottle_Green, Prop_ChutneyBottle_Tamarind
  - Tool_Jhaadu_Broom, Tool_WaterPipe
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
    make_fluted_cup,
    make_lathe,
    make_sphere_uv,
    make_torus,
    make_tube_along_points,
    sample_bezier_cubic,
    sample_bezier_quad,
)


# ==============================================================================
# CUPS & SAUCER
# ==============================================================================
def build_kulhad(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.KULHAD_HEIGHT  # 0.091
    prof = [
        (0.0, 0.0),
        (0.023, 0.0),
        (0.026, 0.006),
        (0.027, 0.022),
        (0.031, 0.040),
        (0.030, 0.044),   # hand-thrown grip groove
        (0.034, 0.056),
        (0.033, 0.060),
        (0.039, 0.084),
        (0.041, h - 0.002),
        (0.038, h),
        (0.035, h - 0.003),
        (0.023, 0.011),
        (0.0, 0.009),
    ]
    obj = make_lathe("Cup_Kulhad", prof, mats["TerracottaCup"], col, segments=32)
    return obj


def build_cutting_glass(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.CUTTING_GLASS_HEIGHT  # 0.094
    return make_fluted_cup(
        "Cup_CuttingGlass",
        r_bottom=0.026,
        r_top=0.035,
        height=h,
        wall=0.0038,
        mat=mats["GlassTint"],
        col=col,
        flutes=12,
        flute_depth=0.0026,
        base_height=0.015,
    )


def build_paper_cup(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.PAPER_CUP_HEIGHT  # 0.091
    parts: List[bpy.types.Object] = []
    # Main tapered printed body with recessed foot rim
    prof = [
        (0.0, 0.006),
        (0.023, 0.006),
        (0.024, 0.0),
        (0.026, 0.0),
        (0.038, h - 0.005),
        (0.035, h - 0.005),
        (0.023, 0.009),
        (0.0, 0.009),
    ]
    parts.append(make_lathe("PC_Body", prof, mats["PaperCream"], col, segments=32))
    # Thick rolled ribbed drinking lip
    parts.append(
        make_torus("PC_Lip", 0.0382, 0.0038, mats["PaperCream"], col, major_segments=32, minor_segments=10, loc=(0, 0, h - 0.0035))
    )
    # Stylized printed chai-band graphic sleeve
    band_prof = [
        (0.0285, h * 0.28),
        (0.0338, h * 0.68),
    ]
    parts.append(make_lathe("PC_Band", band_prof, mats["Vermilion"], col, segments=32))
    # Thin marigold accent stripe
    parts.append(
        make_torus("PC_Accent", 0.0341, 0.0014, mats["Marigold"], col, major_segments=32, minor_segments=8, loc=(0, 0, h * 0.69))
    )
    return join_objects_into_mesh("Cup_Paper", parts, col, origin_mode="BOTTOM_CENTER")


def build_steel_tumbler(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.STEEL_TUMBLER_HEIGHT  # 0.105
    prof = [
        (0.0, 0.0),
        (0.028, 0.0),
        (0.030, 0.005),
        (0.031, 0.045),
        (0.035, 0.088),
        (0.040, h - 0.005),
        (0.044, h - 0.002),  # classic flared Indian steel lip
        (0.042, h),
        (0.037, h - 0.006),
        (0.027, 0.007),
        (0.0, 0.006),
    ]
    return make_lathe("Cup_SteelTumbler", prof, mats["Steel"], col, segments=32)


def build_saucer(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    prof = [
        (0.0, 0.0),
        (0.042, 0.0),
        (0.046, 0.005),
        (0.068, 0.011),
        (0.079, 0.018),
        (0.078, 0.022),
        (0.065, 0.016),
        (0.040, 0.009),
        (0.0, 0.008),
    ]
    return make_lathe("Prop_Saucer", prof, mats["PaperCream"], col, segments=36)


# ==============================================================================
# VESSELS (PATILA w/ ChaiLiquid child, KETTLE, MILK JUG, WATER JUG)
# ==============================================================================
def build_chai_patila(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.PATILA_HEIGHT    # 0.153
    r = AssetScaleSpec.PATILA_DIAMETER * 0.5  # 0.14
    parts: List[bpy.types.Object] = []

    # Thick spun steel cooking vessel with softly rounded base & flared rolled pouring rim
    prof = [
        (0.0, 0.0),
        (r * 0.80, 0.0),
        (r * 0.90, 0.010),
        (r * 0.95, 0.045),
        (r * 0.98, h - 0.022),
        (r * 1.07, h - 0.004),  # flared rolled tapri rim
        (r * 1.06, h),
        (r * 0.98, h - 0.005),
        (r * 0.92, h - 0.022),
        (r * 0.88, 0.014),
        (0.0, 0.010),
    ]
    parts.append(make_lathe("Patila_Body", prof, mats["Aluminum"], col, segments=36))

    # Riveted loop steel handles (side ears)
    for s in (-1, 1):
        hp = sample_bezier_quad(
            (s * (r * 0.97), -0.044, h - 0.046),
            (s * (r * 1.28), 0.0, h - 0.036),
            (s * (r * 0.97), 0.044, h - 0.046),
            steps=10,
        )
        parts.append(
            make_tube_along_points(f"Patila_Ear_{s:+d}", hp, 0.007, mats["SteelDark"], col, radial_segments=10)
        )
        for hy in (-0.044, 0.044):
            parts.append(
                make_sphere_uv(
                    f"Patila_Riv_{s:+d}_{hy:+.3f}", 0.0065, mats["Brass"], col,
                    loc=(s * (r * 0.98), hy, h - 0.046),
                )
            )

    patila_obj = join_objects_into_mesh("Prop_ChaiPatila", parts, col, target_origin=(0.0, 0.0, 0.0))

    # SEPARATE CHILD MESH: ChaiLiquid (Unity animates brew color & height!)
    liq_h = h * 0.62
    liq_obj = make_cylinder(
        "ChaiLiquid",
        radius_bottom=r * 0.88,
        radius_top=r * 0.905,
        height=0.016,
        mat=mats["ChaiBrew"],
        col=col,
        segments=32,
        loc=(0.0, 0.0, liq_h),
        bevel=0.003,
    )
    liq_obj.parent = patila_obj
    liq_obj.matrix_parent_inverse = Matrix.Identity(4)

    return patila_obj


def build_kettle_aluminum(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Iconic Indian tapri aluminum kettle with tapered curved spout, arched bail handle & domed lid."""
    h = AssetScaleSpec.KETTLE_HEIGHT  # 0.22
    parts: List[bpy.types.Object] = []

    # Ribbed squat aluminum body with rolled foot ring
    body_h = h * 0.72
    body_prof = [
        (0.0, 0.0),
        (0.078, 0.0),
        (0.086, 0.008),
        (0.094, 0.032),
        (0.098, 0.068),
        (0.094, 0.076),   # embossed waist rib
        (0.097, 0.086),
        (0.084, 0.125),
        (0.062, body_h - 0.010),
        (0.068, body_h),
        (0.056, body_h),
        (0.052, body_h - 0.012),
        (0.074, 0.118),
        (0.082, 0.016),
        (0.0, 0.012),
    ]
    parts.append(make_lathe("KT_Body", body_prof, mats["Aluminum"], col, segments=34))

    # Domed fitted lid + turned wooden knob
    lid_prof = [
        (0.0, body_h + 0.034),
        (0.032, body_h + 0.030),
        (0.056, body_h + 0.014),
        (0.064, body_h + 0.002),
        (0.054, body_h - 0.004),
        (0.0, body_h + 0.024),
    ]
    parts.append(make_lathe("KT_Lid", lid_prof, mats["Aluminum"], col, segments=28))
    parts.append(
        make_cylinder("KT_KnobStem", 0.008, 0.006, 0.014, mats["Brass"], col, segments=12, loc=(0, 0, body_h + 0.036))
    )
    parts.append(
        make_sphere_uv("KT_Knob", 0.018, mats["DarkWood"], col, loc=(0, 0, body_h + 0.052), scale=(1.1, 1.1, 0.72))
    )

    # Graceful curved tapered gooseneck/tapri pouring spout (-Y side)
    spout_pts = sample_bezier_cubic(
        (0.0, -0.082, 0.046),
        (0.0, -0.148, 0.062),
        (0.0, -0.160, 0.145),
        (0.0, -0.190, 0.172),
        steps=16,
    )
    radii = [0.026 * (1.0 - 0.56 * (i / 16.0)) for i in range(17)]
    parts.append(
        make_tube_along_points("KT_Spout", spout_pts, 0.018, mats["Aluminum"], col, radial_segments=14, radii=radii)
    )
    # Flared brass spout collar at body join
    parts.append(
        make_torus("KT_SpoutCollar", 0.027, 0.005, mats["Brass"], col, major_segments=16, minor_segments=8, loc=(0.0, -0.084, 0.048), rot=(math.radians(78.0), 0.0, 0.0))
    )

    # Arched tubular bail handle with turned wooden grip sleeve
    bail_pts = sample_bezier_quad(
        (-0.072, 0.0, body_h - 0.014),
        (0.0, 0.0, h + 0.052),
        (0.072, 0.0, body_h - 0.014),
        steps=18,
    )
    parts.append(
        make_tube_along_points("KT_Bail", bail_pts, 0.0065, mats["SteelDark"], col, radial_segments=10)
    )
    # Wooden grip sleeve over apex of handle
    grip_pts = bail_pts[6:13]
    parts.append(
        make_tube_along_points("KT_Grip", grip_pts, 0.0135, mats["AgedTeak"], col, radial_segments=12)
    )
    # Riveted bracket ears on body shoulders
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"KT_Ear_{sx:+d}", (0.018, 0.026, 0.032), mats["Brass"], col,
                loc=(sx * 0.074, 0.0, body_h - 0.020), bevel=0.003,
            )
        )

    return join_objects_into_mesh("Prop_Kettle_Aluminum", parts, col, origin_mode="BOTTOM_CENTER")


def build_milk_jug(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.MILK_JUG_HEIGHT  # 0.215
    parts: List[bpy.types.Object] = []

    prof = [
        (0.0, 0.0),
        (0.062, 0.0),
        (0.068, 0.008),
        (0.074, 0.068),
        (0.068, 0.125),
        (0.048, 0.168),   # classic dairy dolchi waist
        (0.056, 0.194),
        (0.064, h - 0.004),
        (0.060, h),
        (0.052, h - 0.010),
        (0.044, 0.166),
        (0.064, 0.014),
        (0.0, 0.012),
    ]
    parts.append(make_lathe("MJ_Body", prof, mats["Steel"], col, segments=32))
    # Subtle brass collar ring
    parts.append(
        make_torus("MJ_Collar", 0.049, 0.0045, mats["Brass"], col, major_segments=26, minor_segments=8, loc=(0, 0, 0.168))
    )
    # Curved D-handle on +Y rear
    hp = sample_bezier_cubic(
        (0.0, 0.052, 0.184),
        (0.0, 0.118, 0.182),
        (0.0, 0.124, 0.062),
        (0.0, 0.070, 0.056),
        steps=14,
    )
    parts.append(make_tube_along_points("MJ_Handle", hp, 0.0085, mats["SteelDark"], col, radial_segments=10))
    # Milk surface visible inside collar
    parts.append(
        make_cylinder("MJ_Milk", 0.046, 0.048, 0.008, mats["ChaiMilk"], col, segments=24, loc=(0, 0, 0.172))
    )
    return join_objects_into_mesh("Prop_MilkJug", parts, col, origin_mode="BOTTOM_CENTER")


def build_water_jug(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = 0.255
    parts: List[bpy.types.Object] = []
    prof = [
        (0.0, 0.0),
        (0.066, 0.0),
        (0.072, 0.010),
        (0.074, 0.115),
        (0.072, 0.122),
        (0.075, 0.130),
        (0.066, 0.205),
        (0.056, 0.228),
        (0.064, h - 0.010),
        (0.058, h - 0.006),
        (0.0, h - 0.002),
    ]
    parts.append(make_lathe("WJ_Body", prof, mats["Steel"], col, segments=32))
    # Warm copper decorative bands
    for bz in (0.048, 0.168):
        parts.append(
            make_torus(f"WJ_Band_{bz:.2f}", 0.0745, 0.005, mats["Copper"], col, major_segments=28, minor_segments=8, loc=(0, 0, bz))
        )
    # Domed hinged flip lid + thumb tab
    parts.append(
        make_sphere_uv("WJ_Knob", 0.013, mats["Brass"], col, loc=(0, 0, h + 0.008))
    )
    hp = sample_bezier_cubic(
        (0.0, 0.056, 0.214),
        (0.0, 0.128, 0.206),
        (0.0, 0.132, 0.072),
        (0.0, 0.072, 0.064),
        steps=14,
    )
    parts.append(make_tube_along_points("WJ_Handle", hp, 0.009, mats["Copper"], col, radial_segments=10))
    return join_objects_into_mesh("Prop_WaterJug", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# STOVE & LPG GAS CYLINDER
# ==============================================================================
def build_gas_stove(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.STOVE_HEIGHT            # 0.098
    sw, sd = AssetScaleSpec.STOVE_FOOTPRINT    # 0.36, 0.34
    parts: List[bpy.types.Object] = []

    chassis_h = h - 0.026
    # 4 rubber anti-slip feet
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(
                make_cylinder(
                    f"ST_Foot_{sx:+d}_{sy:+d}", 0.020, 0.018, 0.014, mats["RubberDark"], col,
                    segments=14, loc=(sx * (sw * 0.40), sy * (sd * 0.38), 0.007), bevel=0.002,
                )
            )
    # Main beveled stainless steel body
    parts.append(
        make_beveled_box(
            "ST_Body", (sw, sd, chassis_h - 0.012), mats["Steel"], col,
            loc=(0.0, 0.0, 0.014 + (chassis_h - 0.012) * 0.5), bevel=0.009, segments=3,
        )
    )
    top_z = 0.014 + (chassis_h - 0.012)
    # Recessed dark steel drip pan bowl
    parts.append(
        make_cylinder("ST_DripPan", 0.118, 0.128, 0.012, mats["SteelDark"], col, segments=28, loc=(0.0, 0.015, top_z - 0.002))
    )
    # Brass perforated burner head + subtle glowing blue flame tips
    parts.append(
        make_cylinder("ST_Burner", 0.068, 0.062, 0.022, mats["Brass"], col, segments=24, loc=(0.0, 0.015, top_z + 0.008), bevel=0.003)
    )
    parts.append(
        make_torus("ST_FlameRing", 0.064, 0.0055, mats["FlameBlue"], col, major_segments=20, minor_segments=8, loc=(0.0, 0.015, top_z + 0.018))
    )
    # 4-prong cast-iron pot support grate
    parts.append(
        make_torus("ST_GrateRing", 0.116, 0.007, mats["IronDark"], col, major_segments=26, minor_segments=8, loc=(0.0, 0.015, top_z + 0.020))
    )
    for i in range(4):
        ang = math.pi * 0.25 + math.tau * i / 4.0
        p0 = (0.048 * math.cos(ang), 0.015 + 0.048 * math.sin(ang), top_z + 0.024)
        p1 = (0.126 * math.cos(ang), 0.015 + 0.126 * math.sin(ang), top_z + 0.022)
        p2 = (0.128 * math.cos(ang), 0.015 + 0.128 * math.sin(ang), top_z + 0.002)
        parts.append(
            make_tube_along_points(f"ST_Prong{i}", [p0, p1, p2], 0.006, mats["IronDark"], col, radial_segments=8)
        )
    # Front rotary gas control knob (-Y face) with fluted grip & red indicator
    knob_y = -sd * 0.5 - 0.016
    knob_z = 0.044
    parts.append(
        make_cylinder("ST_KnobBezel", 0.026, 0.022, 0.010, mats["SteelDark"], col, segments=18, loc=(0.0, -sd * 0.5 - 0.002, knob_z), rot=(math.pi * 0.5, 0.0, 0.0))
    )
    parts.append(
        make_cylinder("ST_Knob", 0.020, 0.019, 0.024, mats["RubberDark"], col, segments=16, loc=(0.0, knob_y, knob_z), rot=(math.pi * 0.5, 0.0, 0.0), bevel=0.003)
    )
    parts.append(
        make_beveled_box("ST_KnobBar", (0.008, 0.014, 0.042), mats["Vermilion"], col, loc=(0.0, knob_y - 0.010, knob_z), bevel=0.002)
    )
    # Rear brass gas inlet nozzle
    parts.append(
        make_cylinder("ST_Inlet", 0.009, 0.008, 0.036, mats["Brass"], col, segments=12, loc=(0.09, sd * 0.5 + 0.018, 0.044), rot=(math.pi * 0.5, 0.0, 0.0))
    )

    return join_objects_into_mesh("Prop_Stove_Gas", parts, col, origin_mode="BOTTOM_CENTER")


def build_gas_cylinder(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.GAS_CYLINDER_HEIGHT            # 0.58
    r = AssetScaleSpec.GAS_CYLINDER_DIAMETER * 0.5    # 0.162
    parts: List[bpy.types.Object] = []

    # Flared foot ring
    foot_prof = [
        (r * 0.72, 0.0),
        (r * 0.78, 0.0),
        (r * 0.78, 0.010),
        (r * 0.70, 0.056),
        (r * 0.64, 0.056),
        (r * 0.72, 0.008),
    ]
    parts.append(make_lathe("GC_Foot", foot_prof, mats["CylinderRed"], col, segments=32, close_loop=True))

    # Domed cylindrical LPG steel tank body
    tank_prof = [
        (0.0, 0.026),
        (r * 0.65, 0.030),
        (r * 0.90, 0.058),
        (r, 0.115),
        (r, 0.255),
        (r + 0.005, 0.262),  # welded belly seam band
        (r, 0.270),
        (r, 0.390),
        (r * 0.90, 0.440),
        (r * 0.62, 0.474),
        (0.036, 0.484),
        (0.0, 0.484),
    ]
    parts.append(make_lathe("GC_Tank", tank_prof, mats["CylinderRed"], col, segments=36))

    # Cream/yellow painted stripe ring around upper belly
    parts.append(
        make_torus("GC_Stripe", r + 0.001, 0.005, mats["Marigold"], col, major_segments=34, minor_segments=8, loc=(0, 0, 0.375))
    )

    # Top protective steel collar guard ring + 3 vertical pillars
    collar_r = r * 0.62
    collar_z = h - 0.010
    parts.append(
        make_torus("GC_CollarTop", collar_r, 0.011, mats["CylinderRed"], col, major_segments=28, minor_segments=10, loc=(0, 0, collar_z))
    )
    for i in range(3):
        ang = math.tau * i / 3.0
        px, py = collar_r * math.cos(ang), collar_r * math.sin(ang)
        parts.append(
            make_beveled_box(
                f"GC_Pillar{i}", (0.044, 0.014, 0.118), mats["CylinderRed"], col,
                loc=(px, py, collar_z - 0.056), rot=(0.0, 0.0, ang + math.pi * 0.5), bevel=0.003,
            )
        )

    # Central brass valve assembly & steel regulator cap
    parts.append(
        make_cylinder("GC_ValveStem", 0.022, 0.020, 0.046, mats["Brass"], col, segments=16, loc=(0, 0, 0.506), bevel=0.003)
    )
    parts.append(
        make_cylinder("GC_ValveTop", 0.026, 0.024, 0.020, mats["Brass"], col, segments=16, loc=(0, 0, 0.538), bevel=0.003)
    )
    parts.append(
        make_cylinder("GC_RegNozzle", 0.010, 0.009, 0.030, mats["Brass"], col, segments=12, loc=(0.022, 0.0, 0.520), rot=(0.0, math.pi * 0.5, 0.0))
    )

    return join_objects_into_mesh("Prop_GasCylinder", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# UTENSILS (SPOON, LADLE, STRAINER, CHIMTA, MORTAR & PESTLE)
# ==============================================================================
def build_spoon_tea(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    L = AssetScaleSpec.SPOON_LENGTH  # 0.19
    parts: List[bpy.types.Object] = []
    # Smooth cupped oval bowl
    parts.append(
        make_sphere_uv("SPN_Bowl", 0.020, mats["Steel"], col, loc=(0.0, -L * 0.38, 0.010), scale=(0.82, 1.32, 0.32))
    )
    # Tapered handle neck
    pts = [
        (0.0, -L * 0.25, 0.010),
        (0.0, -L * 0.10, 0.016),
        (0.0, L * 0.18, 0.018),
        (0.0, L * 0.48, 0.016),
    ]
    parts.append(
        make_tube_along_points("SPN_Handle", pts, 0.0055, mats["Steel"], col, radial_segments=10, radii=[0.0038, 0.0042, 0.0068, 0.0080])
    )
    return join_objects_into_mesh("Prop_Spoon_Tea", parts, col, origin_mode="BOTTOM_CENTER")


def build_ladle_chai(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    L = AssetScaleSpec.LADLE_LENGTH  # 0.34
    parts: List[bpy.types.Object] = []
    # Deep hemispherical pouring bowl
    bowl_prof = [
        (0.0, 0.0),
        (0.028, 0.006),
        (0.044, 0.024),
        (0.048, 0.042),
        (0.044, 0.044),
        (0.039, 0.024),
        (0.022, 0.010),
        (0.0, 0.006),
    ]
    parts.append(make_lathe("LD_Bowl", bowl_prof, mats["Steel"], col, segments=26, loc=(0.0, -L * 0.38, 0.0)))
    # Long angled rod handle + wooden grip + hanging hook
    pts = [
        (0.0, -L * 0.38 + 0.045, 0.040),
        (0.0, -L * 0.18, 0.095),
        (0.0, L * 0.22, 0.205),
        (0.0, L * 0.42, 0.258),
    ]
    parts.append(make_tube_along_points("LD_Stem", pts, 0.0055, mats["Steel"], col, radial_segments=10))
    grip_pts = [Vector(pts[2]).lerp(Vector(pts[3]), t / 4.0) for t in range(5)]
    parts.append(make_tube_along_points("LD_Grip", grip_pts, 0.0105, mats["DarkWood"], col, radial_segments=12))
    return join_objects_into_mesh("Prop_Ladle_Chai", parts, col, origin_mode="BOTTOM_CENTER")


def build_strainer_channi(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    L = AssetScaleSpec.STRAINER_LENGTH  # 0.23
    parts: List[bpy.types.Object] = []
    # Mesh basket bowl
    mesh_prof = [
        (0.0, 0.0),
        (0.026, 0.006),
        (0.040, 0.022),
        (0.044, 0.038),
        (0.040, 0.038),
        (0.035, 0.022),
        (0.021, 0.009),
        (0.0, 0.004),
    ]
    parts.append(make_lathe("CH_Basket", mesh_prof, mats["SteelDark"], col, segments=28, loc=(0.0, -L * 0.28, 0.0)))
    # Shiny steel rim collar
    parts.append(
        make_torus("CH_Rim", 0.044, 0.0045, mats["Steel"], col, major_segments=28, minor_segments=10, loc=(0.0, -L * 0.28, 0.038))
    )
    # Resting ear hook opposite handle
    hook_pts = sample_bezier_quad(
        (0.0, -L * 0.28 - 0.044, 0.038),
        (0.0, -L * 0.28 - 0.068, 0.044),
        (0.0, -L * 0.28 - 0.072, 0.026),
        steps=8,
    )
    parts.append(make_tube_along_points("CH_Hook", hook_pts, 0.0032, mats["Steel"], col, radial_segments=8))
    # Contoured handle
    parts.append(
        make_tube_along_points(
            "CH_Handle",
            [(0.0, -L * 0.28 + 0.044, 0.038), (0.0, L * 0.36, 0.048)],
            0.0068, mats["AgedTeak"], col, radial_segments=10, radii=[0.0055, 0.0090],
        )
    )
    return join_objects_into_mesh("Prop_Strainer_Channi", parts, col, origin_mode="BOTTOM_CENTER")


def build_tongs_chimta(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    L = AssetScaleSpec.CHIMTA_LENGTH  # 0.26
    parts: List[bpy.types.Object] = []
    # Folded spring loop at rear + twin bowed tapered arms
    for s in (-1, 1):
        arm_pts = sample_bezier_cubic(
            (0.0, L * 0.48, 0.012),
            (s * 0.026, L * 0.28, 0.012),
            (s * 0.024, -L * 0.14, 0.012),
            (s * 0.015, -L * 0.48, 0.012),
            steps=14,
        )
        parts.append(
            make_tube_along_points(f"CT_Arm_{s:+d}", arm_pts, 0.0048, mats["Steel"], col, radial_segments=8)
        )
        # Flattened serrated grip tip
        parts.append(
            make_beveled_box(
                f"CT_Tip_{s:+d}", (0.005, 0.032, 0.018), mats["SteelDark"], col,
                loc=(s * 0.014, -L * 0.46, 0.012), bevel=0.0015,
            )
        )
    # Sliding brass locking ring
    parts.append(
        make_torus("CT_Ring", 0.022, 0.0032, mats["Brass"], col, major_segments=18, minor_segments=8, loc=(0.0, L * 0.08, 0.012), rot=(math.pi * 0.5, 0.0, 0.0))
    )
    return join_objects_into_mesh("Prop_Tongs_Chimta", parts, col, origin_mode="BOTTOM_CENTER")


def build_mortar_pestle(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Traditional heavy brass Indian okhli-musal (mortar & pestle) for crushing adrak & elaichi."""
    parts: List[bpy.types.Object] = []
    # Lathe-turned footed brass mortar
    mortar_prof = [
        (0.0, 0.0),
        (0.038, 0.0),
        (0.042, 0.008),
        (0.032, 0.024),
        (0.044, 0.056),
        (0.048, 0.084),
        (0.054, 0.104),
        (0.050, 0.108),
        (0.042, 0.102),
        (0.034, 0.046),
        (0.0, 0.034),
    ]
    parts.append(make_lathe("MP_Mortar", mortar_prof, mats["Brass"], col, segments=30))
    # Decorative mid-ring band
    parts.append(
        make_torus("MP_Band", 0.0465, 0.004, mats["Copper"], col, major_segments=26, minor_segments=8, loc=(0, 0, 0.072))
    )
    # Bulbous pestle leaning gracefully inside mortar
    pestle_pts = [
        Vector((0.0, 0.0, 0.048)),
        Vector((0.010, -0.010, 0.088)),
        Vector((0.024, -0.024, 0.145)),
        Vector((0.032, -0.032, 0.180)),
    ]
    parts.append(
        make_tube_along_points(
            "MP_Pestle", pestle_pts, 0.012, mats["Brass"], col,
            radial_segments=14, radii=[0.016, 0.011, 0.010, 0.014],
        )
    )
    return join_objects_into_mesh("Prop_MortarPestle", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 5 MASALA DABBE
# ==============================================================================
def _build_dabba_shell(
    prefix: str,
    label_mat: bpy.types.Material,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
    *,
    with_lid_ajar: bool = False,
) -> List[bpy.types.Object]:
    h = AssetScaleSpec.DABBA_HEIGHT             # 0.11
    r = AssetScaleSpec.DABBA_DIAMETER * 0.5     # 0.072
    parts: List[bpy.types.Object] = []

    prof = [
        (0.0, 0.0),
        (r * 0.94, 0.0),
        (r, 0.008),
        (r, h - 0.010),
        (r + 0.004, h - 0.004),
        (r + 0.003, h),
        (r - 0.005, h),
        (r - 0.006, 0.012),
        (0.0, 0.010),
    ]
    parts.append(make_lathe(f"{prefix}_Body", prof, mats["Steel"], col, segments=30))
    # Colored front band label plaque so player instantly reads spice type!
    parts.append(
        make_cylinder(
            f"{prefix}_Label", r + 0.0022, r + 0.0022, h * 0.38, label_mat, col,
            segments=30, loc=(0.0, 0.0, h * 0.48), cap_ends=False,
        )
    )
    # Brass rim trim ring
    parts.append(
        make_torus(f"{prefix}_Trim", r + 0.003, 0.0028, mats["Brass"], col, major_segments=28, minor_segments=8, loc=(0, 0, h * 0.67))
    )
    if with_lid_ajar:
        # Resting fitted lid leaned casually beside dabba base
        parts.append(
            make_cylinder(
                f"{prefix}_Lid", r + 0.004, r + 0.004, 0.016, mats["Steel"], col,
                segments=26, loc=(r + 0.022, 0.018, r * 0.85), rot=(0.0, math.radians(74.0), 0.25), bevel=0.003,
            )
        )
        parts.append(
            make_sphere_uv(
                f"{prefix}_LidKnob", 0.010, mats["Brass"], col,
                loc=(r + 0.036, 0.022, r * 0.88),
            )
        )
    return parts


def build_dabba_chai_patti(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.DABBA_HEIGHT
    r = AssetScaleSpec.DABBA_DIAMETER * 0.5
    parts = _build_dabba_shell("DCP", mats["Vermilion"], mats, col)
    # Dark mound of loose Assam tea leaves
    parts.append(
        make_sphere_uv("DCP_Mound", r * 0.88, mats["ChaiPattiDark"], col, loc=(0, 0, h * 0.72), scale=(1.0, 1.0, 0.38))
    )
    for i in range(9):
        ang = i * 2.39
        rad = r * 0.55 * math.sqrt((i + 1) / 9.0)
        parts.append(
            make_sphere_uv(f"DCP_Leaf{i}", 0.0085, mats["ChaiPattiDark"], col, loc=(rad * math.cos(ang), rad * math.sin(ang), h * 0.90 - rad * 0.2), scale=(1.4, 0.7, 0.5))
        )
    return join_objects_into_mesh("Dabba_ChaiPatti", parts, col, origin_mode="BOTTOM_CENTER")


def build_dabba_sugar(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    h = AssetScaleSpec.DABBA_HEIGHT
    r = AssetScaleSpec.DABBA_DIAMETER * 0.5
    parts = _build_dabba_shell("DSU", mats["ShirtSky"], mats, col)
    parts.append(
        make_sphere_uv("DSU_Mound", r * 0.88, mats["SugarCream"], col, loc=(0, 0, h * 0.74), scale=(1.0, 1.0, 0.40))
    )
    for i in range(10):
        ang = i * 2.1
        rad = r * 0.52 * ((i % 4) + 1) / 4.0
        parts.append(
            make_beveled_box(
                f"DSU_Cube{i}", (0.011, 0.011, 0.010), mats["SugarCream"], col,
                loc=(rad * math.cos(ang), rad * math.sin(ang), h * 0.92 - rad * 0.15),
                rot=(0.3 * i, 0.5 * i, 0.7 * i), bevel=0.002,
            )
        )
    return join_objects_into_mesh("Dabba_Sugar", parts, col, origin_mode="BOTTOM_CENTER")


def build_dabba_adrak(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Dabba filled with sculpted knobby branching ginger root tubers!"""
    h = AssetScaleSpec.DABBA_HEIGHT
    parts = _build_dabba_shell("DAD", mats["WallOchre"], mats, col)
    # 3 knobby branching ginger roots peeking above rim
    roots = [
        ((-0.022, -0.010, h * 0.80), (0.010, 0.022, h * 0.96), 0.017),
        ((0.020, -0.018, h * 0.78), (-0.012, 0.010, h * 1.04), 0.015),
        ((0.005, 0.024, h * 0.76), (0.028, 0.004, h * 0.94), 0.014),
    ]
    for idx, (p0, p1, rad) in enumerate(roots):
        a, b = Vector(p0), Vector(p1)
        mid = a.lerp(b, 0.5) + Vector((0.0, 0.0, 0.008))
        parts.append(
            make_tube_along_points(f"DAD_Root{idx}", [a, mid, b], rad, mats["AdrakTan"], col, radial_segments=10, radii=[rad * 0.8, rad * 1.15, rad * 0.75])
        )
        # Side ginger knuckle bump
        knub = mid + Vector((0.018 if idx % 2 == 0 else -0.016, 0.012, 0.014))
        parts.append(
            make_sphere_uv(f"DAD_Knub{idx}", rad * 0.78, mats["AdrakTan"], col, loc=knub, scale=(1.2, 0.85, 0.9))
        )
    return join_objects_into_mesh("Dabba_Adrak", parts, col, origin_mode="BOTTOM_CENTER")


def build_dabba_elaichi(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Dabba filled with ribbed oval green cardamom pods!"""
    h = AssetScaleSpec.DABBA_HEIGHT
    r = AssetScaleSpec.DABBA_DIAMETER * 0.5
    parts = _build_dabba_shell("DEL", mats["MintFresh"], mats, col)
    parts.append(
        make_sphere_uv("DEL_Bed", r * 0.86, mats["ElaichiGreen"], col, loc=(0, 0, h * 0.72), scale=(1.0, 1.0, 0.28))
    )
    for i in range(14):
        ang = i * 2.399
        rad = r * 0.62 * math.sqrt((i + 0.5) / 14.0)
        parts.append(
            make_sphere_uv(
                f"DEL_Pod{i}", 0.0105, mats["ElaichiGreen"], col,
                u_segments=10, v_segments=7,
                loc=(rad * math.cos(ang), rad * math.sin(ang), h * 0.86 + (0.012 if i < 5 else 0.0)),
                rot=(0.3 * math.sin(i), 0.4 * math.cos(i), ang),
                scale=(0.72, 1.48, 0.68),
            )
        )
    return join_objects_into_mesh("Dabba_Elaichi", parts, col, origin_mode="BOTTOM_CENTER")


def build_dabba_kali_mirch(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Dabba heaped with glossy dark whole black peppercorns!"""
    h = AssetScaleSpec.DABBA_HEIGHT
    r = AssetScaleSpec.DABBA_DIAMETER * 0.5
    parts = _build_dabba_shell("DKM", mats["ShadowIndigo"], mats, col)
    parts.append(
        make_sphere_uv("DKM_Bed", r * 0.86, mats["PepperDark"], col, loc=(0, 0, h * 0.72), scale=(1.0, 1.0, 0.30))
    )
    for i in range(22):
        ang = i * 2.399
        rad = r * 0.64 * math.sqrt((i + 0.5) / 22.0)
        pz = h * 0.86 + (0.016 if i < 6 else 0.004 if i < 14 else -0.002)
        parts.append(
            make_sphere_uv(
                f"DKM_Corn{i}", 0.0072, mats["PepperDark"], col,
                u_segments=8, v_segments=6,
                loc=(rad * math.cos(ang), rad * math.sin(ang), pz),
            )
        )
    return join_objects_into_mesh("Dabba_KaliMirch", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# STREET SNACKS & CHUTNEY BOTTLES
# ==============================================================================
def _make_steel_plate(prefix: str, radius: float, mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    prof = [
        (0.0, 0.0),
        (radius * 0.74, 0.0),
        (radius * 0.90, 0.008),
        (radius, 0.020),
        (radius * 0.97, 0.022),
        (radius * 0.84, 0.010),
        (radius * 0.70, 0.005),
        (0.0, 0.005),
    ]
    return make_lathe(f"{prefix}_Plate", prof, mats["Steel"], col, segments=34)


def _make_samosa(prefix: str, loc: tuple, rot_z: float, mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> List[bpy.types.Object]:
    """Puffed golden tetrahedral fried samosa with crimped edge seam."""
    bm = bmesh.new()
    s = 0.036
    # Rounded triangular pyramid base
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=3, radius1=s, radius2=0.004, depth=0.044)
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.0065, segments=2, profile=0.5, affect="EDGES", clamp_overlap=True)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(loc) + Vector((0, 0, 0.020))) @ Matrix.Rotation(rot_z, 4, "Z"), verts=bm.verts)
    body = finalize_bmesh(bm, f"{prefix}_Body", mats["SamosaGold"], col, smooth=True)
    # Crimped pastry fold ridge along base edge
    ridge = make_beveled_box(
        f"{prefix}_Crimp", (s * 1.45, 0.007, 0.008), mats["BunGold"], col,
        loc=(loc[0], loc[1], loc[2] + 0.008), rot=(0.0, 0.0, rot_z), bevel=0.002,
    )
    return [body, ridge]


def build_samosa_plate(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts = [_make_steel_plate("SAM", 0.115, mats, col)]
    parts.extend(_make_samosa("SAM_1", (-0.034, -0.020, 0.005), 0.35, mats, col))
    parts.extend(_make_samosa("SAM_2", (0.034, -0.018, 0.005), -0.55, mats, col))
    parts.extend(_make_samosa("SAM_3", (0.002, 0.036, 0.005), 1.65, mats, col))
    # Tiny steel chutney katori in front rim
    parts.append(make_cylinder("SAM_Katori", 0.020, 0.024, 0.018, mats["Steel"], col, segments=18, loc=(0.0, -0.068, 0.014)))
    parts.append(make_cylinder("SAM_Chutney", 0.020, 0.021, 0.006, mats["ChutneyGreen"], col, segments=18, loc=(0.0, -0.068, 0.021)))
    return join_objects_into_mesh("Prop_SamosaPlate", parts, col, origin_mode="BOTTOM_CENTER")


def build_bread_pakoda(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts = [_make_steel_plate("BP", 0.112, mats, col)]
    # 2 thick triangular battered bread pakoda halves revealing masala filling layer!
    for idx, (lx, ly, rz) in enumerate(((-0.026, -0.010, 0.25), (0.028, 0.020, -2.55))):
        for layer_idx, (thick, lz, mat) in enumerate(((0.014, 0.012, mats["SamosaGold"]), (0.007, 0.021, mats["MasalaFill"]), (0.014, 0.030, mats["SamosaGold"]))):
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=3, radius1=0.056, radius2=0.054, depth=thick)
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.003, segments=2, profile=0.5, affect="EDGES", clamp_overlap=True)
            bmesh.ops.transform(bm, matrix=Matrix.Translation((lx, ly, lz)) @ Matrix.Rotation(rz, 4, "Z"), verts=bm.verts)
            parts.append(finalize_bmesh(bm, f"BP_{idx}_{layer_idx}", mat, col, smooth=True))
    return join_objects_into_mesh("Prop_BreadPakoda", parts, col, origin_mode="BOTTOM_CENTER")


def build_bun_maska(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts = [_make_steel_plate("BM", 0.102, mats, col)]
    # Lower toasted bun half
    parts.append(
        make_sphere_uv("BM_Bot", 0.058, mats["BreadCream"], col, loc=(0, 0, 0.018), scale=(1.05, 0.92, 0.36))
    )
    # Generous thick butter maska slab peeking out!
    parts.append(
        make_beveled_box("BM_Butter", (0.098, 0.082, 0.014), mats["ButterCream"], col, loc=(0, -0.006, 0.034), bevel=0.004)
    )
    # Glossy golden domed brioche top half tilted jauntily
    parts.append(
        make_sphere_uv("BM_Top", 0.060, mats["BunGold"], col, loc=(0, 0.002, 0.044), rot=(0.08, 0.0, 0.0), scale=(1.06, 0.94, 0.56))
    )
    return join_objects_into_mesh("Prop_BunMaska", parts, col, origin_mode="BOTTOM_CENTER")


def build_poha_bowl(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts: List[bpy.types.Object] = []
    # Lathe-turned steel katori bowl
    prof = [
        (0.0, 0.0),
        (0.048, 0.0),
        (0.058, 0.014),
        (0.072, 0.042),
        (0.080, 0.064),
        (0.076, 0.066),
        (0.068, 0.042),
        (0.044, 0.010),
        (0.0, 0.008),
    ]
    parts.append(make_lathe("PH_Bowl", prof, mats["Steel"], col, segments=32))
    # Fluffy golden yellow poha mound
    parts.append(
        make_sphere_uv("PH_Mound", 0.068, mats["PohaYellow"], col, loc=(0, 0, 0.048), scale=(1.0, 1.0, 0.40))
    )
    # Crunchy sev sprinkles & peanut pebbles
    for i in range(12):
        ang = i * 2.399
        rad = 0.044 * math.sqrt((i + 0.5) / 12.0)
        parts.append(
            make_sphere_uv(
                f"PH_Sev{i}", 0.0055, mats["SamosaGold"], col,
                loc=(rad * math.cos(ang), rad * math.sin(ang), 0.072 - rad * 0.16),
                rot=(0.0, 0.2, ang), scale=(2.2, 0.45, 0.45),
            )
        )
    # Fresh green chili garnish & bright lemon wedge on edge
    parts.append(
        make_sphere_uv("PH_Cilantro", 0.011, mats["MintFresh"], col, loc=(-0.012, 0.010, 0.076), scale=(1.2, 1.0, 0.45))
    )
    parts.append(
        make_cylinder("PH_Lemon", 0.022, 0.020, 0.012, mats["LemonYellow"], col, segments=14, loc=(0.036, -0.024, 0.072), rot=(0.65, 0.3, 0.4), bevel=0.003)
    )
    return join_objects_into_mesh("Prop_PohaBowl", parts, col, origin_mode="BOTTOM_CENTER")


def _build_chutney_bottle(
    name: str,
    fill_mat: bpy.types.Material,
    cap_mat: bpy.types.Material,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    parts: List[bpy.types.Object] = []
    # Squeeze bottle body
    prof = [
        (0.0, 0.0),
        (0.028, 0.0),
        (0.032, 0.008),
        (0.032, 0.118),
        (0.024, 0.146),
        (0.018, 0.156),
        (0.0, 0.156),
    ]
    parts.append(make_lathe(f"{name}_Body", prof, fill_mat, col, segments=26))
    # Cream label wrap band
    parts.append(
        make_cylinder(f"{name}_Label", 0.0332, 0.0332, 0.044, mats["PaperCream"], col, segments=26, loc=(0, 0, 0.068), cap_ends=False)
    )
    # Ribbed screw collar & tapered squeeze nozzle cap
    cap_prof = [
        (0.020, 0.150),
        (0.020, 0.168),
        (0.011, 0.178),
        (0.0055, 0.204),
        (0.0, 0.204),
    ]
    parts.append(make_lathe(f"{name}_Cap", cap_prof, cap_mat, col, segments=22))
    return join_objects_into_mesh(name, parts, col, origin_mode="BOTTOM_CENTER")


def build_chutney_bottle_green(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    return _build_chutney_bottle("Prop_ChutneyBottle_Green", mats["ChutneyGreen"], mats["MintFresh"], mats, col)


def build_chutney_bottle_tamarind(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    return _build_chutney_bottle("Prop_ChutneyBottle_Tamarind", mats["Tamarind"], mats["Vermilion"], mats, col)


# ==============================================================================
# CLEANING TOOLS
# ==============================================================================
def build_jhaadu_broom(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Traditional Indian phool jhaadu broom (L=0.94m) with splayed grass fan & braided binding."""
    L = AssetScaleSpec.BROOM_LENGTH  # 0.94
    parts: List[bpy.types.Object] = []

    # Tapered wrapped grass/bamboo grip handle (upper section)
    parts.append(
        make_tube_along_points(
            "JB_Handle",
            [(0.0, 0.0, 0.36), (0.0, 0.0, 0.66), (0.0, 0.0, L - 0.02)],
            0.020, mats["AgedTeak"], col, radial_segments=14, radii=[0.026, 0.022, 0.016],
        )
    )
    # Braided twine binding collar rings holding bristles tight
    for bz in (0.34, 0.39, 0.44):
        parts.append(
            make_torus(f"JB_Bind_{bz:.2f}", 0.028, 0.0065, mats["Vermilion"] if bz == 0.39 else mats["RopeTan"], col, major_segments=20, minor_segments=8, loc=(0, 0, bz))
        )
    # Splayed golden grass bristle bundle curving slightly outward to touch floor z=0
    num_stalks = 17
    for i in range(num_stalks):
        t = (i / (num_stalks - 1)) * 2.0 - 1.0  # -1..1 fan
        y_jit = 0.018 * math.sin(i * 2.1)
        pts = sample_bezier_quad(
            (t * 0.018, y_jit * 0.3, 0.42),
            (t * 0.056, y_jit * 0.7, 0.18),
            (t * 0.105, y_jit, 0.008),
            steps=8,
        )
        r_mat = mats["ChataiNatural"] if (i % 2 == 0) else mats["RopeTan"]
        parts.append(
            make_tube_along_points(f"JB_Bristle{i:02d}", pts, 0.0085, r_mat, col, radial_segments=7, radii=[0.009, 0.0085, 0.0075, 0.0062, 0.0052, 0.0044, 0.0038, 0.0032, 0.0026])
        )
    return join_objects_into_mesh("Tool_Jhaadu_Broom", parts, col, origin_mode="BOTTOM_CENTER")


def build_water_pipe(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Coiled green water hose (outer diameter = 0.36m) with threaded brass spray nozzle."""
    d = AssetScaleSpec.WATER_PIPE_COIL_DIAMETER  # 0.36
    hose_r = 0.012
    coil_r = d * 0.5 - hose_r
    parts: List[bpy.types.Object] = []

    # 3.4-turn smooth helical hose coil resting neatly on z=0
    pts = []
    steps = 108
    turns = 3.4
    for i in range(steps + 1):
        t = i / steps
        ang = t * turns * math.tau
        rad = coil_r - 0.016 * (t * 0.55)
        z = hose_r + t * 0.068
        pts.append(Vector((rad * math.cos(ang), rad * math.sin(ang), z)))
    parts.append(
        make_tube_along_points("WP_Coil", pts, hose_r, mats["HoseGreen"], col, radial_segments=10)
    )
    # 2 leather/rubber strap ties keeping coil bundled
    for ang_deg in (30.0, 210.0):
        ang = math.radians(ang_deg)
        parts.append(
            make_torus(
                f"WP_Strap_{int(ang_deg)}", 0.044, 0.005, mats["RubberDark"], col,
                major_segments=16, minor_segments=8,
                loc=((coil_r - 0.005) * math.cos(ang), (coil_r - 0.005) * math.sin(ang), 0.046),
                rot=(math.pi * 0.5, 0.0, ang),
            )
        )
    # Brass spray nozzle mounted cleanly at end of hose tail
    tail = pts[-1]
    dir_v = (pts[-1] - pts[-2]).normalized()
    noz_pts = [tail, tail + dir_v * 0.055, tail + dir_v * 0.088]
    parts.append(
        make_tube_along_points(
            "WP_Nozzle", noz_pts, 0.012, mats["Brass"], col,
            radial_segments=12, radii=[0.015, 0.012, 0.0075],
        )
    )
    return join_objects_into_mesh("Tool_WaterPipe", parts, col, origin_mode="BOTTOM_CENTER")


def generate_all(mats: Dict[str, bpy.types.Material] | None = None) -> Dict[str, bpy.types.Object]:
    mats = mats or build_palette_materials()
    col = get_or_create_collection("Utensils_Food")

    builders = [
        ("Cup_Kulhad", build_kulhad),
        ("Cup_CuttingGlass", build_cutting_glass),
        ("Cup_Paper", build_paper_cup),
        ("Cup_SteelTumbler", build_steel_tumbler),
        ("Prop_Saucer", build_saucer),
        ("Prop_ChaiPatila", build_chai_patila),
        ("Prop_Kettle_Aluminum", build_kettle_aluminum),
        ("Prop_MilkJug", build_milk_jug),
        ("Prop_WaterJug", build_water_jug),
        ("Prop_Stove_Gas", build_gas_stove),
        ("Prop_GasCylinder", build_gas_cylinder),
        ("Prop_Spoon_Tea", build_spoon_tea),
        ("Prop_Ladle_Chai", build_ladle_chai),
        ("Prop_Strainer_Channi", build_strainer_channi),
        ("Prop_Tongs_Chimta", build_tongs_chimta),
        ("Prop_MortarPestle", build_mortar_pestle),
        ("Dabba_ChaiPatti", build_dabba_chai_patti),
        ("Dabba_Sugar", build_dabba_sugar),
        ("Dabba_Adrak", build_dabba_adrak),
        ("Dabba_Elaichi", build_dabba_elaichi),
        ("Dabba_KaliMirch", build_dabba_kali_mirch),
        ("Prop_SamosaPlate", build_samosa_plate),
        ("Prop_BreadPakoda", build_bread_pakoda),
        ("Prop_BunMaska", build_bun_maska),
        ("Prop_PohaBowl", build_poha_bowl),
        ("Prop_ChutneyBottle_Green", build_chutney_bottle_green),
        ("Prop_ChutneyBottle_Tamarind", build_chutney_bottle_tamarind),
        ("Tool_Jhaadu_Broom", build_jhaadu_broom),
        ("Tool_WaterPipe", build_water_pipe),
    ]
    return {name: fn(mats, col) for name, fn in builders}
