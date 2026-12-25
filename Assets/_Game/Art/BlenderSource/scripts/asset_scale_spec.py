"""
asset_scale_spec.py
-------------------
Single source of truth mirrored identically from:
  Assets/_Game/Scripts/Core/AssetScaleSpec.cs
  Assets/_Game/Scripts/Core/GamePalette.cs

Coordinate Convention (Blender 4.x / 5.x):
  - 1 BU = 1.0 meter
  - Z-up, right-handed
  - Front faces -Y (standard Blender front view looks toward +Y)
  - Standalone assets: origin at bottom-center (0, 0, 0)
  - Cosmetics: anchored to Thela_Small origin (0, 0, 0)
  - Modular clothes: anchored to Char_Vendor origin (0, 0, 0)
  - Export: axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True,
            apply_scale_options='FBX_SCALE_ALL'

NEVER calls read_factory_settings().
"""

from __future__ import annotations

import math
import os
from typing import Dict, Iterable, List, Optional, Sequence, Tuple

import bpy
import bmesh
from mathutils import Euler, Matrix, Quaternion, Vector


# ==============================================================================
# EXACT MIRRORED DIMENSIONS (AssetScaleSpec.cs)
# ==============================================================================
class AssetScaleSpec:
    # Characters (standing height)
    HUMAN_HEIGHT = 1.72
    HUMAN_SHOULDER_WIDTH = 0.44
    HUMAN_EYE_HEIGHT = 1.60

    # Small & Big Thela  (W, CounterH, D)
    THELA_SMALL_SIZE = (1.92, 0.98, 0.92)
    THELA_BIG_SIZE = (2.85, 1.02, 1.12)
    THELA_WHEEL_RADIUS = 0.25
    THELA_BIG_WHEEL_RADIUS = 0.28
    THELA_CANOPY_HEIGHT = 2.24
    THELA_BIG_CANOPY_HEIGHT = 2.42

    # Furniture (ergonomic match to 1.72m human)
    PLASTIC_STOOL_HEIGHT = 0.43
    PLASTIC_STOOL_DIAMETER = 0.34
    FOLDING_CHAIR_SEAT_HEIGHT = 0.46
    FOLDING_CHAIR_BACK_HEIGHT = 0.84
    TEA_TABLE_HEIGHT = 0.58
    TEA_TABLE_TOP_SIZE = (0.76, 0.76)
    CHARPAI_BENCH_SIZE = (1.42, 0.44, 0.64)  # W, H, D

    # Cups & Vessels
    KULHAD_HEIGHT = 0.091
    CUTTING_GLASS_HEIGHT = 0.094
    PAPER_CUP_HEIGHT = 0.091
    STEEL_TUMBLER_HEIGHT = 0.105
    PATILA_HEIGHT = 0.153
    PATILA_DIAMETER = 0.28
    KETTLE_HEIGHT = 0.22
    MILK_JUG_HEIGHT = 0.215
    GAS_CYLINDER_HEIGHT = 0.58
    GAS_CYLINDER_DIAMETER = 0.324
    STOVE_HEIGHT = 0.098
    STOVE_FOOTPRINT = (0.36, 0.34)

    # Dabbe & Utensils
    DABBA_HEIGHT = 0.11
    DABBA_DIAMETER = 0.144
    SPOON_LENGTH = 0.19
    LADLE_LENGTH = 0.34
    STRAINER_LENGTH = 0.23
    CHIMTA_LENGTH = 0.26

    # Cleaning & Handheld Devices
    BROOM_LENGTH = 0.94
    WATER_PIPE_COIL_DIAMETER = 0.36
    DUSTBIN_HEIGHT = 0.56
    SMARTPHONE_SIZE = (0.078, 0.162, 0.011)  # W, H, Thickness
    LANTERN_HEIGHT = 0.245
    DIYA_DIAMETER = 0.088


# Shared Thela_Small cosmetic anchor constants (keeps cosmetics flush with posts/counter)
THELA_SMALL_POST_X = AssetScaleSpec.THELA_SMALL_SIZE[0] * 0.5 - 0.045
THELA_SMALL_POST_Y = AssetScaleSpec.THELA_SMALL_SIZE[2] * 0.5 - 0.045
THELA_SMALL_COUNTER_Z = AssetScaleSpec.THELA_SMALL_SIZE[1]
THELA_SMALL_CANOPY_Z = AssetScaleSpec.THELA_CANOPY_HEIGHT

# Output paths
PROJECT_ROOT = "C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype"
BLENDER_SOURCE_DIR = f"{PROJECT_ROOT}/Assets/_Game/Art/BlenderSource"
BLEND_FILE_PATH = f"{BLENDER_SOURCE_DIR}/ChaiPrototypeAssets.blend"
FBX_EXPORT_DIR = f"{PROJECT_ROOT}/Assets/_Game/Resources/BlenderModels"
PREVIEW_DIR = "C:/Users/divya/.gemini/antigravity/brain/0555695d-3b7c-4acf-ae87-029bacdb29d8/previews"

GENERATED_COLLECTIONS = (
    "Thele",
    "Cosmetics",
    "Furniture_Lights",
    "Utensils_Food",
    "Characters_Clothes",
    "Studio_Preview",
)


