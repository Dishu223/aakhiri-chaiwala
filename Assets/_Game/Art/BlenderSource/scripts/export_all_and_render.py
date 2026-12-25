"""
export_all_and_render.py
------------------------
Master Blender 4.x/5.x runner script for ChaiThelaPrototype.

Actions:
  1. Clears ONLY generated collections (NEVER calls read_factory_settings()).
  2. Generates all assets into organized collections at (0,0,0).
  3. Exports every individual asset FBX (preserving child meshes like ChaiLiquid)
     to Assets/_Game/Resources/BlenderModels/.
  4. Stages 4 clean lit "Chai Dusk" studio lineup previews inside Studio_Preview
     (using linked duplicates so exported originals stay untouched at (0,0,0)).
  5. Renders 4 PNG previews into:
       C:/Users/divya/.gemini/antigravity/brain/0555695d-3b7c-4acf-ae87-029bacdb29d8/previews/
  6. Saves ChaiPrototypeAssets.blend into Assets/_Game/Art/BlenderSource/.

Run inside Blender Scripting tab or Blender Lab MCP (do NOT call read_factory_settings()).
"""

from __future__ import annotations

import importlib
import math
import os
import sys
from typing import Dict, List, Sequence, Tuple

import bpy
from mathutils import Vector

_DEFAULT_SCRIPT_DIR = (
    "C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/"
    "Assets/_Game/Art/BlenderSource/scripts"
)
SCRIPT_DIR = (
    os.path.dirname(os.path.abspath(__file__))
    if "__file__" in globals()
    else _DEFAULT_SCRIPT_DIR
)
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import asset_scale_spec
import gen_thele
import gen_furniture_and_lights
import gen_utensils_and_food
import gen_characters_and_clothes

importlib.reload(asset_scale_spec)
importlib.reload(gen_thele)
importlib.reload(gen_furniture_and_lights)
importlib.reload(gen_utensils_and_food)
importlib.reload(gen_characters_and_clothes)

from asset_scale_spec import (
    BLEND_FILE_PATH,
    BLENDER_SOURCE_DIR,
    FBX_EXPORT_DIR,
    PREVIEW_DIR,
    build_palette_materials,
    clear_collection_objects,
    clear_generated_collections,
    export_asset_fbx,
    get_or_create_collection,
    hex_to_rgba,
    make_beveled_box,
    make_cylinder,
)


def _select_render_engine(scene: bpy.types.Scene) -> str:
    """Pick a valid Blender 4.x/5.x render engine safely."""
    prop = bpy.types.RenderSettings.bl_rna.properties.get("engine")
    available = {item.identifier for item in prop.enum_items} if prop else set()
    for candidate in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
        if candidate in available:
            scene.render.engine = candidate
            break
    if scene.render.engine == "CYCLES":
        scene.cycles.device = "CPU"
        scene.cycles.samples = 32
        scene.cycles.use_denoising = False
    elif scene.render.engine in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        if hasattr(scene.eevee, "taa_render_samples"):
            scene.eevee.taa_render_samples = 32
    return scene.render.engine


def _setup_world_chai_dusk(scene: bpy.types.Scene) -> None:
    world = bpy.data.worlds.get("ChaiDuskStudio") or bpy.data.worlds.new("ChaiDuskStudio")
    scene.world = world
    world.use_nodes = True
    nt = world.node_tree
    bg = nt.nodes.get("Background")
    if bg is not None:
        bg.inputs["Color"].default_value = hex_to_rgba("#3B3E54", 1.0)
        bg.inputs["Strength"].default_value = 0.85


def _add_area_light(
    name: str,
    loc: Sequence[float],
    target: Sequence[float],
    energy: float,
    color_hex: str,
    size: float,
    col: bpy.types.Collection,
) -> bpy.types.Object:
    ldata = bpy.data.lights.new(name=name, type="AREA")
    ldata.energy = energy
    ldata.color = hex_to_rgba(color_hex)[:3]
    ldata.size = size
    lobj = bpy.data.objects.new(name, ldata)
    lobj.location = Vector(loc)
    direction = Vector(target) - lobj.location
    lobj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    col.objects.link(lobj)
    return lobj


