"""
gen_characters_and_clothes.py
-----------------------------
Generates stylized mid-poly 1.72m characters (facing -Y, Z-up, soles at z=0):
  - Char_Vendor   (friendly chaiwala in cream kurta, slate trousers, mustache & chappals)
  - NPC_Commuter  (office commuter in sky-blue shirt, tie, belted trousers & leather shoes)
  - NPC_Aunty     (neighborhood aunty in magenta saree, gold zari pallu, bangles, bindi & gajra bun)
  - NPC_Student   (college student in mustard hoodie w/ kangaroo pocket, joggers & sneakers)

Plus 7 modular attachable clothes/accessories anchored to Char_Vendor origin (0, 0, 0):
  - Cloth_Gamchha
  - Cloth_Apron
  - Cloth_NehruJacket
  - Cloth_GandhiTopi
  - Cloth_FlatCap
  - Cloth_Wristwatch
  - Cloth_Satchel
"""

from __future__ import annotations

import math
from typing import Dict, List, Optional

import bpy
from mathutils import Vector

from asset_scale_spec import (
    AssetScaleSpec,
    build_palette_materials,
    get_or_create_collection,
    join_objects_into_mesh,
    make_beveled_box,
    make_cylinder,
    make_lathe,
    make_sphere_uv,
    make_torus,
    make_tube_along_points,
    sample_bezier_quad,
)

# Shared anatomical landmarks (1.72m tall, shoulder width 0.44m, eye height 1.60m)
H = AssetScaleSpec.HUMAN_HEIGHT            # 1.72
EYE_Z = AssetScaleSpec.HUMAN_EYE_HEIGHT    # 1.60
SHOULDER_X = AssetScaleSpec.HUMAN_SHOULDER_WIDTH * 0.5 - 0.015  # 0.205 (arms outer ~0.22 => 0.44 total)
SHOULDER_Z = 1.38
HIP_Z = 0.85
WAIST_Z = 1.00
HEAD_CENTER_Z = 1.595
LEFT_ELBOW = Vector((0.268, -0.010, 1.135))
LEFT_WRIST = Vector((0.292, -0.036, 0.900))
RIGHT_ELBOW = Vector((-0.268, -0.010, 1.135))
RIGHT_WRIST = Vector((-0.292, -0.036, 0.900))