# ==============================================================================
# "CHAI DUSK" PALETTE (GamePalette.cs + prompt hex specs)
# ==============================================================================
PALETTE_HEX: Dict[str, str] = {
    # Core requested Chai Dusk hues
    "RoadAsphalt": "#4B464E",
    "WallCream": "#E9D7B8",
    "WallOchre": "#D98E4F",
    "WallTeal": "#4C8288",
    "AgedTeak": "#7C4E35",
    "Vermilion": "#E05232",
    "Marigold": "#FFB830",
    "MintFresh": "#4F9A5A",
    "ShadowIndigo": "#3E4266",
    "Brass": "#CFA459",
    "TerracottaCup": "#B55A3C",
    "CylinderRed": "#C6332D",
    "Steel": "#C3C9D0",
    # Extended Chai Dusk accents (from GamePalette.cs)
    "DarkWood": "#523426",
    "RoyalTeal": "#2C6E75",
    "Saffron": "#F28627",
    "SteelDark": "#6B727E",
    "PlasticBlue": "#2F6FA8",
    "ChaiBrew": "#9D6238",
    "ChaiPerfect": "#C0793B",
    "ChaiMilk": "#F5EEDC",
    "ChaiWater": "#8EC5D6",
    "ChaiPattiDark": "#3B281E",
    "SugarCream": "#F7F2E8",
    "AdrakTan": "#C49D6A",
    "ElaichiGreen": "#7AA365",
    "PepperDark": "#2D292A",
    "FlameBlue": "#3BA8FF",
    "FlameOrange": "#FF8B2E",
    "GlassTint": "#B9DCE0",
    "RopeTan": "#C2A06B",
    "HoseGreen": "#3C8D55",
    "RubberDark": "#26252B",
    "IronDark": "#3A3E47",
    "Aluminum": "#D2D7DC",
    "Copper": "#B86E48",
    "PaperCream": "#EFE6D2",
    "LemonYellow": "#F2D43C",
    "ChiliGreen": "#3E8C44",
    "MangoLeaf": "#3B7A41",
    "Tamarind": "#6F2D27",
    "ChutneyGreen": "#5AA44E",
    "SamosaGold": "#D48C3B",
    "BunGold": "#C87D36",
    "ButterCream": "#F8E39A",
    "PohaYellow": "#E9BF3B",
    "LeatherBrown": "#6E3F29",
    # Characters & clothing
    "SkinWarmA": "#C9926B",
    "SkinWarmB": "#B57C56",
    "SkinWarmC": "#D9A882",
    "HairDark": "#2B2223",
    "KurtaCream": "#EFE4CC",
    "ShirtSky": "#6993B5",
    "SareeMagenta": "#B94462",
    "HoodieMustard": "#D49B34",
    "TrousersSlate": "#3F4454",
    "WhiteCotton": "#F4EFE6",
    # Lights & emissives
    "WarmBulbGlow": "#FFCE6B",
    "DiwaliWarm": "#FFD166",
    "DiwaliCoral": "#FF6E4A",
    "DiwaliMint": "#6EE7B7",
    "ScreenGlow": "#78A9B5",
    "Cardboard": "#B99163",
    "BreadCream": "#EAD7B4",
    "MasalaFill": "#A64B2A",
    "FoilGold": "#E0B450",
    "ChataiStripe": "#C94D38",
    "ChataiNatural": "#D4B982",
    "OutlineInk": "#2A2635",
}


# ==============================================================================
# COLOR & MATERIAL HELPERS (Blender 4.x / 5.x safe)
# ==============================================================================
def srgb_to_linear(c: float) -> float:
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_to_rgba(hex_str: str, alpha: float = 1.0) -> Tuple[float, float, float, float]:
    h = hex_str.lstrip("#")
    r = srgb_to_linear(int(h[0:2], 16) / 255.0)
    g = srgb_to_linear(int(h[2:4], 16) / 255.0)
    b = srgb_to_linear(int(h[4:6], 16) / 255.0)
    return (r, g, b, alpha)


def _set_bsdf_input(bsdf, names: Sequence[str], value) -> None:
    """Safely assign a Principled BSDF socket across Blender 3.6/4.x/5.x renames."""
    for name in names:
        sock = bsdf.inputs.get(name)
        if sock is not None:
            sock.default_value = value
            return