def _make_studio_stage(
    col: bpy.types.Collection,
    mats: Dict[str, bpy.types.Material],
    center: Sequence[float],
    cam_loc: Sequence[float],
    cam_target: Sequence[float],
    floor_size: float = 16.0,
    lens: float = 42.0,
) -> bpy.types.Object:
    cx, cy, cz = center
    # Soft matte studio plinth floor
    make_beveled_box(
        "StudioFloor", (floor_size, floor_size, 0.08), mats["RoadAsphalt"], col,
        loc=(cx, cy, cz - 0.04), bevel=0.01,
    )
    # Warm key, cool shadow-indigo fill, golden dusk rim
    _add_area_light(
        "KeyLight", (cx - 4.2, cy - 5.2, cz + 4.8), cam_target, 950.0, "#FFE2B8", 3.6, col
    )
    _add_area_light(
        "FillLight", (cx + 4.8, cy - 3.6, cz + 2.8), cam_target, 320.0, "#9EB4E0", 4.4, col
    )
    _add_area_light(
        "RimLight", (cx + 1.5, cy + 5.2, cz + 4.2), cam_target, 680.0, "#FFBC5C", 2.8, col
    )

    cdata = bpy.data.cameras.new("PreviewCamera")
    cdata.lens = lens
    cdata.clip_start = 0.05
    cdata.clip_end = 100.0
    cobj = bpy.data.objects.new("PreviewCamera", cdata)
    cobj.location = Vector(cam_loc)
    direction = Vector(cam_target) - cobj.location
    cobj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    col.objects.link(cobj)
    return cobj


def _dup_to_stage(
    src_obj: bpy.types.Object,
    col: bpy.types.Collection,
    loc: Sequence[float],
    rot_z: float = 0.0,
    scale: float = 1.0,
) -> bpy.types.Object:
    """Create a lightweight linked duplicate (including children) for studio lineup staging."""
    dup = bpy.data.objects.new(f"Prev_{src_obj.name}", src_obj.data)
    dup.location = Vector(loc)
    dup.rotation_euler = (0.0, 0.0, rot_z)
    dup.scale = (scale, scale, scale)
    col.objects.link(dup)
    for child in src_obj.children:
        cdup = bpy.data.objects.new(f"Prev_{child.name}", child.data)
        cdup.parent = dup
        cdup.location = child.location.copy()
        cdup.rotation_euler = child.rotation_euler.copy()
        cdup.scale = child.scale.copy()
        col.objects.link(cdup)
    return dup


def _set_collection_render_hide(name: str, hidden: bool) -> None:
    col = bpy.data.collections.get(name)
    if col is not None:
        col.hide_render = hidden
        col.hide_viewport = hidden


def _render_scene(scene: bpy.types.Scene, cam: bpy.types.Object, filename: str, res: Tuple[int, int] = (1280, 720)) -> str:
    os.makedirs(PREVIEW_DIR, exist_ok=True)
    out_path = os.path.join(PREVIEW_DIR, filename)
    scene.camera = cam
    scene.render.resolution_x = res[0]
    scene.render.resolution_y = res[1]
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = out_path
    try:
        bpy.ops.render.render(write_still=True)
    except Exception as exc:
        # Headless fallback to CYCLES CPU if EEVEE lacks GL context
        print(f"[export_all_and_render] Primary render failed ({exc}); retrying with CYCLES CPU...")
        scene.render.engine = "CYCLES"
        scene.cycles.device = "CPU"
        scene.cycles.samples = 24
        scene.cycles.use_denoising = False
        bpy.ops.render.render(write_still=True)
    return out_path