def _build_head_and_face(
    prefix: str,
    skin_mat: bpy.types.Material,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
    *,
    mustache: bool = False,
    bindi: bool = False,
    hair_style: str = "PARTED",  # PARTED, NEAT, BUN, TOUSLED
) -> List[bpy.types.Object]:
    parts: List[bpy.types.Object] = []
    hz = HEAD_CENTER_Z

    # Neck
    parts.append(
        make_cylinder(f"{prefix}_Neck", 0.056, 0.052, 0.11, skin_mat, col, segments=18, loc=(0.0, 0.0, 1.455))
    )
    # Slightly stylized plump cartoony head (top reaches exactly 1.72m!)
    parts.append(
        make_sphere_uv(
            f"{prefix}_Head", 0.112, skin_mat, col,
            u_segments=26, v_segments=18, loc=(0.0, 0.0, hz), scale=(0.94, 1.02, 1.08),
        )
    )
    # Ears
    for s in (-1, 1):
        parts.append(
            make_sphere_uv(
                f"{prefix}_Ear_{s:+d}", 0.024, skin_mat, col,
                u_segments=12, v_segments=8, loc=(s * 0.105, 0.008, hz - 0.005), scale=(0.55, 0.85, 1.15),
            )
        )
    # Nose
    parts.append(
        make_sphere_uv(
            f"{prefix}_Nose", 0.018, skin_mat, col,
            u_segments=12, v_segments=8, loc=(0.0, -0.114, hz - 0.014), scale=(0.82, 1.05, 0.92),
        )
    )
    # Glossy expressive eyes at EYE_Z (1.60m) + brow ridges
    for s in (-1, 1):
        parts.append(
            make_sphere_uv(
                f"{prefix}_EyeWhite_{s:+d}", 0.019, mats["WhiteCotton"], col,
                u_segments=12, v_segments=8, loc=(s * 0.042, -0.098, EYE_Z + 0.005), scale=(0.95, 0.55, 1.05),
            )
        )
        parts.append(
            make_sphere_uv(
                f"{prefix}_Pupil_{s:+d}", 0.011, mats["OutlineInk"], col,
                u_segments=10, v_segments=8, loc=(s * 0.042, -0.108, EYE_Z + 0.004), scale=(0.9, 0.5, 1.0),
            )
        )
        # Brows
        brow_pts = [
            (s * 0.022, -0.104, EYE_Z + 0.036),
            (s * 0.044, -0.106, EYE_Z + 0.042),
            (s * 0.064, -0.094, EYE_Z + 0.034),
        ]
        parts.append(
            make_tube_along_points(f"{prefix}_Brow_{s:+d}", brow_pts, 0.0055, mats["HairDark"], col, radial_segments=8)
        )

    # Warm curved smile
    smile_pts = sample_bezier_quad(
        (-0.026, -0.102, hz - 0.052),
        (0.0, -0.110, hz - 0.064),
        (0.026, -0.102, hz - 0.052),
        steps=8,
    )
    parts.append(
        make_tube_along_points(f"{prefix}_Smile", smile_pts, 0.004, mats["OutlineInk"], col, radial_segments=6)
    )

    if mustache:
        for s in (-1, 1):
            m_pts = sample_bezier_quad(
                (0.0, -0.114, hz - 0.038),
                (s * 0.034, -0.112, hz - 0.038),
                (s * 0.052, -0.098, hz - 0.024),
                steps=8,
            )
            parts.append(
                make_tube_along_points(
                    f"{prefix}_Stache_{s:+d}", m_pts, 0.009, mats["HairDark"], col,
                    radial_segments=8, radii=[0.011, 0.012, 0.011, 0.010, 0.009, 0.0075, 0.006, 0.0045, 0.003],
                )
            )
    if bindi:
        parts.append(
            make_sphere_uv(
                f"{prefix}_Bindi", 0.0075, mats["Vermilion"], col,
                u_segments=10, v_segments=6, loc=(0.0, -0.106, EYE_Z + 0.034), scale=(1.0, 0.35, 1.0),
            )
        )

    # Hair cap
    parts.append(
        make_sphere_uv(
            f"{prefix}_HairCap", 0.116, mats["HairDark"], col,
            u_segments=24, v_segments=14, loc=(0.0, 0.016, hz + 0.026), scale=(0.98, 1.04, 0.92),
        )
    )
    if hair_style == "PARTED":
        parts.append(
            make_sphere_uv(
                f"{prefix}_HairWave", 0.068, mats["HairDark"], col,
                u_segments=16, v_segments=10, loc=(-0.022, -0.056, hz + 0.090), scale=(1.35, 0.85, 0.50),
            )
        )
    elif hair_style == "BUN":
        parts.append(
            make_sphere_uv(
                f"{prefix}_Bun", 0.062, mats["HairDark"], col,
                u_segments=18, v_segments=12, loc=(0.0, 0.130, hz - 0.016), scale=(1.05, 0.86, 0.95),
            )
        )
        # Cream jasmine gajra ring encircling bun!
        for k in range(10):
            ang = math.tau * k / 10.0
            parts.append(
                make_sphere_uv(
                    f"{prefix}_Gajra{k}", 0.014, mats["WhiteCotton"], col,
                    u_segments=8, v_segments=6,
                    loc=(0.056 * math.cos(ang), 0.104, hz - 0.016 + 0.054 * math.sin(ang)),
                )
            )
    elif hair_style == "TOUSLED":
        for i, (hx, hy, hz_off, sc) in enumerate((
            (-0.045, -0.060, 0.098, (1.1, 0.8, 0.55)),
            (0.025, -0.072, 0.095, (1.2, 0.75, 0.58)),
            (0.062, -0.032, 0.088, (0.9, 1.0, 0.60)),
        )):
            parts.append(
                make_sphere_uv(
                    f"{prefix}_Tuft{i}", 0.048, mats["HairDark"], col,
                    u_segments=12, v_segments=8, loc=(hx, hy, hz + hz_off), scale=sc,
                )
            )

    return parts