def get_or_create_material(
    name: str,
    hex_color: str,
    *,
    roughness: float = 0.55,
    metallic: float = 0.0,
    specular: float = 0.35,
    transmission: float = 0.0,
    alpha: float = 1.0,
    ior: float = 1.45,
    emission_hex: Optional[str] = None,
    emission_strength: float = 0.0,
    coat_weight: float = 0.0,
) -> bpy.types.Material:
    mat_name = f"Mat_{name}"
    existing = bpy.data.materials.get(mat_name)
    if existing is not None:
        return existing

    mat = bpy.data.materials.new(name=mat_name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf is None:
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        out = nt.nodes.get("Material Output") or nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    rgba = hex_to_rgba(hex_color, alpha)
    _set_bsdf_input(bsdf, ("Base Color",), rgba)
    _set_bsdf_input(bsdf, ("Roughness",), roughness)
    _set_bsdf_input(bsdf, ("Metallic",), metallic)
    _set_bsdf_input(bsdf, ("Specular IOR Level", "Specular"), specular)
    _set_bsdf_input(bsdf, ("IOR",), ior)
    _set_bsdf_input(bsdf, ("Coat Weight", "Clearcoat"), coat_weight)

    if transmission > 0.0:
        _set_bsdf_input(bsdf, ("Transmission Weight", "Transmission"), transmission)
        if hasattr(mat, "blend_method"):
            try:
                mat.blend_method = "BLEND"
            except Exception:
                pass
    elif alpha < 0.999:
        _set_bsdf_input(bsdf, ("Alpha",), alpha)
        if hasattr(mat, "blend_method"):
            try:
                mat.blend_method = "BLEND"
            except Exception:
                pass

    if emission_hex and emission_strength > 0.0:
        _set_bsdf_input(bsdf, ("Emission Color", "Emission"), hex_to_rgba(emission_hex, 1.0))
        _set_bsdf_input(bsdf, ("Emission Strength",), emission_strength)

    # Set clean viewport display color for Solid view
    mat.diffuse_color = rgba
    return mat


def build_palette_materials() -> Dict[str, bpy.types.Material]:
    """Create and return the shared Chai Dusk material library."""
    p = PALETTE_HEX
    mats = {
        # Woods
        "AgedTeak": get_or_create_material("AgedTeak", p["AgedTeak"], roughness=0.62),
        "DarkWood": get_or_create_material("DarkWood", p["DarkWood"], roughness=0.66),
        "RopeTan": get_or_create_material("RopeTan", p["RopeTan"], roughness=0.88),
        "Cardboard": get_or_create_material("Cardboard", p["Cardboard"], roughness=0.84),
        # Metals
        "Brass": get_or_create_material("Brass", p["Brass"], roughness=0.28, metallic=0.92),
        "Steel": get_or_create_material("Steel", p["Steel"], roughness=0.26, metallic=0.88),
        "Aluminum": get_or_create_material("Aluminum", p["Aluminum"], roughness=0.34, metallic=0.85),
        "SteelDark": get_or_create_material("SteelDark", p["SteelDark"], roughness=0.40, metallic=0.82),
        "IronDark": get_or_create_material("IronDark", p["IronDark"], roughness=0.52, metallic=0.78),
        "Copper": get_or_create_material("Copper", p["Copper"], roughness=0.32, metallic=0.90),
        "FoilGold": get_or_create_material("FoilGold", p["FoilGold"], roughness=0.30, metallic=0.86),
        # Painted / stylized cartoony solids
        "Vermilion": get_or_create_material("Vermilion", p["Vermilion"], roughness=0.48, coat_weight=0.15),
        "CylinderRed": get_or_create_material("CylinderRed", p["CylinderRed"], roughness=0.40, coat_weight=0.28),
        "WallCream": get_or_create_material("WallCream", p["WallCream"], roughness=0.68),
        "WallOchre": get_or_create_material("WallOchre", p["WallOchre"], roughness=0.62),
        "WallTeal": get_or_create_material("WallTeal", p["WallTeal"], roughness=0.52),
        "RoyalTeal": get_or_create_material("RoyalTeal", p["RoyalTeal"], roughness=0.46),
        "Marigold": get_or_create_material("Marigold", p["Marigold"], roughness=0.64),
        "Saffron": get_or_create_material("Saffron", p["Saffron"], roughness=0.60),
        "MintFresh": get_or_create_material("MintFresh", p["MintFresh"], roughness=0.54),
        "PlasticBlue": get_or_create_material("PlasticBlue", p["PlasticBlue"], roughness=0.32, coat_weight=0.35),
        "HoseGreen": get_or_create_material("HoseGreen", p["HoseGreen"], roughness=0.42),
        "RubberDark": get_or_create_material("RubberDark", p["RubberDark"], roughness=0.82),
        "ShadowIndigo": get_or_create_material("ShadowIndigo", p["ShadowIndigo"], roughness=0.65),
        "RoadAsphalt": get_or_create_material("RoadAsphalt", p["RoadAsphalt"], roughness=0.88),
        "OutlineInk": get_or_create_material("OutlineInk", p["OutlineInk"], roughness=0.72),
        # Clay / Paper / Fabric
        "TerracottaCup": get_or_create_material("TerracottaCup", p["TerracottaCup"], roughness=0.78),
        "PaperCream": get_or_create_material("PaperCream", p["PaperCream"], roughness=0.82),
        "ChataiStripe": get_or_create_material("ChataiStripe", p["ChataiStripe"], roughness=0.88),
        "ChataiNatural": get_or_create_material("ChataiNatural", p["ChataiNatural"], roughness=0.90),
        "LeatherBrown": get_or_create_material("LeatherBrown", p["LeatherBrown"], roughness=0.58),
        "WhiteCotton": get_or_create_material("WhiteCotton", p["WhiteCotton"], roughness=0.86),
        # Glass & Liquids
        "GlassTint": get_or_create_material(
            "GlassTint", p["GlassTint"], roughness=0.08, specular=0.8, transmission=0.78, alpha=0.38, ior=1.50
        ),
        "GlassShowcase": get_or_create_material(
            "GlassShowcase", p["GlassTint"], roughness=0.06, specular=0.85, transmission=0.82, alpha=0.28, ior=1.50
        ),
        "ChaiBrew": get_or_create_material("ChaiBrew", p["ChaiBrew"], roughness=0.16, coat_weight=0.6),
        "ChaiPerfect": get_or_create_material("ChaiPerfect", p["ChaiPerfect"], roughness=0.18, coat_weight=0.55),
        "ChaiMilk": get_or_create_material("ChaiMilk", p["ChaiMilk"], roughness=0.16, coat_weight=0.5),
        "ChaiWater": get_or_create_material("ChaiWater", p["ChaiWater"], roughness=0.08, transmission=0.45, alpha=0.65),
        # Spices & Food
        "ChaiPattiDark": get_or_create_material("ChaiPattiDark", p["ChaiPattiDark"], roughness=0.92),
        "SugarCream": get_or_create_material("SugarCream", p["SugarCream"], roughness=0.55, specular=0.5),
        "AdrakTan": get_or_create_material("AdrakTan", p["AdrakTan"], roughness=0.78),
        "ElaichiGreen": get_or_create_material("ElaichiGreen", p["ElaichiGreen"], roughness=0.74),
        "PepperDark": get_or_create_material("PepperDark", p["PepperDark"], roughness=0.66),
        "LemonYellow": get_or_create_material("LemonYellow", p["LemonYellow"], roughness=0.46, coat_weight=0.2),
        "ChiliGreen": get_or_create_material("ChiliGreen", p["ChiliGreen"], roughness=0.38, coat_weight=0.25),
        "MangoLeaf": get_or_create_material("MangoLeaf", p["MangoLeaf"], roughness=0.56),
        "Tamarind": get_or_create_material("Tamarind", p["Tamarind"], roughness=0.28, coat_weight=0.4),
        "ChutneyGreen": get_or_create_material("ChutneyGreen", p["ChutneyGreen"], roughness=0.34, coat_weight=0.35),
        "SamosaGold": get_or_create_material("SamosaGold", p["SamosaGold"], roughness=0.68),
        "BunGold": get_or_create_material("BunGold", p["BunGold"], roughness=0.46, coat_weight=0.22),
        "BreadCream": get_or_create_material("BreadCream", p["BreadCream"], roughness=0.80),
        "MasalaFill": get_or_create_material("MasalaFill", p["MasalaFill"], roughness=0.76),
        "ButterCream": get_or_create_material("ButterCream", p["ButterCream"], roughness=0.30, coat_weight=0.3),
        "PohaYellow": get_or_create_material("PohaYellow", p["PohaYellow"], roughness=0.74),
        # Characters
        "SkinWarmA": get_or_create_material("SkinWarmA", p["SkinWarmA"], roughness=0.62),
        "SkinWarmB": get_or_create_material("SkinWarmB", p["SkinWarmB"], roughness=0.62),
        "SkinWarmC": get_or_create_material("SkinWarmC", p["SkinWarmC"], roughness=0.60),
        "HairDark": get_or_create_material("HairDark", p["HairDark"], roughness=0.58),
        "KurtaCream": get_or_create_material("KurtaCream", p["KurtaCream"], roughness=0.86),
        "ShirtSky": get_or_create_material("ShirtSky", p["ShirtSky"], roughness=0.80),
        "SareeMagenta": get_or_create_material("SareeMagenta", p["SareeMagenta"], roughness=0.68),
        "HoodieMustard": get_or_create_material("HoodieMustard", p["HoodieMustard"], roughness=0.88),
        "TrousersSlate": get_or_create_material("TrousersSlate", p["TrousersSlate"], roughness=0.84),
        # Emissives
        "WarmBulbGlow": get_or_create_material(
            "WarmBulbGlow", p["WarmBulbGlow"], roughness=0.18,
            emission_hex=p["WarmBulbGlow"], emission_strength=4.8,
        ),
        "DiwaliWarm": get_or_create_material(
            "DiwaliWarm", p["DiwaliWarm"], roughness=0.20,
            emission_hex=p["DiwaliWarm"], emission_strength=5.2,
        ),
        "DiwaliCoral": get_or_create_material(
            "DiwaliCoral", p["DiwaliCoral"], roughness=0.20,
            emission_hex=p["DiwaliCoral"], emission_strength=5.0,
        ),
        "DiwaliMint": get_or_create_material(
            "DiwaliMint", p["DiwaliMint"], roughness=0.20,
            emission_hex=p["DiwaliMint"], emission_strength=4.6,
        ),
        "FlameBlue": get_or_create_material(
            "FlameBlue", p["FlameBlue"], roughness=0.15,
            emission_hex=p["FlameBlue"], emission_strength=5.0,
        ),
        "FlameOrange": get_or_create_material(
            "FlameOrange", p["FlameOrange"], roughness=0.15,
            emission_hex=p["FlameOrange"], emission_strength=6.5,
        ),
        "ScreenGlow": get_or_create_material(
            "ScreenGlow", p["ScreenGlow"], roughness=0.12, coat_weight=0.8,
            emission_hex=p["ScreenGlow"], emission_strength=1.4,
        ),
    }
    return mats


# ==============================================================================
# COLLECTION & SCENE CLEANUP (NEVER read_factory_settings!)
# ==============================================================================
def get_or_create_collection(name: str, parent: Optional[bpy.types.Collection] = None) -> bpy.types.Collection:
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        target_parent = parent if parent is not None else bpy.context.scene.collection
        target_parent.children.link(col)
    return col


def clear_collection_objects(name: str) -> None:
    col = bpy.data.collections.get(name)
    if col is None:
        return
    for obj in list(col.objects):
        data = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        if data is not None and data.users == 0:
            if isinstance(data, bpy.types.Mesh):
                bpy.data.meshes.remove(data)
            elif isinstance(data, bpy.types.Light):
                bpy.data.lights.remove(data)
            elif isinstance(data, bpy.types.Camera):
                bpy.data.cameras.remove(data)


def clear_generated_collections(names: Iterable[str] = GENERATED_COLLECTIONS) -> None:
    """Safely remove ONLY our generated collections & orphan meshes — never resets Blender."""
    for name in names:
        clear_collection_objects(name)
        col = bpy.data.collections.get(name)
        if col is not None and len(col.children) == 0 and len(col.objects) == 0:
            bpy.data.collections.remove(col)


def link_to_collection(obj: bpy.types.Object, col: bpy.types.Collection) -> None:
    for existing_col in list(obj.users_collection):
        existing_col.objects.unlink(obj)
    col.objects.link(obj)


# ==============================================================================
# MESH / BMESH UTILITIES (context-free, Blender 4.x / 5.x clean)
# ==============================================================================
def apply_box_uv(bm: bmesh.types.BMesh, scale: float = 1.0) -> None:
    """Assign clean context-free cubic/box UV projection directly in bmesh."""
    uv_layer = bm.loops.layers.uv.verify()
    for face in bm.faces:
        n = face.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in face.loops:
            co = loop.vert.co
            if az >= ax and az >= ay:
                u, v = co.x * scale, co.y * scale
            elif ax >= ay:
                u, v = co.y * scale, co.z * scale
            else:
                u, v = co.x * scale, co.z * scale
            loop[uv_layer].uv = (u, v)


def finalize_bmesh(
    bm: bmesh.types.BMesh,
    name: str,
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    smooth: bool = True,
    uv_scale: float = 1.0,
    recalc_normals: bool = True,
    merge_dist: float = 0.0,
) -> bpy.types.Object:
    if merge_dist > 0.0 and len(bm.verts) > 0:
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=merge_dist)
    if recalc_normals and len(bm.faces) > 0:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if len(bm.faces) > 0:
        apply_box_uv(bm, scale=uv_scale)

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    if smooth and len(mesh.polygons) > 0:
        mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
    mesh.update()

    obj = bpy.data.objects.new(name, mesh)
    if mat is not None:
        obj.data.materials.append(mat)
    if col is not None:
        col.objects.link(obj)
    else:
        bpy.context.scene.collection.objects.link(obj)
    return obj