def render_previews(assets: Dict[str, bpy.types.Object], mats: Dict[str, bpy.types.Material]) -> List[str]:
    scene = bpy.context.scene
    _select_render_engine(scene)
    _setup_world_chai_dusk(scene)

    asset_collections = ("Thele", "Cosmetics", "Furniture_Lights", "Utensils_Food", "Characters_Clothes")
    for cname in asset_collections:
        _set_collection_render_hide(cname, True)

    preview_col = get_or_create_collection("Studio_Preview")
    preview_col.hide_render = False
    preview_col.hide_viewport = False
    rendered: List[str] = []

    # 1. Thele & Cosmetics (dressed Thela_Small + Thela_Big!)
    clear_collection_objects("Studio_Preview")
    cam = _make_studio_stage(
        preview_col, mats, center=(0.0, 0.0, 0.0),
        cam_loc=(0.2, -6.2, 2.35), cam_target=(0.1, 0.0, 1.12), floor_size=14.0, lens=38.0,
    )
    _dup_to_stage(assets["Thela_Small"], preview_col, (-1.65, 0.0, 0.0), rot_z=math.radians(18.0))
    for cname in (
        "Cosmetic_Awning_Striped",
        "Cosmetic_Lights_WarmBulbs",
        "Cosmetic_Lights_DiwaliJhalar",
        "Cosmetic_Garland_Marigold",
        "Cosmetic_Signboard",
        "Cosmetic_GlassShowcase",
        "Cosmetic_BrassBell_Radio",
    ):
        _dup_to_stage(assets[cname], preview_col, (-1.65, 0.0, 0.0), rot_z=math.radians(18.0))
    _dup_to_stage(assets["Thela_Big"], preview_col, (1.55, 0.15, 0.0), rot_z=math.radians(-16.0))
    rendered.append(_render_scene(scene, cam, "preview_thele_cosmetics.png"))

    # 2. Furniture, Lamps & Props
    clear_collection_objects("Studio_Preview")
    cam = _make_studio_stage(
        preview_col, mats, center=(0.0, 0.0, 0.0),
        cam_loc=(0.0, -4.4, 1.55), cam_target=(0.0, 0.0, 0.42), floor_size=10.0, lens=40.0,
    )
    _dup_to_stage(assets["Furn_CharpaiBench"], preview_col, (-1.25, 0.35, 0.0), rot_z=math.radians(12.0))
    _dup_to_stage(assets["Furn_TeaTable"], preview_col, (0.25, 0.30, 0.0))
    _dup_to_stage(assets["Furn_FoldingChair"], preview_col, (1.15, 0.28, 0.0), rot_z=math.radians(-28.0))
    _dup_to_stage(assets["Furn_PlasticStool"], preview_col, (0.28, -0.45, 0.0))
    _dup_to_stage(assets["Prop_Dustbin"], preview_col, (1.72, 0.05, 0.0))
    _dup_to_stage(assets["Prop_Chatai_Mat"], preview_col, (-1.05, -0.78, 0.0), scale=0.72)
    # Lamps & Smartphone neatly perched on TeaTable top (z = 0.58)
    _dup_to_stage(assets["Lamp_BrassLantern"], preview_col, (0.04, 0.30, 0.58))
    _dup_to_stage(assets["Lamp_Hurricane"], preview_col, (0.36, 0.30, 0.58))
    _dup_to_stage(assets["Lamp_ClayDiya"], preview_col, (0.22, 0.14, 0.58))
    _dup_to_stage(assets["Prop_Smartphone"], preview_col, (0.48, 0.12, 0.58), rot_z=math.radians(-20.0))
    rendered.append(_render_scene(scene, cam, "preview_furniture_lights.png"))

    # 3. Utensils, Vessels, Dabbe, Food & Tools (compact multi-row display!)
    clear_collection_objects("Studio_Preview")
    cam = _make_studio_stage(
        preview_col, mats, center=(0.0, 0.0, 0.0),
        cam_loc=(0.0, -2.55, 1.18), cam_target=(0.0, 0.05, 0.18), floor_size=8.0, lens=44.0,
    )
    row_back = [
        ("Prop_GasCylinder", -1.10),
        ("Prop_Stove_Gas", -0.64),
        ("Prop_ChaiPatila", -0.20),
        ("Prop_Kettle_Aluminum", 0.18),
        ("Prop_MilkJug", 0.50),
        ("Prop_WaterJug", 0.78),
        ("Tool_Jhaadu_Broom", 1.10),
    ]
    for name, x in row_back:
        _dup_to_stage(assets[name], preview_col, (x, 0.52, 0.0))

    row_mid = [
        ("Dabba_ChaiPatti", -0.92),
        ("Dabba_Sugar", -0.70),
        ("Dabba_Adrak", -0.48),
        ("Dabba_Elaichi", -0.26),
        ("Dabba_KaliMirch", -0.04),
        ("Prop_MortarPestle", 0.20),
        ("Prop_ChutneyBottle_Green", 0.42),
        ("Prop_ChutneyBottle_Tamarind", 0.58),
        ("Tool_WaterPipe", 0.90),
    ]
    for name, x in row_mid:
        _dup_to_stage(assets[name], preview_col, (x, 0.08, 0.0))

    row_front = [
        ("Cup_Kulhad", -0.92),
        ("Cup_CuttingGlass", -0.78),
        ("Cup_Paper", -0.64),
        ("Cup_SteelTumbler", -0.50),
        ("Prop_Saucer", -0.32),
        ("Prop_SamosaPlate", -0.04),
        ("Prop_BreadPakoda", 0.24),
        ("Prop_BunMaska", 0.50),
        ("Prop_PohaBowl", 0.76),
    ]
    for name, x in row_front:
        _dup_to_stage(assets[name], preview_col, (x, -0.38, 0.0))

    # Utensil quartet neatly displayed at front edge
    for name, x in (
        ("Prop_Spoon_Tea", -0.42),
        ("Prop_Ladle_Chai", -0.18),
        ("Prop_Strainer_Channi", 0.08),
        ("Prop_Tongs_Chimta", 0.34),
    ):
        _dup_to_stage(assets[name], preview_col, (x, -0.72, 0.0), rot_z=math.radians(90.0))

    rendered.append(_render_scene(scene, cam, "preview_utensils_food.png"))

    # 4. Characters & Modular Clothes
    clear_collection_objects("Studio_Preview")
    cam = _make_studio_stage(
        preview_col, mats, center=(0.0, 0.0, 0.0),
        cam_loc=(0.0, -4.6, 1.55), cam_target=(0.0, 0.0, 0.92), floor_size=12.0, lens=40.0,
    )
    _dup_to_stage(assets["Char_Vendor"], preview_col, (-1.65, 0.0, 0.0), rot_z=math.radians(14.0))
    # Dressed vendor showcase right next to base Char_Vendor
    _dup_to_stage(assets["Char_Vendor"], preview_col, (-0.75, 0.0, 0.0), rot_z=math.radians(8.0))
    for cname in ("Cloth_Gamchha", "Cloth_Apron", "Cloth_NehruJacket", "Cloth_GandhiTopi", "Cloth_Wristwatch", "Cloth_Satchel"):
        _dup_to_stage(assets[cname], preview_col, (-0.75, 0.0, 0.0), rot_z=math.radians(8.0))
    _dup_to_stage(assets["NPC_Commuter"], preview_col, (0.20, 0.0, 0.0), rot_z=math.radians(-6.0))
    _dup_to_stage(assets["NPC_Aunty"], preview_col, (1.05, 0.0, 0.0), rot_z=math.radians(-12.0))
    _dup_to_stage(assets["NPC_Student"], preview_col, (1.88, 0.0, 0.0), rot_z=math.radians(-18.0))
    # Standalone FlatCap preview perched neatly on a low plinth
    make_cylinder("CapPlinth", 0.16, 0.18, 0.72, mats["AgedTeak"], preview_col, loc=(0.0, -0.78, 0.36), bevel=0.01)
    _dup_to_stage(assets["Cloth_FlatCap"], preview_col, (0.0, -0.78, -0.94))

    rendered.append(_render_scene(scene, cam, "preview_characters_clothes.png"))

    # Restore original asset collections visible in viewport and tidy preview collection
    clear_collection_objects("Studio_Preview")
    for cname in asset_collections:
        _set_collection_render_hide(cname, False)

    return rendered


