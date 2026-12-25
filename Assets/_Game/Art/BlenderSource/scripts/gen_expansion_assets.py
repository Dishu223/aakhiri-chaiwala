"""
gen_expansion_assets.py
-----------------------
Generates 12 high-detail stylized mid-poly Indian street-food expansion props
for **Ek Cup Aur** — exact metric scale, bottom-center origins, zero context-
dependent Blender operators, strictly following asset_scale_spec.py conventions.

Assets generated (collection: "Expansion_Props"):
  1.  Prop_BiscuitPack_ParleG       - Golden glucose biscuit pack + crimped seals + 4 loose biscuits
  2.  Prop_NewspaperBundle          - Folded broadsheet stack bound with jute sutli cross-twine
  3.  Prop_Matka_Terracotta_Ladle   - Clay water pot on woven ring, tap spout, wooden lid & brass ladle
  4.  Prop_Dona_SamosaChutney       - Stitched leaf bowl with 2 samosas, chutneys & green chilies
  5.  Prop_TiffinCarrier_Steel      - 4-tier stacked stainless dabbawala tiffin with spring clamps
  6.  Lamp_EmergencyLantern_LED     - Rechargeable boxy tapri emergency light with dual tube bay
  7.  Prop_Tarpaulin_RainSheet      - Monsoon blue tirpal with brass grommets & folded hem ropes
  8.  Sign_RoadsideMilestone        - Iconic Indian yellow/white domed concrete km milestone
  9.  Prop_BucketAndMug_Steel       - Ribbed steel wash bucket + blue plastic magga mug hooked on rim
  10. Prop_BananaBunch_Hanging      - 9-banana hanging cluster with curved stalk & brass S-hook
  11. Prop_SnackStrip_Hanging       - 6 puffed namkeen/chips foil packets on hanging vertical ribbon
  12. Prop_ChhotuApron_Hooked       - Helper waist apron with pocket & ties draped on brass hook

Usage (inside Blender 4.x / 5.x Scripting workspace or CLI):
  from gen_expansion_assets import generate_all
  assets = generate_all()

NEVER calls read_factory_settings().
"""

from __future__ import annotations

import math
from typing import Dict, List, Optional

import bpy
import bmesh
from mathutils import Matrix, Vector

from asset_scale_spec import (
    build_palette_materials,
    export_asset_fbx,
    finalize_bmesh,
    get_or_create_collection,
    get_or_create_material,
    join_objects_into_mesh,
    make_beveled_box,
    make_cylinder,
    make_lathe,
    make_sphere_uv,
    make_torus,
    make_tube_along_points,
    sample_bezier_cubic,
    sample_bezier_quad,
)

EXPANSION_COLLECTION = "Expansion_Props"


def _ensure_expansion_materials(mats: Dict[str, bpy.types.Material]) -> Dict[str, bpy.types.Material]:
    """Add a few accent materials not already present in the core Chai Dusk table."""
    extras = {
        "TarpBlue": ("#245B96", dict(roughness=0.44, coat_weight=0.22)),
        "BiscuitGold": ("#D99D4E", dict(roughness=0.66)),
        "BiscuitPackYellow": ("#F4C331", dict(roughness=0.38, coat_weight=0.28)),
        "BananaYellow": ("#ECC93E", dict(roughness=0.48, coat_weight=0.18)),
        "BananaTip": ("#5A4326", dict(roughness=0.82)),
        "Newsprint": ("#DDD4BF", dict(roughness=0.88)),
        "NewsInk": ("#383842", dict(roughness=0.82)),
        "SalLeaf": ("#5B7A39", dict(roughness=0.76)),
        "MilestoneYellow": ("#F0B82C", dict(roughness=0.78)),
        "MilestoneWhite": ("#EAE4D8", dict(roughness=0.82)),
        "LEDWhite": ("#FFF7DC", dict(roughness=0.14, emission_hex="#FFF1C2", emission_strength=4.2)),
        "SnackRed": ("#D84232", dict(roughness=0.32, metallic=0.18, coat_weight=0.38)),
        "SnackGreen": ("#3E9B52", dict(roughness=0.32, metallic=0.18, coat_weight=0.38)),
        "SnackOrange": ("#EA7D24", dict(roughness=0.32, metallic=0.18, coat_weight=0.38)),
        "ApronTeal": ("#2E6B72", dict(roughness=0.86)),
    }
    out = dict(mats)
    for k, (hx, kw) in extras.items():
        if k not in out:
            out[k] = get_or_create_material(k, hx, **kw)
    return out