def _xform_matrix(
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot: Sequence[float] = (0.0, 0.0, 0.0),
    scale: Sequence[float] = (1.0, 1.0, 1.0),
) -> Matrix:
    mat_t = Matrix.Translation(Vector(loc))
    mat_r = Euler(rot, "XYZ").to_matrix().to_4x4()
    mat_s = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
    return mat_t @ mat_r @ mat_s


def make_beveled_box(
    name: str,
    size: Sequence[float],
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.006,
    segments: int = 2,
    smooth: bool = True,
) -> bpy.types.Object:
    sx, sy, sz = size
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Diagonal((sx, sy, sz, 1.0)))
    max_bev = min(sx, sy, sz) * 0.42
    actual_bev = min(bevel, max_bev)
    if actual_bev > 1e-5 and segments >= 1:
        bmesh.ops.bevel(
            bm,
            geom=list(bm.edges),
            offset=actual_bev,
            segments=segments,
            profile=0.5,
            affect="EDGES",
            clamp_overlap=True,
        )
    bmesh.ops.transform(bm, matrix=_xform_matrix(loc, rot), verts=bm.verts)
    return finalize_bmesh(bm, name, mat, col, smooth=smooth)


def make_cylinder(
    name: str,
    radius_bottom: float,
    radius_top: Optional[float] = None,
    height: float = 0.1,
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    segments: int = 24,
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot: Sequence[float] = (0.0, 0.0, 0.0),
    bevel: float = 0.0,
    bevel_segments: int = 2,
    cap_ends: bool = True,
    smooth: bool = True,
) -> bpy.types.Object:
    if radius_top is None:
        radius_top = radius_bottom
    bm = bmesh.new()
    bmesh.ops.create_cone(
        bm,
        cap_ends=cap_ends,
        cap_tris=False,
        segments=segments,
        radius1=radius_bottom,
        radius2=radius_top,
        depth=height,
    )
    if bevel > 1e-5 and cap_ends:
        rim_edges = [
            e for e in bm.edges
            if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.dot(e.link_faces[1].normal)) < 0.75
        ]
        if rim_edges:
            max_b = min(radius_bottom, radius_top, height * 0.5) * 0.4
            bmesh.ops.bevel(
                bm,
                geom=rim_edges,
                offset=min(bevel, max_b),
                segments=bevel_segments,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
    bmesh.ops.transform(bm, matrix=_xform_matrix(loc, rot), verts=bm.verts)
    return finalize_bmesh(bm, name, mat, col, smooth=smooth)


def make_sphere_uv(
    name: str,
    radius: float,
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    u_segments: int = 20,
    v_segments: int = 12,
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot: Sequence[float] = (0.0, 0.0, 0.0),
    scale: Sequence[float] = (1.0, 1.0, 1.0),
    smooth: bool = True,
) -> bpy.types.Object:
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u_segments, v_segments=v_segments, radius=radius)
    bmesh.ops.transform(bm, matrix=_xform_matrix(loc, rot, scale), verts=bm.verts)
    return finalize_bmesh(bm, name, mat, col, smooth=smooth)