def _build_arms_and_hands(
    prefix: str,
    sleeve_mat: bpy.types.Material,
    skin_mat: bpy.types.Material,
    col: bpy.types.Collection,
    *,
    short_sleeve: bool = False,
    bangles_mat: Optional[bpy.types.Material] = None,
) -> List[bpy.types.Object]:
    parts: List[bpy.types.Object] = []
    for s in (-1, 1):
        sh = Vector((s * SHOULDER_X, 0.0, SHOULDER_Z))
        el = RIGHT_ELBOW if s < 0 else LEFT_ELBOW
        wr = RIGHT_WRIST if s < 0 else LEFT_WRIST

        # Rounded shoulder cap
        parts.append(
            make_sphere_uv(f"{prefix}_Sh_{s:+d}", 0.064, sleeve_mat, col, u_segments=14, v_segments=10, loc=sh)
        )
        # Upper arm
        parts.append(
            make_tube_along_points(
                f"{prefix}_UpArm_{s:+d}", [sh, el], 0.052, sleeve_mat, col,
                radial_segments=14, radii=[0.056, 0.048],
            )
        )
        # Forearm (short sleeve exposes skin, long sleeve keeps garment color)
        fore_mat = skin_mat if short_sleeve else sleeve_mat
        parts.append(
            make_tube_along_points(
                f"{prefix}_ForeArm_{s:+d}", [el, wr], 0.042, fore_mat, col,
                radial_segments=14, radii=[0.045, 0.036],
            )
        )
        if short_sleeve:
            # Rolled cuff ring at elbow
            parts.append(
                make_torus(
                    f"{prefix}_Cuff_{s:+d}", 0.048, 0.009, sleeve_mat, col,
                    major_segments=16, minor_segments=8, loc=el, rot=(0.08, s * 0.18, 0.0),
                )
            )
        if bangles_mat is not None:
            for k in range(3):
                bp = el.lerp(wr, 0.78 + k * 0.07)
                parts.append(
                    make_torus(
                        f"{prefix}_Bangle_{s:+d}_{k}", 0.040, 0.0055, bangles_mat, col,
                        major_segments=18, minor_segments=8, loc=bp, rot=(0.12, s * 0.12, 0.0),
                    )
                )
        # Rounded stylized hand & thumb
        hand_pos = wr + Vector((s * 0.008, -0.010, -0.044))
        parts.append(
            make_sphere_uv(
                f"{prefix}_Hand_{s:+d}", 0.038, skin_mat, col,
                u_segments=12, v_segments=8, loc=hand_pos, scale=(0.76, 0.88, 1.24),
            )
        )
        parts.append(
            make_sphere_uv(
                f"{prefix}_Thumb_{s:+d}", 0.016, skin_mat, col,
                u_segments=10, v_segments=6, loc=hand_pos + Vector((s * -0.018, -0.022, 0.016)),
                scale=(0.8, 1.1, 1.2),
            )
        )
    return parts


def _build_legs_and_shoes(
    prefix: str,
    pant_mat: bpy.types.Material,
    shoe_mat: bpy.types.Material,
    sole_mat: bpy.types.Material,
    col: bpy.types.Collection,
) -> List[bpy.types.Object]:
    parts: List[bpy.types.Object] = []
    for s in (-1, 1):
        lx = s * 0.098
        hip = Vector((lx, 0.0, HIP_Z))
        knee = Vector((lx, -0.008, 0.45))
        ankle = Vector((lx, 0.0, 0.075))
        parts.append(
            make_tube_along_points(
                f"{prefix}_Leg_{s:+d}", [hip, knee, ankle], 0.068, pant_mat, col,
                radial_segments=16, radii=[0.078, 0.064, 0.052],
            )
        )
        # Rounded shoe upper + flat sole touching z=0
        parts.append(
            make_sphere_uv(
                f"{prefix}_Shoe_{s:+d}", 0.058, shoe_mat, col,
                u_segments=14, v_segments=10, loc=(lx, -0.042, 0.042), scale=(0.92, 1.65, 0.68),
            )
        )
        parts.append(
            make_beveled_box(
                f"{prefix}_Sole_{s:+d}", (0.102, 0.192, 0.022), sole_mat, col,
                loc=(lx, -0.042, 0.011), bevel=0.006,
            )
        )
    return parts