def main() -> Dict[str, object]:
    print("=== ChaiThela Blender Procedural Asset Pipeline Starting ===")
    clear_generated_collections()
    mats = build_palette_materials()

    assets: Dict[str, bpy.types.Object] = {}
    assets.update(gen_thele.generate_all(mats))
    assets.update(gen_furniture_and_lights.generate_all(mats))
    assets.update(gen_utensils_and_food.generate_all(mats))
    assets.update(gen_characters_and_clothes.generate_all(mats))

    print(f"Generated {len(assets)} assets across organized collections.")

    # Export every individual FBX cleanly from origin (0,0,0)
    os.makedirs(FBX_EXPORT_DIR, exist_ok=True)
    exported_files: List[str] = []
    for name, obj in assets.items():
        path = export_asset_fbx(obj, FBX_EXPORT_DIR, asset_name=name)
        exported_files.append(path)
    print(f"Exported {len(exported_files)} FBXs to {FBX_EXPORT_DIR}")

    # Render 4 studio PNG previews
    rendered_files = render_previews(assets, mats)
    print(f"Rendered {len(rendered_files)} preview PNGs to {PREVIEW_DIR}")

    # Save master .blend file
    os.makedirs(BLENDER_SOURCE_DIR, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_FILE_PATH)
    print(f"Saved master blend file: {BLEND_FILE_PATH}")

    return {
        "asset_count": len(assets),
        "fbx_files": exported_files,
        "previews": rendered_files,
        "blend_file": BLEND_FILE_PATH,
    }


if __name__ == "__main__":
    main()