def make_lathe(
    name: str,
    profile_rz: Sequence[Tuple[float, float]],
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    segments: int = 32,
    angle: float = math.tau,
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot: Sequence[float] = (0.0, 0.0, 0.0),
    close_loop: bool = False,
    smooth: bool = True,
    cap_bottom: bool = False,
    cap_top: bool = False,
) -> bpy.types.Object:
    """Create a smooth lathe/spin mesh from (radius, z) profile points in the X-Z plane."""
    bm = bmesh.new()
    verts = [bm.verts.new((max(r, 0.0), 0.0, z)) for (r, z) in profile_rz]
    edges = []
    for i in range(len(verts) - 1):
        edges.append(bm.edges.new((verts[i], verts[i + 1])))
    if close_loop and len(verts) > 2:
        edges.append(bm.edges.new((verts[-1], verts[0])))

    geom = list(verts) + list(edges)
    bmesh.ops.spin(
        bm,
        geom=geom,
        cent=(0.0, 0.0, 0.0),
        axis=(0.0, 0.0, 1.0),
        angle=angle,
        steps=segments,
        use_merge=(abs(angle - math.tau) < 1e-4),
    )

    if abs(angle - math.tau) < 1e-4:
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)

    # Optionally cap open ends with center vertex
    if cap_bottom and profile_rz[0][0] > 1e-4:
        z0 = profile_rz[0][1]
        ring = [v for v in bm.verts if abs(v.co.z - z0) < 1e-4 and abs(v.co.xy.length - profile_rz[0][0]) < 1e-3]
        if len(ring) >= 3:
            ring.sort(key=lambda v: math.atan2(v.co.y, v.co.x))
            c = bm.verts.new((0.0, 0.0, z0))
            for i in range(len(ring)):
                bm.faces.new((ring[(i + 1) % len(ring)], ring[i], c))
    if cap_top and profile_rz[-1][0] > 1e-4:
        z1 = profile_rz[-1][1]
        ring = [v for v in bm.verts if abs(v.co.z - z1) < 1e-4 and abs(v.co.xy.length - profile_rz[-1][0]) < 1e-3]
        if len(ring) >= 3:
            ring.sort(key=lambda v: math.atan2(v.co.y, v.co.x))
            c = bm.verts.new((0.0, 0.0, z1))
            for i in range(len(ring)):
                bm.faces.new((ring[i], ring[(i + 1) % len(ring)], c))

    bmesh.ops.transform(bm, matrix=_xform_matrix(loc, rot), verts=bm.verts)
    return finalize_bmesh(bm, name, mat, col, smooth=smooth, merge_dist=1e-5)