# ==============================================================================
# 4 CHARACTERS
# ==============================================================================
def build_char_vendor(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts: List[bpy.types.Object] = []
    skin = mats["SkinWarmA"]
    kurta = mats["KurtaCream"]

    # Long cream kurta torso + flared skirt hem reaching mid-thigh
    torso_prof = [
        (0.0, 0.68),
        (0.188, 0.68),
        (0.194, 0.72),
        (0.168, 0.98),
        (0.182, 1.24),
        (0.198, 1.37),
        (0.095, 1.43),
        (0.0, 1.43),
    ]
    parts.append(make_lathe("CV_Kurta", torso_prof, kurta, col, segments=28))
    # Mandarin collar + front button placket
    parts.append(
        make_torus("CV_Collar", 0.072, 0.015, kurta, col, major_segments=22, minor_segments=8, loc=(0.0, 0.0, 1.43))
    )
    parts.append(
        make_beveled_box("CV_Placket", (0.042, 0.016, 0.24), mats["WallCream"], col, loc=(0.0, -0.184, 1.30), bevel=0.004)
    )
    for bi in range(4):
        parts.append(
            make_sphere_uv(f"CV_Btn{bi}", 0.008, mats["AgedTeak"], col, loc=(0.0, -0.194, 1.39 - bi * 0.055))
        )

    parts.extend(_build_arms_and_hands("CV", kurta, skin, col, short_sleeve=True))
    parts.extend(_build_legs_and_shoes("CV", mats["TrousersSlate"], mats["LeatherBrown"], mats["DarkWood"], col))
    parts.extend(_build_head_and_face("CV", skin, mats, col, mustache=True, hair_style="PARTED"))

    return join_objects_into_mesh("Char_Vendor", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_npc_commuter(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts: List[bpy.types.Object] = []
    skin = mats["SkinWarmB"]
    shirt = mats["ShirtSky"]

    torso_prof = [
        (0.0, 0.90),
        (0.156, 0.92),
        (0.172, 1.18),
        (0.194, 1.37),
        (0.088, 1.43),
        (0.0, 1.43),
    ]
    parts.append(make_lathe("NC_Shirt", torso_prof, shirt, col, segments=28))
    # Pointed collar + crisp vermilion office tie
    parts.append(
        make_torus("NC_Collar", 0.072, 0.014, shirt, col, major_segments=22, minor_segments=8, loc=(0.0, 0.0, 1.43))
    )
    tie_pts = [(0.0, -0.095, 1.41), (0.0, -0.184, 1.28), (0.0, -0.178, 1.06)]
    parts.append(
        make_tube_along_points("NC_Tie", tie_pts, 0.018, mats["Vermilion"], col, radial_segments=8, radii=[0.018, 0.020, 0.030])
    )
    # Waist belt + brass buckle
    parts.append(
        make_cylinder("NC_Belt", 0.162, 0.162, 0.042, mats["LeatherBrown"], col, segments=28, loc=(0.0, 0.0, 0.94))
    )
    parts.append(
        make_beveled_box("NC_Buckle", (0.056, 0.018, 0.046), mats["Brass"], col, loc=(0.0, -0.162, 0.94), bevel=0.004)
    )
    # Trouser pelvis block
    parts.append(
        make_cylinder("NC_Pelvis", 0.162, 0.158, 0.16, mats["TrousersSlate"], col, segments=26, loc=(0.0, 0.0, 0.85), bevel=0.018)
    )

    parts.extend(_build_arms_and_hands("NC", shirt, skin, col, short_sleeve=False))
    parts.extend(_build_legs_and_shoes("NC", mats["TrousersSlate"], mats["DarkWood"], mats["RubberDark"], col))
    parts.extend(_build_head_and_face("NC", skin, mats, col, mustache=False, hair_style="PARTED"))

    return join_objects_into_mesh("NPC_Commuter", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_npc_aunty(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts: List[bpy.types.Object] = []
    skin = mats["SkinWarmC"]
    saree = mats["SareeMagenta"]
    gold = mats["FoilGold"]

    # Draped pleated saree skirt reaching near ankles + golden zari border hem!
    skirt_prof = [
        (0.0, 0.095),
        (0.198, 0.095),
        (0.208, 0.145),
        (0.186, 0.56),
        (0.172, 0.94),
        (0.154, 1.00),
        (0.0, 1.00),
    ]
    parts.append(make_lathe("NA_Skirt", skirt_prof, saree, col, segments=30))
    parts.append(
        make_torus("NA_ZariHem", 0.204, 0.016, gold, col, major_segments=30, minor_segments=8, loc=(0.0, 0.0, 0.118))
    )
    # Fitted saree blouse torso
    blouse_prof = [
        (0.0, 1.02),
        (0.156, 1.02),
        (0.178, 1.24),
        (0.190, 1.37),
        (0.088, 1.43),
        (0.0, 1.43),
    ]
    parts.append(make_lathe("NA_Blouse", blouse_prof, mats["WallOchre"], col, segments=26))
    # Graceful diagonal draped pallu sash sweeping from right waist across chest over left shoulder!
    pallu_pts = sample_bezier_quad(
        (-0.165, -0.055, 0.98),
        (0.04, -0.208, 1.20),
        (0.135, 0.010, 1.415),
        steps=14,
    )
    parts.append(
        make_tube_along_points("NA_PalluFront", pallu_pts, 0.046, saree, col, radial_segments=10, radii=[0.044 + 0.012 * math.sin(i / 14.0 * math.pi) for i in range(15)])
    )
    pallu_back = sample_bezier_quad(
        (0.135, 0.010, 1.415),
        (0.165, 0.185, 1.22),
        (0.125, 0.205, 0.88),
        steps=12,
    )
    parts.append(
        make_tube_along_points("NA_PalluBack", pallu_back, 0.044, saree, col, radial_segments=10)
    )
    # Gold border edge on pallu end
    parts.append(
        make_beveled_box("NA_PalluZari", (0.095, 0.022, 0.048), gold, col, loc=(0.125, 0.212, 0.87), bevel=0.006)
    )

    parts.extend(_build_arms_and_hands("NA", mats["WallOchre"], skin, col, short_sleeve=True, bangles_mat=gold))
    parts.extend(_build_legs_and_shoes("NA", saree, mats["LeatherBrown"], mats["DarkWood"], col))
    parts.extend(_build_head_and_face("NA", skin, mats, col, bindi=True, hair_style="BUN"))

    return join_objects_into_mesh("NPC_Aunty", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_npc_student(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    parts: List[bpy.types.Object] = []
    skin = mats["SkinWarmA"]
    hoodie = mats["HoodieMustard"]

    # Cozy oversized mustard hoodie body
    torso_prof = [
        (0.0, 0.85),
        (0.172, 0.87),
        (0.188, 1.12),
        (0.202, 1.37),
        (0.094, 1.43),
        (0.0, 1.43),
    ]
    parts.append(make_lathe("NS_Hoodie", torso_prof, hoodie, col, segments=28))
    # Ribbed waistband hem
    parts.append(
        make_torus("NS_Hem", 0.170, 0.018, mats["Saffron"], col, major_segments=26, minor_segments=8, loc=(0.0, 0.0, 0.86))
    )
    # Kangaroo pocket on front belly
    parts.append(
        make_beveled_box("NS_Pocket", (0.21, 0.036, 0.12), mats["Saffron"], col, loc=(0.0, -0.172, 1.00), bevel=0.014, segments=3)
    )
    # Hood cowl bundled around neck/back + white drawstrings
    parts.append(
        make_torus("NS_HoodCowl", 0.098, 0.034, hoodie, col, major_segments=24, minor_segments=10, loc=(0.0, 0.032, 1.425))
    )
    for sx in (-0.042, 0.042):
        parts.append(
            make_tube_along_points(
                f"NS_String_{sx:+.2f}",
                [(sx, -0.112, 1.40), (sx, -0.178, 1.24)],
                0.0055, mats["WhiteCotton"], col, radial_segments=8,
            )
        )

    parts.extend(_build_arms_and_hands("NS", hoodie, skin, col, short_sleeve=False))
    parts.extend(_build_legs_and_shoes("NS", mats["TrousersSlate"], mats["Vermilion"], mats["WhiteCotton"], col))
    parts.extend(_build_head_and_face("NS", skin, mats, col, hair_style="TOUSLED"))

    return join_objects_into_mesh("NPC_Student", parts, col, target_origin=(0.0, 0.0, 0.0))


# ==============================================================================
# 7 MODULAR CLOTHES / ACCESSORIES (anchored to Char_Vendor origin 0,0,0)
# ==============================================================================
def build_cloth_gamchha(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Checkered vermilion & cream shoulder towel draped over Char_Vendor's left shoulder."""
    parts: List[bpy.types.Object] = []
    # Main curved towel loop sweeping over left shoulder (+X)
    pts = sample_bezier_quad(
        (0.115, -0.196, 1.06),
        (0.132, -0.145, 1.43),
        (0.128, 0.165, 1.41),
        steps=14,
    )
    tail_back = sample_bezier_quad(
        (0.128, 0.165, 1.41),
        (0.135, 0.215, 1.24),
        (0.118, 0.210, 1.06),
        steps=8,
    )
    full_pts = pts + tail_back[1:]
    for i in range(len(full_pts) - 1):
        m = mats["Vermilion"] if (i % 3 != 1) else mats["WallCream"]
        parts.append(
            make_tube_along_points(
                f"GM_Seg_{i}", [full_pts[i], full_pts[i + 1]], 0.036, m, col, radial_segments=10,
            )
        )
    # Fringe tassels hanging at both ends
    for end_pt, tag in ((full_pts[0], "F"), (full_pts[-1], "B")):
        for fi in range(5):
            fx = end_pt.x - 0.028 + fi * 0.014
            parts.append(
                make_cylinder(
                    f"GM_Fringe_{tag}_{fi}", 0.004, 0.003, 0.042, mats["WallCream"], col,
                    segments=8, loc=(fx, end_pt.y, end_pt.z - 0.030),
                )
            )
    return join_objects_into_mesh("Cloth_Gamchha", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cloth_apron(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Front vendor apron with bib, neck strap, waist tie sash & stitched front pocket."""
    parts: List[bpy.types.Object] = []
    # Lower apron skirt curving gently around front waist
    parts.append(
        make_beveled_box(
            "AP_Skirt", (0.35, 0.028, 0.42), mats["RoyalTeal"], col,
            loc=(0.0, -0.196, 0.80), bevel=0.012, segments=3,
        )
    )
    # Chest bib panel
    parts.append(
        make_beveled_box(
            "AP_Bib", (0.24, 0.026, 0.34), mats["RoyalTeal"], col,
            loc=(0.0, -0.194, 1.18), bevel=0.012, segments=3,
        )
    )
    # Front utility pocket with cream trim edge & brass corner rivets
    parts.append(
        make_beveled_box(
            "AP_Pocket", (0.20, 0.024, 0.14), mats["WallTeal"], col,
            loc=(0.0, -0.214, 0.86), bevel=0.008,
        )
    )
    for sx in (-0.088, 0.088):
        parts.append(
            make_sphere_uv(f"AP_Riv_{sx:+.2f}", 0.007, mats["Brass"], col, loc=(sx, -0.228, 0.92))
        )
    # Neck strap curving around back of neck
    neck_pts = sample_bezier_quad(
        (-0.095, -0.184, 1.34),
        (0.0, 0.095, 1.49),
        (0.095, -0.184, 1.34),
        steps=16,
    )
    parts.append(
        make_tube_along_points("AP_NeckStrap", neck_pts, 0.0085, mats["WallCream"], col, radial_segments=8)
    )
    # Waist strap loop wrapping around waist
    parts.append(
        make_torus("AP_WaistTie", 0.188, 0.010, mats["WallCream"], col, major_segments=28, minor_segments=8, loc=(0.0, 0.0, 0.99))
    )
    return join_objects_into_mesh("Cloth_Apron", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cloth_nehru_jacket(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Sleeveless buttoned ShadowIndigo waistcoat with mandarin collar & pocket square."""
    parts: List[bpy.types.Object] = []
    prof = [
        (0.0, 0.84),
        (0.188, 0.86),
        (0.184, 1.00),
        (0.198, 1.24),
        (0.208, 1.38),
        (0.096, 1.44),
        (0.080, 1.44),
        (0.084, 1.38),
        (0.168, 0.88),
        (0.0, 0.86),
    ]
    parts.append(make_lathe("NJ_Body", prof, mats["ShadowIndigo"], col, segments=28))
    parts.append(
        make_torus("NJ_Collar", 0.084, 0.018, mats["ShadowIndigo"], col, major_segments=24, minor_segments=8, loc=(0.0, 0.0, 1.438))
    )
    # Front placket & 5 gleaming brass buttons
    parts.append(
        make_beveled_box("NJ_Placket", (0.044, 0.016, 0.50), mats["RoyalTeal"], col, loc=(0.0, -0.196, 1.14), bevel=0.004)
    )
    for i in range(5):
        parts.append(
            make_sphere_uv(f"NJ_Btn{i}", 0.011, mats["Brass"], col, loc=(0.0, -0.206, 1.35 - i * 0.095))
        )
    # Festive marigold pocket square peeking from left breast pocket
    parts.append(
        make_beveled_box("NJ_Pocket", (0.068, 0.016, 0.022), mats["SteelDark"], col, loc=(0.092, -0.188, 1.25), bevel=0.004)
    )
    parts.append(
        make_beveled_box("NJ_Square", (0.042, 0.012, 0.036), mats["Marigold"], col, loc=(0.092, -0.190, 1.275), rot=(0.0, 0.18, 0.0), bevel=0.003)
    )
    return join_objects_into_mesh("Cloth_NehruJacket", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cloth_gandhi_topi(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Classic folded boat-shaped white cotton Gandhi topi seated on head crown."""
    parts: List[bpy.types.Object] = []
    cap_z = HEAD_CENTER_Z + 0.115  # 1.71
    # Twin side panels pinched gently front/back into boat silhouette
    for s in (-1, 1):
        pts = sample_bezier_quad(
            (0.0, -0.132, cap_z - 0.010),
            (s * 0.062, 0.0, cap_z + 0.018),
            (0.0, 0.132, cap_z - 0.010),
            steps=12,
        )
        parts.append(
            make_tube_along_points(f"GT_Side_{s:+d}", pts, 0.028, mats["WhiteCotton"], col, radial_segments=10, radii=[0.014 if i in (0, 12) else 0.032 for i in range(13)])
        )
    parts.append(
        make_beveled_box("GT_Crown", (0.088, 0.215, 0.046), mats["WhiteCotton"], col, loc=(0.0, 0.0, cap_z + 0.018), bevel=0.016, segments=3)
    )
    return join_objects_into_mesh("Cloth_GandhiTopi", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cloth_flat_cap(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Stylish rounded flat cap with curved front visor brim."""
    parts: List[bpy.types.Object] = []
    cap_z = HEAD_CENTER_Z + 0.105
    parts.append(
        make_sphere_uv(
            "FC_Dome", 0.118, mats["AgedTeak"], col,
            u_segments=22, v_segments=12, loc=(0.0, 0.008, cap_z + 0.006), scale=(1.02, 1.24, 0.42),
        )
    )
    parts.append(
        make_torus("FC_Band", 0.108, 0.014, mats["DarkWood"], col, major_segments=24, minor_segments=8, loc=(0.0, 0.004, cap_z - 0.006))
    )
    parts.append(
        make_sphere_uv(
            "FC_Brim", 0.095, mats["DarkWood"], col,
            u_segments=18, v_segments=8, loc=(0.0, -0.098, cap_z - 0.016), rot=(0.14, 0.0, 0.0), scale=(1.02, 0.85, 0.18),
        )
    )
    return join_objects_into_mesh("Cloth_FlatCap", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cloth_wristwatch(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Classic brass-bezel wristwatch with leather strap fitted at LEFT_WRIST."""
    parts: List[bpy.types.Object] = []
    wpos = LEFT_WRIST + Vector((0.0, 0.0, 0.024))
    # Leather strap loop wrapping around left wrist
    parts.append(
        make_torus("WW_Strap", 0.039, 0.0075, mats["LeatherBrown"], col, major_segments=22, minor_segments=8, loc=wpos, rot=(0.12, 0.12, 0.0))
    )
    # Round brass watch case & cream dial on outer face (+X)
    case_pos = wpos + Vector((0.042, -0.008, 0.0))
    parts.append(
        make_cylinder("WW_Case", 0.019, 0.018, 0.011, mats["Brass"], col, segments=20, loc=case_pos, rot=(0.0, math.pi * 0.5, 0.0), bevel=0.002)
    )
    parts.append(
        make_cylinder("WW_Dial", 0.015, 0.015, 0.004, mats["WhiteCotton"], col, segments=18, loc=case_pos + Vector((0.005, 0.0, 0.0)), rot=(0.0, math.pi * 0.5, 0.0))
    )
    # Tiny side crown knob
    parts.append(
        make_cylinder("WW_Crown", 0.004, 0.004, 0.008, mats["Brass"], col, segments=10, loc=case_pos + Vector((0.0, -0.020, 0.0)), rot=(math.pi * 0.5, 0.0, 0.0))
    )
    return join_objects_into_mesh("Cloth_Wristwatch", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cloth_satchel(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Cross-body leather messenger satchel with diagonal strap & twin brass buckles."""
    parts: List[bpy.types.Object] = []
    bag_pos = Vector((0.235, 0.025, 0.88))

    # Main leather pouch + rounded overlap flap
    parts.append(
        make_beveled_box("SAT_Body", (0.095, 0.28, 0.22), mats["LeatherBrown"], col, loc=bag_pos, bevel=0.020, segments=3)
    )
    parts.append(
        make_beveled_box("SAT_Flap", (0.106, 0.29, 0.13), mats["AgedTeak"], col, loc=bag_pos + Vector((0.008, 0.0, 0.052)), bevel=0.018, segments=3)
    )
    # Twin brass buckles & straps on outer side (+X)
    for by in (-0.075, 0.075):
        parts.append(
            make_beveled_box(
                f"SAT_Strap_{by:+.2f}", (0.014, 0.024, 0.11), mats["DarkWood"], col,
                loc=bag_pos + Vector((0.058, by, 0.015)), bevel=0.003,
            )
        )
        parts.append(
            make_beveled_box(
                f"SAT_Buckle_{by:+.2f}", (0.018, 0.032, 0.028), mats["Brass"], col,
                loc=bag_pos + Vector((0.060, by, -0.018)), bevel=0.003,
            )
        )
    # Diagonal cross-body strap sweeping across torso from right shoulder (-X) to left hip bag (+X)
    front_strap = sample_bezier_quad(
        (-0.125, -0.02, 1.415),
        (0.055, -0.205, 1.18),
        (bag_pos.x, bag_pos.y - 0.10, bag_pos.z + 0.095),
        steps=14,
    )
    back_strap = sample_bezier_quad(
        (-0.125, -0.02, 1.415),
        (0.065, 0.205, 1.18),
        (bag_pos.x, bag_pos.y + 0.10, bag_pos.z + 0.095),
        steps=14,
    )
    parts.append(make_tube_along_points("SAT_StrapF", front_strap, 0.018, mats["DarkWood"], col, radial_segments=8))
    parts.append(make_tube_along_points("SAT_StrapB", back_strap, 0.018, mats["DarkWood"], col, radial_segments=8))

    return join_objects_into_mesh("Cloth_Satchel", parts, col, target_origin=(0.0, 0.0, 0.0))


def generate_all(mats: Dict[str, bpy.types.Material] | None = None) -> Dict[str, bpy.types.Object]:
    mats = mats or build_palette_materials()
    col = get_or_create_collection("Characters_Clothes")

    builders = [
        ("Char_Vendor", build_char_vendor),
        ("NPC_Commuter", build_npc_commuter),
        ("NPC_Aunty", build_npc_aunty),
        ("NPC_Student", build_npc_student),
        ("Cloth_Gamchha", build_cloth_gamchha),
        ("Cloth_Apron", build_cloth_apron),
        ("Cloth_NehruJacket", build_cloth_nehru_jacket),
        ("Cloth_GandhiTopi", build_cloth_gandhi_topi),
        ("Cloth_FlatCap", build_cloth_flat_cap),
        ("Cloth_Wristwatch", build_cloth_wristwatch),
        ("Cloth_Satchel", build_cloth_satchel),
    ]
    return {name: fn(mats, col) for name, fn in builders}