# ==============================================================================
# 1. PARLE-G STYLE BISCUIT PACKET
# ==============================================================================
def build_biscuit_pack_parleg(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Iconic golden-yellow rectangular glucose biscuit pack (~16x6.5x5.5 cm) + loose biscuits."""
    parts: List[bpy.types.Object] = []
    pw, pd, ph = 0.145, 0.058, 0.048

    # Main wrapped pack body
    parts.append(
        make_beveled_box("BP_Body", (pw, pd, ph), mats["BiscuitPackYellow"], col, loc=(0.0, 0.0, ph * 0.5), bevel=0.006, segments=3)
    )
    # Red brand center stripe band + cream label oval plaque
    parts.append(
        make_beveled_box("BP_Stripe", (pw * 0.52, pd + 0.002, ph + 0.002), mats["Vermilion"], col, loc=(0.0, 0.0, ph * 0.5), bevel=0.002)
    )
    parts.append(
        make_beveled_box("BP_Medallion", (0.044, pd + 0.004, 0.032), mats["PaperCream"], col, loc=(-0.038, 0.0, ph * 0.52), bevel=0.005)
    )
    # Raised biscuit icon emboss on right side of wrapper
    parts.append(
        make_beveled_box("BP_Icon", (0.036, 0.006, 0.024), mats["BiscuitGold"], col, loc=(0.036, -pd * 0.5 - 0.001, ph * 0.52), bevel=0.003)
    )
    # Crimped foil fin end seals (+X and -X)
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"BP_Crimp_{sx:+d}", (0.014, pd * 0.94, 0.006), mats["FoilGold"], col,
                loc=(sx * (pw * 0.5 + 0.005), 0.0, ph * 0.44), bevel=0.0015,
            )
        )
        for ri in range(-2, 3):
            parts.append(
                make_beveled_box(
                    f"BP_FinRib_{sx:+d}_{ri}", (0.012, 0.003, 0.008), mats["BiscuitPackYellow"], col,
                    loc=(sx * (pw * 0.5 + 0.005), ri * 0.010, ph * 0.44), bevel=0.0008,
                )
            )
    # Companion stack of 4 crisp rectangular biscuits beside the pack
    bx, by = 0.025, -0.068
    for i in range(4):
        bz = 0.0045 + i * 0.0092
        rot_z = 0.08 * (i - 1.5)
        parts.append(
            make_beveled_box(
                f"BP_Bisc_{i}", (0.056, 0.038, 0.0085), mats["BiscuitGold"], col,
                loc=(bx + (0.004 if i == 3 else 0.0), by, bz), rot=(0.0, 0.0, rot_z), bevel=0.002,
            )
        )
        # Tiny docking-pin dots on top biscuit
        if i == 3:
            for dx in (-0.014, 0.0, 0.014):
                for dy in (-0.007, 0.007):
                    parts.append(
                        make_sphere_uv(
                            f"BP_Dot_{dx:+.2f}_{dy:+.2f}", 0.002, mats["AgedTeak"], col,
                            u_segments=6, v_segments=4, loc=(bx + 0.004 + dx, by + dy, bz + 0.0042),
                        )
                    )

    return join_objects_into_mesh("Prop_BiscuitPack_ParleG", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 2. NEWSPAPER BUNDLE
# ==============================================================================
def build_newspaper_bundle(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Folded stack of morning broadsheet newspapers bound with jute sutli twine."""
    parts: List[bpy.types.Object] = []
    nw, nd = 0.31, 0.23
    num_papers = 6
    paper_h = 0.015
    for i in range(num_papers):
        jitter_x = ((i % 3) - 1) * 0.006
        jitter_y = (((i + 1) % 3) - 1) * 0.005
        rot_z = math.radians(((i % 5) - 2) * 2.2)
        z = paper_h * 0.5 + i * (paper_h + 0.001)
        parts.append(
            make_beveled_box(
                f"NP_Sheet_{i}", (nw, nd, paper_h), mats["Newsprint"], col,
                loc=(jitter_x, jitter_y, z), rot=(0.0, 0.0, rot_z), bevel=0.0025,
            )
        )
        # Printed dark headline bar & masthead accent on top sheet
        if i == num_papers - 1:
            parts.append(
                make_beveled_box(
                    "NP_Masthead", (nw * 0.72, 0.032, 0.002), mats["Vermilion"], col,
                    loc=(jitter_x, jitter_y + nd * 0.28, z + paper_h * 0.5 + 0.0008), rot=(0.0, 0.0, rot_z), bevel=0.0005,
                )
            )
            for li, (lw, ly) in enumerate(((0.19, 0.045), (0.24, 0.010), (0.22, -0.025), (0.14, -0.062))):
                parts.append(
                    make_beveled_box(
                        f"NP_Line_{li}", (lw, 0.014, 0.0018), mats["NewsInk"], col,
                        loc=(jitter_x - 0.02, jitter_y + ly, z + paper_h * 0.5 + 0.0007), rot=(0.0, 0.0, rot_z), bevel=0.0004,
                    )
                )
            # Photo block rectangle
            parts.append(
                make_beveled_box(
                    "NP_Photo", (0.072, 0.056, 0.0018), mats["ShadowIndigo"], col,
                    loc=(jitter_x + 0.088, jitter_y - 0.046, z + paper_h * 0.5 + 0.0007), rot=(0.0, 0.0, rot_z), bevel=0.0004,
                )
            )

    total_h = num_papers * (paper_h + 0.001)
    # Crossed sutli jute twine straps + top knot
    for axis in ("X", "Y"):
        if axis == "X":
            pts = [
                (-nw * 0.52, 0.0, 0.004),
                (-nw * 0.52, 0.0, total_h + 0.004),
                (nw * 0.52, 0.0, total_h + 0.004),
                (nw * 0.52, 0.0, 0.004),
                (-nw * 0.52, 0.0, 0.004),
            ]
        else:
            pts = [
                (0.0, -nd * 0.52, 0.004),
                (0.0, -nd * 0.52, total_h + 0.004),
                (0.0, nd * 0.52, total_h + 0.004),
                (0.0, nd * 0.52, 0.004),
                (0.0, -nd * 0.52, 0.004),
            ]
        parts.append(make_tube_along_points(f"NP_Twine_{axis}", pts, 0.0045, mats["RopeTan"], col, radial_segments=8, cap_ends=False))

    parts.append(make_sphere_uv("NP_Knot", 0.011, mats["RopeTan"], col, loc=(0.0, 0.0, total_h + 0.009), scale=(1.2, 1.0, 0.75)))
    for sx in (-1, 1):
        tail = sample_bezier_quad((0.0, 0.0, total_h + 0.010), (sx * 0.028, 0.012, total_h + 0.020), (sx * 0.048, -0.008, total_h + 0.006), steps=6)
        parts.append(make_tube_along_points(f"NP_Tail_{sx:+d}", tail, 0.0032, mats["RopeTan"], col, radial_segments=6))

    return join_objects_into_mesh("Prop_NewspaperBundle", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 3. TERRACOTTA MATKA + BRASS LADLE
# ==============================================================================
def build_matka_terracotta_ladle(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Traditional rounded terracotta clay matka water pot (~36cm tall) with tap & brass ladle."""
    parts: List[bpy.types.Object] = []

    # Woven coiled rope base stand (indhuni)
    parts.append(make_torus("MK_BaseRing", 0.115, 0.022, mats["RopeTan"], col, major_segments=28, minor_segments=10, loc=(0.0, 0.0, 0.022)))
    parts.append(make_torus("MK_BaseRing2", 0.102, 0.016, mats["ChataiNatural"], col, major_segments=28, minor_segments=8, loc=(0.0, 0.0, 0.036)))

    # Hand-thrown terracotta spherical belly & flared neck
    prof = [
        (0.0, 0.028),
        (0.075, 0.034),
        (0.132, 0.075),
        (0.168, 0.138),
        (0.172, 0.195),
        (0.152, 0.252),
        (0.110, 0.296),
        (0.076, 0.316),
        (0.088, 0.340),
        (0.102, 0.352),
        (0.095, 0.358),
        (0.076, 0.336),
        (0.068, 0.312),
        (0.135, 0.235),
        (0.0, 0.044),
    ]
    parts.append(make_lathe("MK_Pot", prof, mats["TerracottaCup"], col, segments=36))

    # Decorative painted cream & white folk collar bands
    for bz, br, bmat in ((0.232, 0.160, mats["PaperCream"]), (0.246, 0.155, mats["Marigold"]), (0.320, 0.080, mats["PaperCream"])):
        parts.append(make_torus(f"MK_Band_{bz:.2f}", br, 0.0045, bmat, col, major_segments=32, minor_segments=8, loc=(0.0, 0.0, bz)))

    # Front brass water tap spigot (-Y)
    parts.append(make_cylinder("MK_TapFlange", 0.022, 0.020, 0.014, mats["Brass"], col, segments=16, loc=(0.0, -0.166, 0.118), rot=(math.pi * 0.5, 0.0, 0.0)))
    parts.append(make_cylinder("MK_TapBody", 0.011, 0.010, 0.056, mats["Brass"], col, segments=14, loc=(0.0, -0.194, 0.118), rot=(math.pi * 0.5, 0.0, 0.0)))
    parts.append(make_cylinder("MK_TapSpout", 0.009, 0.007, 0.032, mats["Brass"], col, segments=12, loc=(0.0, -0.214, 0.102)))
    parts.append(make_beveled_box("MK_TapHandle", (0.046, 0.012, 0.010), mats["Copper"], col, loc=(0.0, -0.200, 0.136), bevel=0.002))

    # Slightly offset fitted wooden lid with turned brass knob
    lid_prof = [(0.0, 0.022), (0.068, 0.018), (0.102, 0.006), (0.102, 0.0), (0.0, 0.0)]
    parts.append(make_lathe("MK_Lid", lid_prof, mats["AgedTeak"], col, segments=28, loc=(0.018, 0.012, 0.354)))
    parts.append(make_sphere_uv("MK_Knob", 0.016, mats["Brass"], col, loc=(0.018, 0.012, 0.386), scale=(1.1, 1.1, 0.8)))

    # Long brass ladle (donga) resting diagonally inside neck opening
    ladle_pts = [(0.0, -0.02, 0.24), (-0.04, -0.04, 0.36), (-0.08, -0.06, 0.48), (-0.11, -0.08, 0.55)]
    parts.append(make_tube_along_points("MK_LadleStem", ladle_pts, 0.005, mats["Brass"], col, radial_segments=10))
    # Hooked grip curl at top
    hook_pts = sample_bezier_quad((-0.11, -0.08, 0.55), (-0.13, -0.10, 0.585), (-0.145, -0.10, 0.56), steps=8)
    parts.append(make_tube_along_points("MK_LadleHook", hook_pts, 0.0045, mats["Brass"], col, radial_segments=8))
    # Deep brass cup bowl submerged halfway inside pot rim (visible at top edge)
    parts.append(make_sphere_uv("MK_LadleCup", 0.032, mats["Brass"], col, loc=(0.0, -0.02, 0.24), scale=(1.0, 1.0, 0.72)))

    return join_objects_into_mesh("Prop_Matka_Terracotta_Ladle", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 4. DONA LEAF PLATE WITH SAMOSAS & CHUTNEY
# ==============================================================================
def _make_samosa_tri(name: str, loc: tuple, rot_z: float, mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Create a plump stylized triangular Indian samosa with pinched pastry edge."""
    bm = bmesh.new()
    # Pyramid/tetrahedral pastry base
    base_pts = [
        Vector((-0.036, -0.024, 0.0)),
        Vector((0.036, -0.024, 0.0)),
        Vector((0.0, 0.034, 0.0)),
    ]
    apex = Vector((0.0, -0.004, 0.044))
    vb = [bm.verts.new(p) for p in base_pts]
    va = bm.verts.new(apex)
    bm.faces.new((vb[2], vb[1], vb[0]))
    bm.faces.new((vb[0], vb[1], va))
    bm.faces.new((vb[1], vb[2], va))
    bm.faces.new((vb[2], vb[0], va))
    # Subdivide softly to give puffy golden fried pillow shape
    bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=2, use_grid_fill=True, smooth=0.55)
    mat_t = Matrix.Translation(Vector(loc)) @ Matrix.Rotation(rot_z, 4, "Z")
    bmesh.ops.transform(bm, matrix=mat_t, verts=bm.verts)
    return finalize_bmesh(bm, name, mats["SamosaGold"], col, smooth=True)


def build_dona_samosa_chutney(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Stitched dry sal-leaf dona bowl holding 2 samosas, green/tamarind chutneys & chilies."""
    parts: List[bpy.types.Object] = []

    # Fluted dry sal-leaf dona cup
    prof = [
        (0.0, 0.0),
        (0.056, 0.0),
        (0.068, 0.012),
        (0.088, 0.036),
        (0.094, 0.046),
        (0.089, 0.048),
        (0.064, 0.016),
        (0.052, 0.005),
        (0.0, 0.004),
    ]
    parts.append(make_lathe("DN_Bowl", prof, mats["SalLeaf"], col, segments=16, smooth=False))
    # Bamboo stitch pin accents around rim
    for i in range(6):
        ang = math.tau * i / 6.0
        parts.append(
            make_cylinder(
                f"DN_Stitch_{i}", 0.0022, 0.0018, 0.022, mats["ChataiNatural"], col,
                segments=6, loc=(0.084 * math.cos(ang), 0.084 * math.sin(ang), 0.034), rot=(0.0, math.radians(65.0), ang),
            )
        )
    # Two golden samosas nestled upright
    parts.append(_make_samosa_tri("DN_Sam1", (-0.028, 0.006, 0.010), math.radians(22.0), mats, col))
    parts.append(_make_samosa_tri("DN_Sam2", (0.030, 0.014, 0.010), math.radians(-38.0), mats, col))
    # Mint-coriander chutney puddle & tamarind chutney swirl
    parts.append(make_sphere_uv("DN_ChutneyG", 0.028, mats["ChutneyGreen"], col, loc=(-0.018, -0.040, 0.016), scale=(1.2, 0.9, 0.32)))
    parts.append(make_sphere_uv("DN_ChutneyT", 0.026, mats["Tamarind"], col, loc=(0.026, -0.038, 0.016), scale=(1.1, 0.85, 0.30)))
    # Two fried green chilies with curved stems
    for ci, (cx, cy, rot_z) in enumerate(((-0.044, -0.022, 0.5), (0.048, -0.018, -0.7))):
        cpts = [(cx - 0.018 * math.cos(rot_z), cy - 0.018 * math.sin(rot_z), 0.020), (cx, cy, 0.026), (cx + 0.020 * math.cos(rot_z), cy + 0.020 * math.sin(rot_z), 0.022)]
        parts.append(make_tube_along_points(f"DN_Chili_{ci}", cpts, 0.0055, mats["ChiliGreen"], col, radial_segments=8, radii=[0.003, 0.007, 0.004]))

    return join_objects_into_mesh("Prop_Dona_SamosaChutney", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 5. 4-TIER STEEL TIFFIN CARRIER (DABBAWALA STYLE)
# ==============================================================================
def build_tiffin_carrier_steel(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Classic 4-tier Mumbai stainless steel tiffin carrier with locking frame & handle."""
    parts: List[bpy.types.Object] = []
    r = 0.068
    tier_h = 0.056
    tiers = 4

    for t in range(tiers):
        z0 = 0.006 + t * (tier_h + 0.002)
        prof = [
            (0.0, z0),
            (r * 0.90, z0),
            (r, z0 + 0.006),
            (r, z0 + tier_h - 0.006),
            (r + 0.0035, z0 + tier_h - 0.002),  # interlocking lip ridge
            (r + 0.0035, z0 + tier_h),
            (r * 0.92, z0 + tier_h),
            (0.0, z0 + tier_h),
        ]
        parts.append(make_lathe(f"TF_Tier_{t}", prof, mats["Steel"], col, segments=32))
        # Colored subtle spice stripe band on rim to distinguish dal/sabzi/roti/chawal
        band_mat = (mats["Brass"], mats["Vermilion"], mats["MintFresh"], mats["Brass"])[t]
        parts.append(make_torus(f"TF_Band_{t}", r + 0.002, 0.0022, band_mat, col, major_segments=28, minor_segments=6, loc=(0.0, 0.0, z0 + 0.012)))

    top_z = 0.006 + tiers * (tier_h + 0.002)
    # Domed top lid
    parts.append(make_cylinder("TF_TopLid", r + 0.004, r * 0.94, 0.016, mats["Steel"], col, segments=32, loc=(0.0, 0.0, top_z + 0.008), bevel=0.003))
    parts.append(make_beveled_box("TF_LockBar", (r * 2.15, 0.024, 0.010), mats["SteelDark"], col, loc=(0.0, 0.0, top_z + 0.022), bevel=0.002))

    # Twin vertical steel side clamp arms
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TF_Clamp_{sx:+d}", (0.008, 0.022, top_z + 0.024), mats["SteelDark"], col,
                loc=(sx * (r + 0.008), 0.0, (top_z + 0.024) * 0.5), bevel=0.002,
            )
        )
        # Base hooked lip under bottom tier
        parts.append(
            make_beveled_box(
                f"TF_FootLip_{sx:+d}", (0.022, 0.024, 0.008), mats["SteelDark"], col,
                loc=(sx * (r - 0.002), 0.0, 0.004), bevel=0.0015,
            )
        )
        # Brass latch hinge pin near top
        parts.append(
            make_sphere_uv(f"TF_Pin_{sx:+d}", 0.007, mats["Brass"], col, loc=(sx * (r + 0.012), 0.0, top_z + 0.018))
        )

    # Arched carry handle with dark wooden grip sleeve
    h_pts = sample_bezier_quad((-r * 0.72, 0.0, top_z + 0.022), (0.0, 0.0, top_z + 0.112), (r * 0.72, 0.0, top_z + 0.022), steps=14)
    parts.append(make_tube_along_points("TF_Handle", h_pts, 0.0055, mats["SteelDark"], col, radial_segments=8))
    parts.append(make_tube_along_points("TF_Grip", h_pts[5:10], 0.011, mats["DarkWood"], col, radial_segments=10))

    return join_objects_into_mesh("Prop_TiffinCarrier_Steel", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 6. RECHARGEABLE EMERGENCY LANTERN (INDIAN TAPRI CLASSIC)
# ==============================================================================
def build_emergency_lantern_led(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Boxy rechargeable dual-tube emergency light used during evening power cuts."""
    parts: List[bpy.types.Object] = []
    lw, ld, lh = 0.155, 0.088, 0.285

    # Sturdy vermilion lower battery base
    base_h = 0.072
    parts.append(make_beveled_box("EL_Base", (lw, ld, base_h), mats["Vermilion"], col, loc=(0.0, 0.0, base_h * 0.5), bevel=0.009, segments=3))
    # Front cream switch control plate
    parts.append(make_beveled_box("EL_CtrlPlate", (lw * 0.72, 0.010, 0.036), mats["PaperCream"], col, loc=(0.0, -ld * 0.5 - 0.002, base_h * 0.52), bevel=0.002))
    parts.append(make_beveled_box("EL_Switch", (0.026, 0.012, 0.016), mats["RubberDark"], col, loc=(-0.024, -ld * 0.5 - 0.006, base_h * 0.52), bevel=0.002))
    parts.append(make_sphere_uv("EL_LED_Dot", 0.005, mats["MintFresh"], col, loc=(0.032, -ld * 0.5 - 0.006, base_h * 0.52)))

    # Dual glowing white fluorescent tubes inside clear outer bay
    mid_h = lh - base_h - 0.048
    mid_z = base_h + mid_h * 0.5
    for sx in (-1, 1):
        parts.append(
            make_cylinder(f"EL_Tube_{sx:+d}", 0.014, 0.014, mid_h - 0.012, mats["LEDWhite"], col, segments=16, loc=(sx * 0.028, -0.004, mid_z))
        )
        # Rear corner reflector pillars
        parts.append(
            make_beveled_box(f"EL_Pillar_{sx:+d}", (0.018, 0.022, mid_h + 0.006), mats["Vermilion"], col, loc=(sx * (lw * 0.44), ld * 0.34, mid_z), bevel=0.004)
        )
    # Curved reflective backplate
    parts.append(make_beveled_box("EL_Reflector", (lw * 0.78, 0.012, mid_h), mats["Aluminum"], col, loc=(0.0, 0.024, mid_z), bevel=0.003))
    # Protective clear acrylic front diffuser shroud
    parts.append(make_beveled_box("EL_Lens", (lw * 0.88, ld * 0.62, mid_h), mats["GlassTint"], col, loc=(0.0, -0.012, mid_z), bevel=0.008, segments=2))

    # Top cap housing + arched folding carry handle
    cap_h = 0.048
    cap_z = base_h + mid_h + cap_h * 0.5
    parts.append(make_beveled_box("EL_TopCap", (lw, ld, cap_h), mats["Vermilion"], col, loc=(0.0, 0.0, cap_z), bevel=0.009, segments=3))
    h_pts = sample_bezier_quad((-lw * 0.36, 0.0, lh), (0.0, 0.0, lh + 0.058), (lw * 0.36, 0.0, lh), steps=12)
    parts.append(make_tube_along_points("EL_Handle", h_pts, 0.0085, mats["RubberDark"], col, radial_segments=10))

    return join_objects_into_mesh("Lamp_EmergencyLantern_LED", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 7. PLASTIC TARPAULIN RAIN SHEET (TIRPAL)
# ==============================================================================
def build_tarpaulin_rain_sheet(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Partially draped/rippled royal-blue monsoon tarpaulin (1.8m x 1.2m) with brass eyelets."""
    parts: List[bpy.types.Object] = []
    tw, td = 1.80, 1.15
    segs_x, segs_y = 18, 12

    bm = bmesh.new()
    grid: List[List[bmesh.types.BMVert]] = []
    for iy in range(segs_y + 1):
        v = iy / segs_y
        y = (v - 0.5) * td
        row = []
        for ix in range(segs_x + 1):
            u = ix / segs_x
            x = (u - 0.5) * tw
            # Gentle rainwater sag & soft cloth folds
            z = 0.025 + 0.018 * math.sin(u * math.tau * 2.5) * math.sin(v * math.pi)
            z += 0.010 * math.cos(v * math.tau * 1.5 + u * 2.0)
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)

    for iy in range(segs_y):
        for ix in range(segs_x):
            bm.faces.new((grid[iy][ix], grid[iy][ix + 1], grid[iy + 1][ix + 1], grid[iy + 1][ix]))
    # Solidify slightly for crisp two-sided shadow casting in Unity
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.008)
    parts.append(finalize_bmesh(bm, "TP_Sheet", mats["TarpBlue"], col, smooth=True))

    # Reinforced hem borders & corner brass grommet eyelets + coiled corner tie ropes
    for sx in (-1, 1):
        for sy in (-1, 1):
            gx, gy = sx * (tw * 0.46), sy * (td * 0.45)
            parts.append(make_torus(f"TP_Grom_{sx:+d}_{sy:+d}", 0.020, 0.006, mats["Brass"], col, major_segments=14, minor_segments=6, loc=(gx, gy, 0.028)))
            rpts = sample_bezier_quad((gx, gy, 0.028), (gx + sx * 0.09, gy + sy * 0.08, 0.016), (gx + sx * 0.16, gy + sy * 0.02, 0.008), steps=8)
            parts.append(make_tube_along_points(f"TP_Rope_{sx:+d}_{sy:+d}", rpts, 0.0055, mats["RopeTan"], col, radial_segments=8))

    return join_objects_into_mesh("Prop_Tarpaulin_RainSheet", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 8. ROADSIDE MILESTONE / CHAURAHA SIGN
# ==============================================================================
def build_roadside_milestone(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Iconic Indian PWD domed yellow-and-white roadside km milestone."""
    parts: List[bpy.types.Object] = []
    mw, md = 0.44, 0.22
    base_h = 0.12
    shaft_h = 0.56
    dome_r = mw * 0.5

    # Concrete plinth base
    parts.append(make_beveled_box("MS_Plinth", (mw + 0.10, md + 0.08, base_h), mats["RoadAsphalt"], col, loc=(0.0, 0.0, base_h * 0.5), bevel=0.012))
    # Lower white painted shaft
    parts.append(make_beveled_box("MS_Shaft", (mw, md, shaft_h), mats["MilestoneWhite"], col, loc=(0.0, 0.0, base_h + shaft_h * 0.5), bevel=0.016, segments=2))
    # Classic yellow arched highway crown cap
    cap_z = base_h + shaft_h
    parts.append(
        make_cylinder(
            "MS_Crown", dome_r, dome_r, md, mats["MilestoneYellow"], col,
            segments=24, loc=(0.0, 0.0, cap_z), rot=(math.pi * 0.5, 0.0, 0.0), bevel=0.014,
        )
    )
    # Recessed black border strips representing stenciled "0 KM" / "CHAURAHA"
    parts.append(make_beveled_box("MS_TextTop", (mw * 0.62, 0.008, 0.036), mats["OutlineInk"], col, loc=(0.0, -md * 0.5 - 0.002, cap_z + 0.035), bevel=0.002))
    parts.append(make_beveled_box("MS_TextMid", (mw * 0.48, 0.008, 0.032), mats["OutlineInk"], col, loc=(0.0, -md * 0.5 - 0.002, base_h + shaft_h * 0.68), bevel=0.002))
    parts.append(make_beveled_box("MS_TextBot", (mw * 0.28, 0.008, 0.068), mats["OutlineInk"], col, loc=(0.0, -md * 0.5 - 0.002, base_h + shaft_h * 0.40), bevel=0.002))
    # Red km chevron stripe near plinth
    parts.append(make_beveled_box("MS_Stripe", (mw + 0.006, md + 0.006, 0.045), mats["Vermilion"], col, loc=(0.0, 0.0, base_h + 0.055), bevel=0.004))

    return join_objects_into_mesh("Sign_RoadsideMilestone", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 9. STEEL BUCKET & PLASTIC MAGGA MUG
# ==============================================================================
def build_bucket_and_mug(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Ribbed stainless tapri wash bucket (balti) with hooked blue plastic magga mug."""
    parts: List[bpy.types.Object] = []
    bh = 0.285
    prof = [
        (0.0, 0.008),
        (0.095, 0.008),
        (0.100, 0.0),
        (0.105, 0.0),
        (0.140, bh - 0.006),
        (0.148, bh),
        (0.138, bh + 0.002),
        (0.098, 0.016),
        (0.0, 0.014),
    ]
    parts.append(make_lathe("BK_Body", prof, mats["Steel"], col, segments=32))
    # Stamped reinforcing horizontal bucket ribs
    for rz, rr in ((0.095, 0.118), (0.185, 0.131), (bh - 0.004, 0.145)):
        parts.append(make_torus(f"BK_Rib_{rz:.2f}", rr, 0.0042, mats["SteelDark"], col, major_segments=30, minor_segments=8, loc=(0.0, 0.0, rz)))
    # Wire bail handle tilted casually down one side
    bail_pts = sample_bezier_quad((-0.146, 0.0, bh - 0.018), (0.0, 0.165, bh + 0.085), (0.146, 0.0, bh - 0.018), steps=14)
    parts.append(make_tube_along_points("BK_Bail", bail_pts, 0.0045, mats["SteelDark"], col, radial_segments=8))
    parts.append(make_tube_along_points("BK_Grip", bail_pts[5:10], 0.010, mats["AgedTeak"], col, radial_segments=10))
    # Shallow clean soapy water disc inside
    parts.append(make_cylinder("BK_Water", 0.112, 0.120, 0.006, mats["ChaiWater"], col, segments=26, loc=(0.0, 0.0, bh * 0.56)))

    # Blue plastic washing mug (magga) perched beside bucket
    mx, my = 0.195, -0.055
    mug_prof = [(0.0, 0.0), (0.048, 0.0), (0.060, 0.120), (0.064, 0.126), (0.058, 0.128), (0.045, 0.009), (0.0, 0.007)]
    parts.append(make_lathe("MG_Body", mug_prof, mats["PlasticBlue"], col, segments=26, loc=(mx, my, 0.0)))
    m_handle = sample_bezier_cubic((mx + 0.058, my, 0.112), (mx + 0.104, my, 0.108), (mx + 0.102, my, 0.030), (mx + 0.050, my, 0.026), steps=12)
    parts.append(make_tube_along_points("MG_Handle", m_handle, 0.0075, mats["PlasticBlue"], col, radial_segments=8))

    return join_objects_into_mesh("Prop_BucketAndMug_Steel", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 10. HANGING BANANA BUNCH
# ==============================================================================
def build_banana_bunch_hanging(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Cluster of 9 ripe golden bananas hanging from a thick stalk & brass S-hook."""
    parts: List[bpy.types.Object] = []

    # Thick central curved stalk + overhead rope loop & brass S-hook
    stalk_pts = [(0.0, 0.0, 0.34), (0.0, -0.01, 0.27), (0.0, 0.0, 0.19)]
    parts.append(make_tube_along_points("BN_Stalk", stalk_pts, 0.016, mats["BananaTip"], col, radial_segments=10, radii=[0.014, 0.018, 0.022]))
    hook_pts = sample_bezier_quad((0.0, 0.0, 0.34), (0.0, 0.022, 0.405), (0.0, -0.012, 0.435), steps=10)
    parts.append(make_tube_along_points("BN_Hook", hook_pts, 0.0045, mats["Brass"], col, radial_segments=8))

    # 2 fanned tiers of curved bananas (5 lower + 4 upper)
    tiers = ((5, 0.20, 0.048, 0.165), (4, 0.255, 0.042, 0.145))
    idx = 0
    for count, z_top, r_ring, blen in tiers:
        for i in range(count):
            ang = math.radians(-145.0) + math.radians(110.0) * (i / max(count - 1, 1)) if count > 1 else -math.pi * 0.5
            # Fan nicely around front (-Y) hemisphere
            ax, ay = math.cos(ang), math.sin(ang)
            p0 = Vector((ax * r_ring, ay * r_ring, z_top))
            p1 = Vector((ax * (r_ring + 0.068), ay * (r_ring + 0.068), z_top - blen * 0.32))
            p2 = Vector((ax * (r_ring + 0.088), ay * (r_ring + 0.088), z_top - blen * 0.72))
            p3 = Vector((ax * (r_ring + 0.056), ay * (r_ring + 0.056), z_top - blen))
            bpts = sample_bezier_cubic(p0, p1, p2, p3, steps=10)
            radii = [0.008 + 0.012 * math.sin(math.pi * (t / 10.0)) for t in range(11)]
            parts.append(make_tube_along_points(f"BN_Fruit_{idx:02d}", bpts, 0.016, mats["BananaYellow"], col, radial_segments=8, radii=radii))
            # Dark bottom tip cap
            parts.append(make_sphere_uv(f"BN_Tip_{idx:02d}", 0.0065, mats["BananaTip"], col, u_segments=6, v_segments=4, loc=p3))
            idx += 1

    return join_objects_into_mesh("Prop_BananaBunch_Hanging", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 11. HANGING NAMKEEN / SNACK PACKET STRIP
# ==============================================================================
def build_snack_strip_hanging(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Vertical hanging strip of 6 puffed Indian namkeen/chips foil packets."""
    parts: List[bpy.types.Object] = []
    num_packs = 6
    pack_w, pack_d, pack_h = 0.115, 0.036, 0.132
    step_z = 0.122
    top_z = num_packs * step_z + 0.065

    # Hanging spine ribbon & top brass hook
    parts.append(make_beveled_box("SN_Ribbon", (0.018, 0.004, top_z), mats["SteelDark"], col, loc=(0.0, 0.018, top_z * 0.5), bevel=0.001))
    hook_pts = sample_bezier_quad((0.0, 0.018, top_z), (0.0, 0.038, top_z + 0.045), (0.0, 0.002, top_z + 0.062), steps=8)
    parts.append(make_tube_along_points("SN_Hook", hook_pts, 0.0038, mats["Brass"], col, radial_segments=8))

    palette_cycle = (mats["SnackRed"], mats["SnackGreen"], mats["SnackOrange"])
    for i in range(num_packs):
        pz = 0.072 + i * step_z
        pmat = palette_cycle[i % len(palette_cycle)]
        # Puffed foil pillow packet body
        parts.append(make_sphere_uv(f"SN_Pouch_{i}", 1.0, pmat, col, u_segments=12, v_segments=10, loc=(0.0, 0.0, pz), scale=(pack_w * 0.5, pack_d * 0.55, pack_h * 0.46)))
        # Top & bottom crimped silver heat-seal edges
        for sz in (-1, 1):
            parts.append(
                make_beveled_box(f"SN_Seal_{i}_{sz:+d}", (pack_w * 0.94, 0.005, 0.012), mats["Aluminum"], col, loc=(0.0, 0.0, pz + sz * (pack_h * 0.44)), bevel=0.001)
            )
        # Cream front label patch
        parts.append(
            make_beveled_box(f"SN_Label_{i}", (pack_w * 0.62, 0.006, pack_h * 0.34), mats["PaperCream"], col, loc=(0.0, -pack_d * 0.48, pz + 0.004), bevel=0.002)
        )

    return join_objects_into_mesh("Prop_SnackStrip_Hanging", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# 12. CHHOTU HELPER APRON (HOOKED)
# ==============================================================================
def build_chhotu_apron_hooked(mats: Dict[str, bpy.types.Material], col: bpy.types.Collection) -> bpy.types.Object:
    """Folded waist apron with front coin pocket & hanging ties on a brass peg hook."""
    parts: List[bpy.types.Object] = []

    # Brass mounting peg & wall plate
    parts.append(make_cylinder("AP_Plate", 0.032, 0.028, 0.012, mats["DarkWood"], col, segments=16, loc=(0.0, 0.028, 0.68), rot=(math.pi * 0.5, 0.0, 0.0)))
    parts.append(make_cylinder("AP_Peg", 0.008, 0.006, 0.055, mats["Brass"], col, segments=10, loc=(0.0, 0.002, 0.68), rot=(math.pi * 0.5, 0.0, 0.0)))

    # Gently draped cloth apron sheet hanging down from neck loop
    bm = bmesh.new()
    segs_x, segs_z = 10, 12
    w_top, w_bot, h = 0.24, 0.42, 0.56
    grid: List[List[bmesh.types.BMVert]] = []
    for iz in range(segs_z + 1):
        v = iz / segs_z
        z = 0.56 - v * h
        cur_w = w_top + (w_bot - w_top) * (v ** 0.72)
        row = []
        for ix in range(segs_x + 1):
            u = ix / segs_x
            x = (u - 0.5) * cur_w
            # Gentle vertical cloth ripples
            y = -0.014 * (1.0 - v * 0.3) + 0.014 * math.sin(u * math.tau * 2.0) * v
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for iz in range(segs_z):
        for ix in range(segs_x):
            bm.faces.new((grid[iz][ix], grid[iz][ix + 1], grid[iz + 1][ix + 1], grid[iz + 1][ix]))
    bmesh.ops.solidify(bm, geom=list(bm.faces), thickness=0.009)
    parts.append(finalize_bmesh(bm, "AP_Cloth", mats["ApronTeal"], col, smooth=True))

    # Front marigold stripe + kangaroo coin pocket
    parts.append(make_beveled_box("AP_Pocket", (0.21, 0.016, 0.14), mats["ApronTeal"], col, loc=(0.0, -0.020, 0.27), bevel=0.004))
    parts.append(make_beveled_box("AP_PocketTrim", (0.215, 0.018, 0.018), mats["Marigold"], col, loc=(0.0, -0.021, 0.335), bevel=0.002))
    parts.append(make_beveled_box("AP_HemStripe", (0.41, 0.014, 0.028), mats["Marigold"], col, loc=(0.0, -0.012, 0.042), bevel=0.002))

    # Neck strap loop resting over brass peg
    neck_pts = sample_bezier_quad((-0.11, -0.012, 0.56), (0.0, 0.002, 0.705), (0.11, -0.012, 0.56), steps=12)
    parts.append(make_tube_along_points("AP_NeckLoop", neck_pts, 0.009, mats["Marigold"], col, radial_segments=8))
    # Hanging side waist ties
    for sx in (-1, 1):
        tie_pts = sample_bezier_quad((sx * 0.16, -0.014, 0.38), (sx * 0.20, -0.022, 0.24), (sx * 0.18, -0.010, 0.11), steps=8)
        parts.append(make_tube_along_points(f"AP_Tie_{sx:+d}", tie_pts, 0.0065, mats["PaperCream"], col, radial_segments=8))

    return join_objects_into_mesh("Prop_ChhotuApron_Hooked", parts, col, origin_mode="BOTTOM_CENTER")


# ==============================================================================
# ENTRY POINT
# ==============================================================================
def generate_all(mats: Optional[Dict[str, bpy.types.Material]] = None) -> Dict[str, bpy.types.Object]:
    """Generate all 12 expansion props into the Expansion_Props collection."""
    base_mats = mats if mats is not None else build_palette_materials()
    full_mats = _ensure_expansion_materials(base_mats)
    col = get_or_create_collection(EXPANSION_COLLECTION)

    builders = [
        ("Prop_BiscuitPack_ParleG", build_biscuit_pack_parleg),
        ("Prop_NewspaperBundle", build_newspaper_bundle),
        ("Prop_Matka_Terracotta_Ladle", build_matka_terracotta_ladle),
        ("Prop_Dona_SamosaChutney", build_dona_samosa_chutney),
        ("Prop_TiffinCarrier_Steel", build_tiffin_carrier_steel),
        ("Lamp_EmergencyLantern_LED", build_emergency_lantern_led),
        ("Prop_Tarpaulin_RainSheet", build_tarpaulin_rain_sheet),
        ("Sign_RoadsideMilestone", build_roadside_milestone),
        ("Prop_BucketAndMug_Steel", build_bucket_and_mug),
        ("Prop_BananaBunch_Hanging", build_banana_bunch_hanging),
        ("Prop_SnackStrip_Hanging", build_snack_strip_hanging),
        ("Prop_ChhotuApron_Hooked", build_chhotu_apron_hooked),
    ]
    return {name: fn(full_mats, col) for name, fn in builders}


def export_all(assets: Optional[Dict[str, bpy.types.Object]] = None) -> List[str]:
    """Optional helper to export all generated expansion props as Unity-ready FBX files."""
    if assets is None:
        assets = generate_all()
    paths = []
    for name, obj in assets.items():
        paths.append(export_asset_fbx(obj, asset_name=name))
    return paths


if __name__ == "__main__":
    generated = generate_all()
    print(f"[gen_expansion_assets] Generated {len(generated)} props in '{EXPANSION_COLLECTION}'.")