def make_torus(
    name: str,
    major_radius: float,
    minor_radius: float,
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    major_segments: int = 32,
    minor_segments: int = 12,
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot: Sequence[float] = (0.0, 0.0, 0.0),
    smooth: bool = True,
) -> bpy.types.Object:
    profile = [
        (
            major_radius + minor_radius * math.cos(math.tau * i / minor_segments),
            minor_radius * math.sin(math.tau * i / minor_segments),
        )
        for i in range(minor_segments)
    ]
    return make_lathe(
        name,
        profile,
        mat,
        col,
        segments=major_segments,
        close_loop=True,
        loc=loc,
        rot=rot,
        smooth=smooth,
    )


def make_tube_along_points(
    name: str,
    points: Sequence[Sequence[float]],
    radius: float,
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    radial_segments: int = 12,
    radii: Optional[Sequence[float]] = None,
    closed: bool = False,
    cap_ends: bool = True,
    smooth: bool = True,
) -> bpy.types.Object:
    """Sweep a smooth circular cross-section along 3D polyline points with parallel transport."""
    pts = [Vector(p) for p in points]
    n = len(pts)
    if n < 2:
        raise ValueError(f"make_tube_along_points({name}): need at least 2 points")

    bm = bmesh.new()
    rings: List[List[bmesh.types.BMVert]] = []

    tangents: List[Vector] = []
    for i in range(n):
        if closed:
            t = (pts[(i + 1) % n] - pts[(i - 1) % n]).normalized()
        elif i == 0:
            t = (pts[1] - pts[0]).normalized()
        elif i == n - 1:
            t = (pts[-1] - pts[-2]).normalized()
        else:
            t = (pts[i + 1] - pts[i - 1]).normalized()
        if t.length < 1e-6:
            t = Vector((0.0, 0.0, 1.0))
        tangents.append(t)

    # Initial frame
    t0 = tangents[0]
    ref = Vector((0.0, 0.0, 1.0)) if abs(t0.z) < 0.9 else Vector((1.0, 0.0, 0.0))
    normal = t0.cross(ref).normalized()
    binormal = t0.cross(normal).normalized()

    for i in range(n):
        ti = tangents[i]
        if i > 0:
            q = tangents[i - 1].rotation_difference(ti)
            normal = (q @ normal).normalized()
            binormal = ti.cross(normal).normalized()
        r = radii[i] if radii is not None else radius
        ring = []
        for s in range(radial_segments):
            ang = math.tau * s / radial_segments
            offset = (normal * math.cos(ang) + binormal * math.sin(ang)) * r
            ring.append(bm.verts.new(pts[i] + offset))
        rings.append(ring)

    ring_count = n if closed else n - 1
    for i in range(ring_count):
        r0 = rings[i]
        r1 = rings[(i + 1) % n]
        for s in range(radial_segments):
            s_next = (s + 1) % radial_segments
            bm.faces.new((r0[s], r0[s_next], r1[s_next], r1[s]))

    if not closed and cap_ends:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(list(rings[-1]))

    return finalize_bmesh(bm, name, mat, col, smooth=smooth)


def sample_catenary(
    p0: Sequence[float],
    p1: Sequence[float],
    sag: float,
    steps: int = 12,
) -> List[Vector]:
    """Sample a natural parabolic/catenary swag between two 3D anchor points."""
    a, b = Vector(p0), Vector(p1)
    pts = []
    for i in range(steps + 1):
        t = i / steps
        p = a.lerp(b, t)
        p.z -= 4.0 * sag * t * (1.0 - t)
        pts.append(p)
    return pts


def sample_bezier_quad(
    p0: Sequence[float],
    p1: Sequence[float],
    p2: Sequence[float],
    steps: int = 14,
) -> List[Vector]:
    a, b, c = Vector(p0), Vector(p1), Vector(p2)
    return [(1 - t) ** 2 * a + 2 * (1 - t) * t * b + t ** 2 * c for t in [i / steps for i in range(steps + 1)]]


def sample_bezier_cubic(
    p0: Sequence[float],
    p1: Sequence[float],
    p2: Sequence[float],
    p3: Sequence[float],
    steps: int = 16,
) -> List[Vector]:
    a, b, c, d = Vector(p0), Vector(p1), Vector(p2), Vector(p3)
    out = []
    for i in range(steps + 1):
        t = i / steps
        u = 1.0 - t
        out.append(u**3 * a + 3 * u**2 * t * b + 3 * u * t**2 * c + t**3 * d)
    return out


def make_fluted_cup(
    name: str,
    r_bottom: float,
    r_top: float,
    height: float,
    wall: float,
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
    *,
    flutes: int = 12,
    flute_depth: float = 0.0028,
    base_height: float = 0.015,
    loc: Sequence[float] = (0.0, 0.0, 0.0),
) -> bpy.types.Object:
    """Create a stylized fluted cutting-chai glass with thick weighted base & smooth rim."""
    bm = bmesh.new()
    segs = flutes * 3
    rings_spec = [
        (0.0, r_bottom * 0.90, 0.0),
        (0.003, r_bottom, 0.0),
        (base_height, r_bottom + (r_top - r_bottom) * (base_height / height), 0.15),
        (height * 0.35, r_bottom + (r_top - r_bottom) * 0.35, 1.0),
        (height * 0.72, r_bottom + (r_top - r_bottom) * 0.72, 1.0),
        (height * 0.84, r_bottom + (r_top - r_bottom) * 0.84, 0.25),
        (height * 0.96, r_top - 0.001, 0.0),
        (height, r_top + 0.0012, 0.0),
        (height, r_top - wall, 0.0),
        (base_height + 0.004, r_bottom - wall * 0.85, 0.0),
    ]

    rings = []
    for z, r_base, f_amp in rings_spec:
        ring = []
        for s in range(segs):
            ang = math.tau * s / segs
            flute_wave = math.cos(flutes * ang)
            # Crisp softened facet ridges
            r = r_base - flute_depth * f_amp * (0.5 - 0.5 * flute_wave)
            ring.append(bm.verts.new((r * math.cos(ang), r * math.sin(ang), z)))
        rings.append(ring)

    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))

    # Close outer bottom & inner floor
    c_bot = bm.verts.new((0.0, 0.0, 0.0))
    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((rings[0][sn], rings[0][s], c_bot))

    c_in = bm.verts.new((0.0, 0.0, base_height + 0.003))
    last = rings[-1]
    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((last[s], last[sn], c_in))

    bmesh.ops.transform(bm, matrix=_xform_matrix(loc), verts=bm.verts)
    return finalize_bmesh(bm, name, mat, col, smooth=True)


def make_rivet_row(
    prefix: str,
    start: Sequence[float],
    end: Sequence[float],
    count: int,
    radius: float,
    normal_axis: Sequence[float],
    mat: Optional[bpy.types.Material] = None,
    col: Optional[bpy.types.Collection] = None,
) -> List[bpy.types.Object]:
    """Place hemispherical brass/iron rivets evenly along a segment."""
    a, b = Vector(start), Vector(end)
    n = Vector(normal_axis).normalized()
    q = Vector((0.0, 0.0, 1.0)).rotation_difference(n)
    rot_eul = q.to_euler("XYZ")
    objs = []
    for i in range(count):
        t = 0.5 if count == 1 else i / (count - 1)
        pos = a.lerp(b, t)
        o = make_sphere_uv(
            f"{prefix}_{i:02d}",
            radius=radius,
            mat=mat,
            col=col,
            u_segments=10,
            v_segments=6,
            loc=pos,
            rot=rot_eul,
            scale=(1.0, 1.0, 0.55),
        )
        objs.append(o)
    return objs


def make_plank_panel(
    prefix: str,
    width: float,
    thickness: float,
    height: float,
    num_planks: int,
    gap: float,
    mat: bpy.types.Material,
    col: bpy.types.Collection,
    *,
    loc: Sequence[float] = (0.0, 0.0, 0.0),
    rot: Sequence[float] = (0.0, 0.0, 0.0),
    horizontal: bool = True,
    bevel: float = 0.004,
) -> List[bpy.types.Object]:
    """Build beveled wood plank slats inside a local frame centered at loc."""
    xform = _xform_matrix(loc, rot)
    objs = []
    if horizontal:
        pw = (height - gap * (num_planks - 1)) / num_planks
        for i in range(num_planks):
            z_off = -height * 0.5 + pw * 0.5 + i * (pw + gap)
            p = make_beveled_box(
                f"{prefix}_Plank{i:02d}",
                (width, thickness, pw),
                mat,
                col,
                bevel=bevel,
                segments=2,
            )
            p.matrix_world = xform @ Matrix.Translation((0.0, 0.0, z_off))
            objs.append(p)
    else:
        pw = (width - gap * (num_planks - 1)) / num_planks
        for i in range(num_planks):
            x_off = -width * 0.5 + pw * 0.5 + i * (pw + gap)
            p = make_beveled_box(
                f"{prefix}_Plank{i:02d}",
                (pw, thickness, height),
                mat,
                col,
                bevel=bevel,
                segments=2,
            )
            p.matrix_world = xform @ Matrix.Translation((x_off, 0.0, 0.0))
            objs.append(p)
    return objs


def join_objects_into_mesh(
    name: str,
    objs: Sequence[bpy.types.Object],
    col: bpy.types.Collection,
    *,
    origin_mode: str = "KEEP",  # "KEEP", "BOTTOM_CENTER", "CENTER"
    target_origin: Optional[Sequence[float]] = None,
) -> bpy.types.Object:
    """
    Pure-data multi-material mesh join (no context poll issues!).
    Preserves exact world-space transforms of all input mesh objects and material slots.
    """
    valid = [o for o in objs if o is not None and o.type == "MESH"]
    if not valid:
        raise ValueError(f"join_objects_into_mesh({name}): no mesh objects provided")

    # Collect unique materials in stable order
    mat_list: List[bpy.types.Material] = []
    mat_to_idx: Dict[str, int] = {}
    for o in valid:
        for slot in o.material_slots:
            m = slot.material
            if m is not None and m.name not in mat_to_idx:
                mat_to_idx[m.name] = len(mat_list)
                mat_list.append(m)

    bm_out = bmesh.new()
    uv_out = bm_out.loops.layers.uv.verify()
    bpy.context.view_layer.update()

    for o in valid:
        mesh = o.data
        bm_tmp = bmesh.new()
        bm_tmp.from_mesh(mesh)
        bm_tmp.verts.index_update()
        bm_tmp.transform(o.matrix_world)
        uv_tmp = bm_tmp.loops.layers.uv.active

        # Map local material indices to combined material indices
        local_map: Dict[int, int] = {}
        for li, slot in enumerate(o.material_slots):
            if slot.material is not None:
                local_map[li] = mat_to_idx[slot.material.name]

        vert_map = {}
        for v in bm_tmp.verts:
            vert_map[v.index] = bm_out.verts.new(v.co)
        for f in bm_tmp.faces:
            try:
                nf = bm_out.faces.new([vert_map[v.index] for v in f.verts])
            except ValueError:
                continue
            nf.smooth = f.smooth
            nf.material_index = local_map.get(f.material_index, 0)
            if uv_tmp is not None:
                for l_src, l_dst in zip(f.loops, nf.loops):
                    l_dst[uv_out].uv = l_src[uv_tmp].uv
        bm_tmp.free()

    # Adjust origin
    if target_origin is not None:
        shift = -Vector(target_origin)
        bmesh.ops.transform(bm_out, matrix=Matrix.Translation(shift), verts=bm_out.verts)
    elif origin_mode in ("BOTTOM_CENTER", "CENTER") and len(bm_out.verts) > 0:
        xs = [v.co.x for v in bm_out.verts]
        ys = [v.co.y for v in bm_out.verts]
        zs = [v.co.z for v in bm_out.verts]
        cx = 0.5 * (min(xs) + max(xs))
        cy = 0.5 * (min(ys) + max(ys))
        cz = min(zs) if origin_mode == "BOTTOM_CENTER" else 0.5 * (min(zs) + max(zs))
        bmesh.ops.transform(bm_out, matrix=Matrix.Translation((-cx, -cy, -cz)), verts=bm_out.verts)

    new_mesh = bpy.data.meshes.new(name)
    bm_out.to_mesh(new_mesh)
    bm_out.free()
    for m in mat_list:
        new_mesh.materials.append(m)
    new_mesh.update()

    # Delete source objects cleanly
    for o in valid:
        old_data = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        if old_data is not None and old_data.users == 0:
            bpy.data.meshes.remove(old_data)

    out_obj = bpy.data.objects.new(name, new_mesh)
    col.objects.link(out_obj)
    return out_obj


def set_origin_bottom_center(obj: bpy.types.Object) -> None:
    """Shift object's mesh vertices so bounding box bottom-center lies at (0, 0, 0)."""
    if obj.type != "MESH" or len(obj.data.vertices) == 0:
        return
    coords = [v.co for v in obj.data.vertices]
    cx = 0.5 * (min(c.x for c in coords) + max(c.x for c in coords))
    cy = 0.5 * (min(c.y for c in coords) + max(c.y for c in coords))
    min_z = min(c.z for c in coords)
    shift = Matrix.Translation((-cx, -cy, -min_z))
    obj.data.transform(shift)
    obj.data.update()


def world_bbox(obj: bpy.types.Object) -> Tuple[Vector, Vector]:
    """Return (min_vec, max_vec) across obj and its mesh descendants."""
    objs = [obj] + [c for c in obj.children_recursive if c.type == "MESH"]
    pts: List[Vector] = []
    for o in objs:
        if o.type == "MESH":
            for corner in o.bound_box:
                pts.append(o.matrix_world @ Vector(corner))
    if not pts:
        return Vector((0, 0, 0)), Vector((0, 0, 0))
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def export_asset_fbx(
    root_obj: bpy.types.Object,
    output_dir: str = FBX_EXPORT_DIR,
    asset_name: Optional[str] = None,
) -> str:
    """Export a single asset (and any children, e.g. ChaiLiquid) as a Unity-ready FBX."""
    os.makedirs(output_dir, exist_ok=True)
    export_name = asset_name or root_obj.name
    filepath = os.path.join(output_dir, f"{export_name}.fbx")

    # Select only root_obj + descendants
    for o in bpy.data.objects:
        o.select_set(False)
    root_obj.select_set(True)
    for c in root_obj.children_recursive:
        c.select_set(True)
    bpy.context.view_layer.objects.active = root_obj

    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        object_types={"MESH", "EMPTY"},
        use_mesh_modifiers=True,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False,
        mesh_smooth_type="FACE",
        path_mode="AUTO",
    )
    return filepath
