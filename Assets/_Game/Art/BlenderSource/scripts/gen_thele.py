"""
gen_thele.py
------------
Generates:
  - Thela_Small (1.92m W x 0.98m CounterH x 0.92m D, wheel r=0.25m, canopy h=2.24m)
  - Thela_Big   (2.85m W x 1.02m CounterH x 1.12m D, wheel r=0.28m, canopy h=2.42m)
  - 7 modular cosmetics anchored to Thela_Small origin (0, 0, 0):
      Cosmetic_Awning_Striped
      Cosmetic_Lights_WarmBulbs
      Cosmetic_Lights_DiwaliJhalar
      Cosmetic_Garland_Marigold   (includes hanging nimbu-mirchi charm!)
      Cosmetic_Signboard
      Cosmetic_GlassShowcase
      Cosmetic_BrassBell_Radio

All parts use Chai Dusk palette, beveled/lathe smooth stylized mid-poly geometry,
and zero context-dependent Blender operators.
"""

from __future__ import annotations

import math
from typing import Dict, List

import bpy
from mathutils import Vector

from asset_scale_spec import (
    AssetScaleSpec,
    THELA_SMALL_CANOPY_Z,
    THELA_SMALL_COUNTER_Z,
    THELA_SMALL_POST_X,
    THELA_SMALL_POST_Y,
    build_palette_materials,
    get_or_create_collection,
    join_objects_into_mesh,
    make_beveled_box,
    make_cylinder,
    make_lathe,
    make_plank_panel,
    make_rivet_row,
    make_sphere_uv,
    make_torus,
    make_tube_along_points,
    sample_bezier_quad,
    sample_catenary,
)


def _build_cart_wheel(
    prefix: str,
    radius: float,
    tire_thick: float,
    loc: tuple,
    spokes: int,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> List[bpy.types.Object]:
    """Build a detailed spoked wooden/iron cart wheel whose axle lies along X."""
    parts: List[bpy.types.Object] = []
    wx, wy, wz = loc
    rot_y90 = (0.0, math.pi * 0.5, 0.0)

    # Outer rubber tread ring
    tire_major = radius - tire_thick * 0.5
    parts.append(
        make_torus(
            f"{prefix}_Tire",
            major_radius=tire_major,
            minor_radius=tire_thick * 0.5,
            mat=mats["RubberDark"],
            col=col,
            major_segments=32,
            minor_segments=12,
            loc=(wx, wy, wz),
            rot=rot_y90,
        )
    )
    # Steel rim hoop slightly inside tire
    rim_r = radius - tire_thick * 1.05
    parts.append(
        make_torus(
            f"{prefix}_Rim",
            major_radius=rim_r,
            minor_radius=tire_thick * 0.34,
            mat=mats["IronDark"],
            col=col,
            major_segments=28,
            minor_segments=10,
            loc=(wx, wy, wz),
            rot=rot_y90,
        )
    )
    # Center wooden hub + brass outer cap
    hub_len = 0.075
    parts.append(
        make_cylinder(
            f"{prefix}_Hub",
            radius_bottom=0.052,
            radius_top=0.048,
            height=hub_len,
            mat=mats["AgedTeak"],
            col=col,
            segments=18,
            loc=(wx, wy, wz),
            rot=rot_y90,
            bevel=0.006,
        )
    )
    out_sign = 1.0 if wx >= 0 else -1.0
    parts.append(
        make_cylinder(
            f"{prefix}_HubCap",
            radius_bottom=0.028,
            radius_top=0.022,
            height=0.024,
            mat=mats["Brass"],
            col=col,
            segments=16,
            loc=(wx + out_sign * (hub_len * 0.5 + 0.008), wy, wz),
            rot=rot_y90,
            bevel=0.004,
        )
    )
    # Small lug bolts around hub cap
    for i in range(4):
        ang = math.tau * i / 4.0
        by = wy + 0.036 * math.cos(ang)
        bz = wz + 0.036 * math.sin(ang)
        parts.append(
            make_sphere_uv(
                f"{prefix}_Bolt{i}",
                radius=0.0065,
                mat=mats["SteelDark"],
                col=col,
                u_segments=8,
                v_segments=6,
                loc=(wx + out_sign * (hub_len * 0.5 + 0.001), by, bz),
            )
        )
    # Tapered wooden spokes
    spoke_len = rim_r - 0.032
    for i in range(spokes):
        ang = math.tau * i / spokes
        cy = wy + (0.032 + spoke_len * 0.5) * math.cos(ang)
        cz = wz + (0.032 + spoke_len * 0.5) * math.sin(ang)
        parts.append(
            make_cylinder(
                f"{prefix}_Spoke{i:02d}",
                radius_bottom=0.014,
                radius_top=0.011,
                height=spoke_len,
                mat=mats["DarkWood"],
                col=col,
                segments=10,
                loc=(wx, cy, cz),
                rot=(ang - math.pi * 0.5, 0.0, 0.0),
            )
        )
    return parts


def _build_mudguard(
    prefix: str,
    wheel_loc: tuple,
    radius: float,
    width: float,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> List[bpy.types.Object]:
    """Curved iron splash fender arching over top half of a wheel."""
    wx, wy, wz = wheel_loc
    r_fend = radius + 0.038
    arc_pts = []
    steps = 12
    for i in range(steps + 1):
        ang = math.radians(32.0) + (math.radians(116.0) * i / steps)
        arc_pts.append((wx, wy + r_fend * math.cos(ang), wz + r_fend * math.sin(ang)))
    parts: List[bpy.types.Object] = []
    # Build arched strip with parallel slightly widened curved bars (clean stylized look)
    for offset in (-width * 0.34, 0.0, width * 0.34):
        pts = [(p[0] + offset, p[1], p[2]) for p in arc_pts]
        parts.append(
            make_tube_along_points(
                f"{prefix}_Arch{offset:+.2f}",
                pts,
                radius=0.012,
                mat=mats["IronDark"],
                col=col,
                radial_segments=8,
            )
        )
    # Mounting brackets inward to chassis
    in_sign = -1.0 if wx >= 0 else 1.0
    for ang_deg in (45.0, 135.0):
        ang = math.radians(ang_deg)
        p0 = (wx, wy + r_fend * math.cos(ang), wz + r_fend * math.sin(ang))
        p1 = (wx + in_sign * 0.085, p0[1], p0[2] + 0.02)
        parts.append(
            make_tube_along_points(
                f"{prefix}_Brk{int(ang_deg)}",
                [p0, p1],
                radius=0.008,
                mat=mats["SteelDark"],
                col=col,
                radial_segments=8,
            )
        )
    return parts


def _build_corner_gusset(
    name: str,
    loc: tuple,
    sx: float,
    sy: float,
    sz: float,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Small L-angle riveted corner gusset plate for industrial craft."""
    return make_beveled_box(
        name,
        (sx, sy, sz),
        mats["SteelDark"],
        col,
        loc=loc,
        bevel=0.004,
        segments=2,
    )


def _build_drawer(
    prefix: str,
    center: tuple,
    size: tuple,
    pull_out_y: float,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> List[bpy.types.Object]:
    """Sliding wooden drawer with interior dividers and curved brass cup-pull."""
    cx, cy, cz = center
    dw, dd, dh = size
    cy = cy + pull_out_y  # pulled slightly toward vendor (+Y)
    wall = 0.016
    parts: List[bpy.types.Object] = []

    # Bottom slab
    parts.append(
        make_beveled_box(
            f"{prefix}_Bottom", (dw - wall, dd - wall, 0.014), mats["DarkWood"], col,
            loc=(cx, cy, cz - dh * 0.5 + 0.007), bevel=0.002,
        )
    )
    # Left & right walls
    for s in (-1, 1):
        parts.append(
            make_beveled_box(
                f"{prefix}_Side{s:+d}", (wall, dd, dh), mats["AgedTeak"], col,
                loc=(cx + s * (dw * 0.5 - wall * 0.5), cy, cz), bevel=0.003,
            )
        )
    # Inner face (-Y) & outer drawer front (+Y)
    parts.append(
        make_beveled_box(
            f"{prefix}_Back", (dw, wall, dh), mats["AgedTeak"], col,
            loc=(cx, cy - dd * 0.5 + wall * 0.5, cz), bevel=0.003,
        )
    )
    parts.append(
        make_beveled_box(
            f"{prefix}_Front", (dw + 0.018, 0.024, dh + 0.014), mats["WallOchre"], col,
            loc=(cx, cy + dd * 0.5, cz), bevel=0.005,
        )
    )
    # Interior spice divider cross
    parts.append(
        make_beveled_box(
            f"{prefix}_DivX", (wall * 0.65, dd - wall * 2.2, dh * 0.72), mats["DarkWood"], col,
            loc=(cx, cy, cz - dh * 0.06), bevel=0.002,
        )
    )
    parts.append(
        make_beveled_box(
            f"{prefix}_DivY", (dw - wall * 2.2, wall * 0.65, dh * 0.72), mats["DarkWood"], col,
            loc=(cx, cy, cz - dh * 0.06), bevel=0.002,
        )
    )
    # Brass cup-pull handle on +Y drawer front
    pull_pts = sample_bezier_quad(
        (cx - 0.045, cy + dd * 0.5 + 0.012, cz),
        (cx, cy + dd * 0.5 + 0.048, cz),
        (cx + 0.045, cy + dd * 0.5 + 0.012, cz),
        steps=10,
    )
    parts.append(
        make_tube_along_points(
            f"{prefix}_Pull", pull_pts, radius=0.0085, mat=mats["Brass"], col=col, radial_segments=10,
        )
    )
    parts.append(
        make_beveled_box(
            f"{prefix}_Escutcheon", (0.115, 0.008, 0.042), mats["Brass"], col,
            loc=(cx, cy + dd * 0.5 + 0.013, cz), bevel=0.002,
        )
    )
    return parts


def _build_galla_box(
    prefix: str,
    center: tuple,
    size: tuple,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> List[bpy.types.Object]:
    """Locked cash galla box with beveled lid, hasp plate, keyhole & brass pull."""
    cx, cy, cz = center
    gw, gd, gh = size
    parts: List[bpy.types.Object] = []
    # Main heavy teak body
    parts.append(
        make_beveled_box(
            f"{prefix}_Body", (gw, gd, gh), mats["DarkWood"], col, loc=(cx, cy, cz), bevel=0.006,
        )
    )
    # Brass corner reinforcement bands
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(
                make_beveled_box(
                    f"{prefix}_Band_{sx:+d}_{sy:+d}", (0.022, 0.022, gh + 0.004), mats["Brass"], col,
                    loc=(cx + sx * (gw * 0.5 - 0.008), cy + sy * (gd * 0.5 - 0.008), cz), bevel=0.003,
                )
            )
    # Top brass-trimmed slotted face / front lock plate facing +Y
    parts.append(
        make_beveled_box(
            f"{prefix}_TrimPlate", (0.088, 0.010, 0.095), mats["Brass"], col,
            loc=(cx, cy + gd * 0.5 + 0.004, cz + 0.008), bevel=0.003,
        )
    )
    # Keyhole cylinder + padlock body hanging from hasp
    parts.append(
        make_cylinder(
            f"{prefix}_Keyhole", 0.009, 0.009, 0.012, mats["RubberDark"], col,
            segments=12, loc=(cx, cy + gd * 0.5 + 0.009, cz + 0.022), rot=(math.pi * 0.5, 0.0, 0.0),
        )
    )
    parts.append(
        make_beveled_box(
            f"{prefix}_Padlock", (0.036, 0.018, 0.042), mats["FoilGold"], col,
            loc=(cx, cy + gd * 0.5 + 0.022, cz - 0.024), bevel=0.005,
        )
    )
    shackle = sample_bezier_quad(
        (cx - 0.011, cy + gd * 0.5 + 0.020, cz - 0.004),
        (cx, cy + gd * 0.5 + 0.020, cz + 0.022),
        (cx + 0.011, cy + gd * 0.5 + 0.020, cz - 0.004),
        steps=10,
    )
    parts.append(
        make_tube_along_points(f"{prefix}_Shackle", shackle, 0.0045, mats["Steel"], col, radial_segments=8)
    )
    # Brass pull knob
    parts.append(
        make_sphere_uv(
            f"{prefix}_Knob", 0.016, mats["Brass"], col,
            loc=(cx + gw * 0.28, cy + gd * 0.5 + 0.022, cz + 0.006),
        )
    )
    # Coin slot on top beveled face
    parts.append(
        make_beveled_box(
            f"{prefix}_CoinSlot", (0.056, 0.012, 0.008), mats["RubberDark"], col,
            loc=(cx, cy + gd * 0.1, cz + gh * 0.5 + 0.002), bevel=0.002,
        )
    )
    return parts


def _build_push_handle(
    prefix: str,
    side_x: float,
    y_back: float,
    z_mount: float,
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> List[bpy.types.Object]:
    """Curved tubular push handle extending from cart rear with ribbed rubber grip."""
    parts: List[bpy.types.Object] = []
    out_y = y_back + 0.36
    arm_pts = sample_bezier_quad(
        (side_x, y_back - 0.03, z_mount),
        (side_x, y_back + 0.16, z_mount + 0.02),
        (side_x, out_y, z_mount + 0.08),
        steps=10,
    )
    parts.append(
        make_tube_along_points(f"{prefix}_Bar", arm_pts, 0.016, mats["IronDark"], col, radial_segments=12)
    )
    # Ribbed rubber grip sleeve at end
    grip_start = arm_pts[-4]
    grip_end = arm_pts[-1]
    grip_pts = [grip_start.lerp(grip_end, t / 6.0) for t in range(7)]
    parts.append(
        make_tube_along_points(f"{prefix}_Grip", grip_pts, 0.023, mats["RubberDark"], col, radial_segments=14)
    )
    parts.append(
        make_sphere_uv(f"{prefix}_EndCap", 0.023, mats["Brass"], col, loc=grip_end, scale=(1.0, 0.7, 1.0))
    )
    return parts


def build_thela_small(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    w, ch, d = AssetScaleSpec.THELA_SMALL_SIZE          # 1.92, 0.98, 0.92
    wr = AssetScaleSpec.THELA_WHEEL_RADIUS              # 0.25
    canopy_z = AssetScaleSpec.THELA_CANOPY_HEIGHT       # 2.24
    parts: List[bpy.types.Object] = []

    frame_bot = wr + 0.06                               # 0.31
    counter_thick = 0.045
    deck_z = ch - counter_thick                         # 0.935
    body_h = deck_z - frame_bot                         # 0.625
    body_cz = frame_bot + body_h * 0.5
    post_x = THELA_SMALL_POST_X
    post_y = THELA_SMALL_POST_Y

    # 1. Four spoked cart wheels + axles + mudguards (axles run along X so wheels frame ±X sides!)
    axle_ys = (-d * 0.28, d * 0.28)
    for idx, ay in enumerate(axle_ys):
        parts.append(
            make_cylinder(
                f"TS_Axle{idx}", 0.020, 0.020, w + 0.06, mats["IronDark"], col,
                segments=14, loc=(0.0, ay, wr), rot=(0.0, math.pi * 0.5, 0.0),
            )
        )
        for s in (-1, 1):
            wx = s * (w * 0.5 - 0.01)
            parts.extend(_build_cart_wheel(f"TS_W_{idx}_{s:+d}", wr, 0.048, (wx, ay, wr), 8, mats, col))
            parts.extend(_build_mudguard(f"TS_MG_{idx}_{s:+d}", (wx, ay, wr), wr, 0.095, mats, col))
            # Vertical axle hanger bracket connecting axle to chassis bottom
            parts.append(
                make_beveled_box(
                    f"TS_Hanger_{idx}_{s:+d}", (0.042, 0.042, frame_bot - wr + 0.03), mats["SteelDark"], col,
                    loc=(s * (w * 0.5 - 0.095), ay, (wr + frame_bot) * 0.5), bevel=0.004,
                )
            )

    # 2. Chassis angle-iron base frame
    chassis_w, chassis_d = w - 0.14, d - 0.08
    for sy in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TS_BaseRailY{sy:+d}", (chassis_w, 0.048, 0.048), mats["IronDark"], col,
                loc=(0.0, sy * (chassis_d * 0.5 - 0.024), frame_bot + 0.024), bevel=0.005,
            )
        )
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TS_BaseRailX{sx:+d}", (0.048, chassis_d, 0.048), mats["IronDark"], col,
                loc=(sx * (chassis_w * 0.5 - 0.024), 0.0, frame_bot + 0.024), bevel=0.005,
            )
        )

    # 3. Slatted plank side walls + decorative vermilion front apron
    parts.extend(
        make_plank_panel(
            "TS_FrontPlanks", chassis_w - 0.08, 0.028, body_h - 0.04, 5, 0.008,
            mats["AgedTeak"], col, loc=(0.0, -chassis_d * 0.5 + 0.026, body_cz),
        )
    )
    # Recessed vermilion decorative apron center plaque with cream border & brass rivets
    parts.append(
        make_beveled_box(
            "TS_ApronFrame", (chassis_w * 0.72, 0.024, body_h * 0.72), mats["WallCream"], col,
            loc=(0.0, -chassis_d * 0.5 + 0.004, body_cz + 0.01), bevel=0.006,
        )
    )
    parts.append(
        make_beveled_box(
            "TS_ApronPanel", (chassis_w * 0.65, 0.022, body_h * 0.58), mats["Vermilion"], col,
            loc=(0.0, -chassis_d * 0.5 - 0.004, body_cz + 0.01), bevel=0.006,
        )
    )
    parts.extend(
        make_rivet_row(
            "TS_ApronRivTop",
            (-chassis_w * 0.30, -chassis_d * 0.5 - 0.016, body_cz + body_h * 0.25),
            (chassis_w * 0.30, -chassis_d * 0.5 - 0.016, body_cz + body_h * 0.25),
            6, 0.009, (0.0, -1.0, 0.0), mats["Brass"], col,
        )
    )
    parts.extend(
        make_rivet_row(
            "TS_ApronRivBot",
            (-chassis_w * 0.30, -chassis_d * 0.5 - 0.016, body_cz - body_h * 0.23),
            (chassis_w * 0.30, -chassis_d * 0.5 - 0.016, body_cz - body_h * 0.23),
            6, 0.009, (0.0, -1.0, 0.0), mats["Brass"], col,
        )
    )

    for sx in (-1, 1):
        parts.extend(
            make_plank_panel(
                f"TS_SidePlanks{sx:+d}", 0.028, chassis_d - 0.08, body_h - 0.04, 5, 0.008,
                mats["AgedTeak"], col, loc=(sx * (chassis_w * 0.5 - 0.026), 0.0, body_cz),
            )
        )
        # Corner gussets
        parts.append(
            _build_corner_gusset(
                f"TS_GussetFront{sx:+d}", (sx * (chassis_w * 0.5 - 0.02), -chassis_d * 0.5 + 0.02, body_cz),
                0.056, 0.056, body_h, mats, col,
            )
        )
        parts.append(
            _build_corner_gusset(
                f"TS_GussetRear{sx:+d}", (sx * (chassis_w * 0.5 - 0.02), chassis_d * 0.5 - 0.02, body_cz),
                0.056, 0.056, body_h, mats, col,
            )
        )

    # 4. DETAILED INTERIOR COMPARTMENTS (open rear +Y side for vendor access!)
    # Under-counter lower storage shelf
    shelf_z = frame_bot + 0.075
    parts.append(
        make_beveled_box(
            "TS_StorageShelf", (chassis_w - 0.09, chassis_d - 0.09, 0.026), mats["AgedTeak"], col,
            loc=(0.0, 0.0, shelf_z), bevel=0.004,
        )
    )
    # Center vertical partition dividing left bottle rack & right drawer/galla bay
    parts.append(
        make_beveled_box(
            "TS_MidDivider", (0.026, chassis_d - 0.12, body_h - 0.08), mats["DarkWood"], col,
            loc=(0.08, -0.02, body_cz), bevel=0.003,
        )
    )
    # Upper interior shelf lip on left side
    parts.append(
        make_beveled_box(
            "TS_BottleRackFloor", (0.72, chassis_d - 0.16, 0.024), mats["AgedTeak"], col,
            loc=(-0.38, -0.02, shelf_z + 0.24), bevel=0.004,
        )
    )
    # Recessed bottle rack divider slats + front retainer rail
    for i in range(4):
        bx = -0.66 + i * 0.18
        parts.append(
            make_beveled_box(
                f"TS_BottleDiv{i}", (0.016, 0.26, 0.16), mats["DarkWood"], col,
                loc=(bx, -0.14, shelf_z + 0.33), bevel=0.003,
            )
        )
    parts.append(
        make_cylinder(
            "TS_BottleRail", 0.009, 0.009, 0.70, mats["Brass"], col,
            segments=12, loc=(-0.38, 0.22, shelf_z + 0.37), rot=(0.0, math.pi * 0.5, 0.0),
        )
    )

    # Sliding spice drawer (slightly ajar toward vendor!)
    parts.extend(
        _build_drawer(
            "TS_SpiceDrawer",
            center=(0.45, 0.05, deck_z - 0.115),
            size=(0.56, 0.58, 0.14),
            pull_out_y=0.14,
            mats=mats,
            col=col,
        )
    )

    # Locked cash galla box tucked under drawer bay
    parts.extend(
        _build_galla_box(
            "TS_CashGalla",
            center=(0.45, 0.14, shelf_z + 0.145),
            size=(0.34, 0.32, 0.23),
            mats=mats,
            col=col,
        )
    )

    # 5. Beveled Countertop slab + raised stainless protective edge lip
    parts.append(
        make_beveled_box(
            "TS_CounterTop", (w, d, counter_thick), mats["Steel"], col,
            loc=(0.0, 0.0, ch - counter_thick * 0.5), bevel=0.009, segments=3,
        )
    )
    parts.append(
        make_beveled_box(
            "TS_CounterSubFrame", (w - 0.06, d - 0.06, 0.032), mats["DarkWood"], col,
            loc=(0.0, 0.0, deck_z - 0.016), bevel=0.004,
        )
    )
    # Subtle raised front/side drip lips
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TS_LipX{sx:+d}", (0.018, d - 0.02, 0.020), mats["Brass"], col,
                loc=(sx * (w * 0.5 - 0.012), 0.0, ch + 0.008), bevel=0.004,
            )
        )
    parts.append(
        make_beveled_box(
            "TS_LipFront", (w - 0.02, 0.018, 0.020), mats["Brass"], col,
            loc=(0.0, -d * 0.5 + 0.012, ch + 0.008), bevel=0.004,
        )
    )

    # 6. Rear twin push handles (extending along +Y side? Keep them at +X & -X ends slightly behind center so vendor can stand!)
    # Actually placing push handles symmetrically at -X end (rear left) or +Y rear corners feels super iconic;
    # here placing them projecting rearward (+Y) at both ±X corners keeps front clean and silhouette balanced.
    for sx in (-1, 1):
        parts.extend(_build_push_handle(f"TS_Push{sx:+d}", sx * (w * 0.5 - 0.09), d * 0.5 - 0.04, ch - 0.14, mats, col))

    # 7. Four corner canopy posts + riveted collar bases + top perimeter frame rail
    post_h = canopy_z - ch
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx * post_x, sy * post_y
            parts.append(
                make_cylinder(
                    f"TS_Post_{sx:+d}_{sy:+d}", 0.020, 0.020, post_h, mats["IronDark"], col,
                    segments=14, loc=(px, py, ch + post_h * 0.5),
                )
            )
            parts.append(
                make_cylinder(
                    f"TS_Collar_{sx:+d}_{sy:+d}", 0.032, 0.028, 0.065, mats["Brass"], col,
                    segments=14, loc=(px, py, ch + 0.032), bevel=0.005,
                )
            )
            parts.append(
                make_sphere_uv(
                    f"TS_Finial_{sx:+d}_{sy:+d}", 0.026, mats["Brass"], col,
                    loc=(px, py, canopy_z + 0.012),
                )
            )
    # Canopy top rails
    for sy in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TS_TopRailX{sy:+d}", (post_x * 2.0 + 0.06, 0.036, 0.036), mats["IronDark"], col,
                loc=(0.0, sy * post_y, canopy_z - 0.018), bevel=0.005,
            )
        )
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TS_TopRailY{sx:+d}", (0.036, post_y * 2.0 + 0.06, 0.036), mats["IronDark"], col,
                loc=(sx * post_x, 0.0, canopy_z - 0.018), bevel=0.005,
            )
        )
    # Curved decorative corner brackets under canopy rails
    for sx in (-1, 1):
        for sy in (-1, 1):
            brk_pts = sample_bezier_quad(
                (sx * post_x, sy * post_y, canopy_z - 0.24),
                (sx * (post_x - 0.09), sy * post_y, canopy_z - 0.09),
                (sx * (post_x - 0.24), sy * post_y, canopy_z - 0.02),
                steps=8,
            )
            parts.append(
                make_tube_along_points(f"TS_Brk_{sx:+d}_{sy:+d}", brk_pts, 0.008, mats["Brass"], col, radial_segments=8)
            )

    return join_objects_into_mesh("Thela_Small", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_thela_big(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    w, ch, d = AssetScaleSpec.THELA_BIG_SIZE            # 2.85, 1.02, 1.12
    wr = AssetScaleSpec.THELA_BIG_WHEEL_RADIUS          # 0.28
    canopy_z = AssetScaleSpec.THELA_BIG_CANOPY_HEIGHT   # 2.42
    parts: List[bpy.types.Object] = []

    frame_bot = wr + 0.065                              # 0.345
    counter_thick = 0.052
    deck_z = ch - counter_thick                         # 0.968
    body_h = deck_z - frame_bot                         # 0.623
    body_cz = frame_bot + body_h * 0.5
    post_x = w * 0.5 - 0.055
    post_y = d * 0.5 - 0.055

    # 1. Heavy 10-spoke wheels, reinforced axles & mudguards
    axle_ys = (-d * 0.30, d * 0.30)
    for idx, ay in enumerate(axle_ys):
        parts.append(
            make_cylinder(
                f"TB_Axle{idx}", 0.024, 0.024, w + 0.08, mats["IronDark"], col,
                segments=16, loc=(0.0, ay, wr), rot=(0.0, math.pi * 0.5, 0.0),
            )
        )
        for s in (-1, 1):
            wx = s * (w * 0.5 - 0.01)
            parts.extend(_build_cart_wheel(f"TB_W_{idx}_{s:+d}", wr, 0.056, (wx, ay, wr), 10, mats, col))
            parts.extend(_build_mudguard(f"TB_MG_{idx}_{s:+d}", (wx, ay, wr), wr, 0.115, mats, col))
            parts.append(
                make_beveled_box(
                    f"TB_Hanger_{idx}_{s:+d}", (0.052, 0.052, frame_bot - wr + 0.04), mats["SteelDark"], col,
                    loc=(s * (w * 0.5 - 0.11), ay, (wr + frame_bot) * 0.5), bevel=0.005,
                )
            )

    # 2. Heavy chassis frame
    chassis_w, chassis_d = w - 0.16, d - 0.10
    for sy in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TB_BaseRailY{sy:+d}", (chassis_w, 0.056, 0.056), mats["IronDark"], col,
                loc=(0.0, sy * (chassis_d * 0.5 - 0.028), frame_bot + 0.028), bevel=0.006,
            )
        )
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TB_BaseRailX{sx:+d}", (0.056, chassis_d, 0.056), mats["IronDark"], col,
                loc=(sx * (chassis_w * 0.5 - 0.028), 0.0, frame_bot + 0.028), bevel=0.006,
            )
        )

    # 3. Plank walls + reinforced corner gussets + twin decorative front panels
    parts.extend(
        make_plank_panel(
            "TB_FrontPlanks", chassis_w - 0.10, 0.032, body_h - 0.04, 5, 0.009,
            mats["AgedTeak"], col, loc=(0.0, -chassis_d * 0.5 + 0.028, body_cz),
        )
    )
    for idx, px in enumerate((-chassis_w * 0.24, chassis_w * 0.24)):
        parts.append(
            make_beveled_box(
                f"TB_ApronFrame{idx}", (chassis_w * 0.40, 0.024, body_h * 0.72), mats["WallCream"], col,
                loc=(px, -chassis_d * 0.5 + 0.004, body_cz + 0.01), bevel=0.006,
            )
        )
        parts.append(
            make_beveled_box(
                f"TB_ApronPanel{idx}", (chassis_w * 0.34, 0.024, body_h * 0.58),
                mats["Vermilion"] if idx == 0 else mats["RoyalTeal"], col,
                loc=(px, -chassis_d * 0.5 - 0.005, body_cz + 0.01), bevel=0.006,
            )
        )
        parts.extend(
            make_rivet_row(
                f"TB_Riv{idx}",
                (px - chassis_w * 0.15, -chassis_d * 0.5 - 0.018, body_cz + body_h * 0.24),
                (px + chassis_w * 0.15, -chassis_d * 0.5 - 0.018, body_cz + body_h * 0.24),
                5, 0.009, (0.0, -1.0, 0.0), mats["Brass"], col,
            )
        )

    for sx in (-1, 1):
        parts.extend(
            make_plank_panel(
                f"TB_SidePlanks{sx:+d}", 0.032, chassis_d - 0.10, body_h - 0.04, 5, 0.009,
                mats["AgedTeak"], col, loc=(sx * (chassis_w * 0.5 - 0.028), 0.0, body_cz),
            )
        )
        for sy in (-1, 1):
            parts.append(
                _build_corner_gusset(
                    f"TB_Gusset_{sx:+d}_{sy:+d}",
                    (sx * (chassis_w * 0.5 - 0.022), sy * (chassis_d * 0.5 - 0.022), body_cz),
                    0.072, 0.072, body_h, mats, col,
                )
            )

    # 4. 3-TIER INTERIOR SPICE SHELVES + DOUBLE SLIDING DRAWERS + CASH GALLA
    shelf_bot_z = frame_bot + 0.08
    parts.append(
        make_beveled_box(
            "TB_BaseShelf", (chassis_w - 0.10, chassis_d - 0.10, 0.028), mats["AgedTeak"], col,
            loc=(0.0, 0.0, shelf_bot_z), bevel=0.004,
        )
    )
    # 2 interior bay dividers
    for dx in (-0.38, 0.42):
        parts.append(
            make_beveled_box(
                f"TB_Div_{dx:+.2f}", (0.028, chassis_d - 0.14, body_h - 0.08), mats["DarkWood"], col,
                loc=(dx, -0.02, body_cz), bevel=0.003,
            )
        )
    # 3-tier spice shelves inside left bay
    for tier in range(3):
        tz = shelf_bot_z + 0.12 + tier * 0.155
        parts.append(
            make_beveled_box(
                f"TB_SpiceShelf_{tier}", (0.86, 0.34, 0.022), mats["AgedTeak"], col,
                loc=(-0.84, -0.24, tz), bevel=0.003,
            )
        )
        parts.append(
            make_cylinder(
                f"TB_SpiceRail_{tier}", 0.007, 0.007, 0.84, mats["Brass"], col,
                segments=10, loc=(-0.84, -0.08, tz + 0.036), rot=(0.0, math.pi * 0.5, 0.0),
            )
        )
    # Double sliding drawers in center bay
    parts.extend(
        _build_drawer("TB_DrawerLeft", (-0.18, 0.08, deck_z - 0.12), (0.36, 0.64, 0.145), 0.16, mats, col)
    )
    parts.extend(
        _build_drawer("TB_DrawerRight", (0.22, 0.08, deck_z - 0.12), (0.36, 0.64, 0.145), 0.03, mats, col)
    )
    # Cash galla box in right bay
    parts.extend(
        _build_galla_box("TB_CashGalla", (0.86, 0.18, shelf_bot_z + 0.15), (0.38, 0.34, 0.25), mats, col)
    )

    # 5. Countertop + Dual-Burner Deck + Stainless Backsplash Guard
    parts.append(
        make_beveled_box(
            "TB_CounterTop", (w, d, counter_thick), mats["Steel"], col,
            loc=(0.0, 0.0, ch - counter_thick * 0.5), bevel=0.010, segments=3,
        )
    )
    # Recessed dual-burner deck on left-center of counter
    parts.append(
        make_beveled_box(
            "TB_BurnerDeck", (1.12, 0.58, 0.018), mats["IronDark"], col,
            loc=(-0.56, -0.06, ch + 0.006), bevel=0.005,
        )
    )
    for idx, bx in enumerate((-0.84, -0.28)):
        parts.append(
            make_torus(
                f"TB_BurnerRing{idx}", 0.13, 0.014, mats["Brass"], col,
                major_segments=24, minor_segments=10, loc=(bx, -0.06, ch + 0.018),
            )
        )
        parts.append(
            make_cylinder(
                f"TB_BurnerCore{idx}", 0.072, 0.065, 0.022, mats["SteelDark"], col,
                segments=18, loc=(bx, -0.06, ch + 0.020), bevel=0.003,
            )
        )
    # Shield backsplash along front edge of burner deck
    parts.append(
        make_beveled_box(
            "TB_SplashGuard", (1.12, 0.020, 0.16), mats["Steel"], col,
            loc=(-0.56, -0.34, ch + 0.085), bevel=0.004,
        )
    )

    # 6. Hinged Front Service Ledge (-Y side) with diagonal fold-out brackets
    ledge_z = ch - 0.14
    ledge_d = 0.24
    parts.append(
        make_beveled_box(
            "TB_ServiceLedge", (w * 0.86, ledge_d, 0.032), mats["AgedTeak"], col,
            loc=(0.0, -d * 0.5 - ledge_d * 0.5 + 0.02, ledge_z), bevel=0.006,
        )
    )
    for bx in (-w * 0.34, 0.0, w * 0.34):
        pts = [
            (bx, -d * 0.5 + 0.03, ledge_z - 0.22),
            (bx, -d * 0.5 - ledge_d + 0.06, ledge_z - 0.016),
        ]
        parts.append(
            make_tube_along_points(f"TB_LedgeBrace_{bx:+.2f}", pts, 0.011, mats["SteelDark"], col, radial_segments=8)
        )
        parts.append(
            make_cylinder(
                f"TB_Hinge_{bx:+.2f}", 0.014, 0.014, 0.12, mats["Brass"], col,
                segments=10, loc=(bx, -d * 0.5 + 0.01, ledge_z - 0.004), rot=(0.0, math.pi * 0.5, 0.0),
            )
        )

    # 7. Rear Push Handles
    for sx in (-1, 1):
        parts.extend(_build_push_handle(f"TB_Push{sx:+d}", sx * (w * 0.5 - 0.11), d * 0.5 - 0.04, ch - 0.16, mats, col))

    # 8. Canopy Corner Posts, Perimeter Rails & Cup-Hook Rail
    post_h = canopy_z - ch
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx * post_x, sy * post_y
            parts.append(
                make_cylinder(
                    f"TB_Post_{sx:+d}_{sy:+d}", 0.024, 0.024, post_h, mats["IronDark"], col,
                    segments=14, loc=(px, py, ch + post_h * 0.5),
                )
            )
            parts.append(
                make_cylinder(
                    f"TB_Collar_{sx:+d}_{sy:+d}", 0.038, 0.032, 0.075, mats["Brass"], col,
                    segments=14, loc=(px, py, ch + 0.036), bevel=0.005,
                )
            )
            parts.append(
                make_sphere_uv(f"TB_Finial_{sx:+d}_{sy:+d}", 0.030, mats["Brass"], col, loc=(px, py, canopy_z + 0.014))
            )
    for sy in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TB_TopRailX{sy:+d}", (post_x * 2.0 + 0.08, 0.042, 0.042), mats["IronDark"], col,
                loc=(0.0, sy * post_y, canopy_z - 0.021), bevel=0.006,
            )
        )
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"TB_TopRailY{sx:+d}", (0.042, post_y * 2.0 + 0.08, 0.042), mats["IronDark"], col,
                loc=(sx * post_x, 0.0, canopy_z - 0.021), bevel=0.006,
            )
        )
    # Cup-hook rail mounted under front canopy bar with 8 brass J-hooks
    rail_z = canopy_z - 0.14
    parts.append(
        make_cylinder(
            "TB_HookRail", 0.010, 0.010, 1.56, mats["Brass"], col,
            segments=12, loc=(0.24, -post_y + 0.04, rail_z), rot=(0.0, math.pi * 0.5, 0.0),
        )
    )
    for i in range(8):
        hx = -0.44 + i * 0.195
        hook_pts = sample_bezier_quad(
            (hx, -post_y + 0.04, rail_z),
            (hx, -post_y + 0.06, rail_z - 0.075),
            (hx, -post_y + 0.01, rail_z - 0.055),
            steps=8,
        )
        parts.append(
            make_tube_along_points(f"TB_Hook{i}", hook_pts, 0.0045, mats["Brass"], col, radial_segments=8)
        )

    return join_objects_into_mesh("Thela_Big", parts, col, target_origin=(0.0, 0.0, 0.0))


# ==============================================================================
# 7 MODULAR COSMETICS (all anchored to Thela_Small origin 0,0,0)
# ==============================================================================
def build_cosmetic_awning_striped(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Alternating vermilion & cream pitched canopy awning with scalloped overhang valances."""
    parts: List[bpy.types.Object] = []
    px, py = THELA_SMALL_POST_X, THELA_SMALL_POST_Y
    cz = THELA_SMALL_CANOPY_Z
    over_x, over_y = px + 0.16, py + 0.22
    ridge_z = cz + 0.28
    eave_z = cz + 0.01

    num_stripes = 12
    stripe_w = (over_x * 2.0) / num_stripes
    slope_len = math.hypot(over_y, ridge_z - eave_z)
    slope_ang = math.atan2(ridge_z - eave_z, over_y)

    # Central ridge beam
    parts.append(
        make_cylinder(
            "Awn_Ridge", 0.018, 0.018, over_x * 2.04, mats["Brass"], col,
            segments=12, loc=(0.0, 0.0, ridge_z), rot=(0.0, math.pi * 0.5, 0.0),
        )
    )
    for i in range(num_stripes):
        sx = -over_x + stripe_w * (i + 0.5)
        m = mats["Vermilion"] if (i % 2 == 0) else mats["WallCream"]
        for sy in (-1, 1):
            parts.append(
                make_beveled_box(
                    f"Awn_Slope_{i}_{sy:+d}",
                    (stripe_w + 0.004, slope_len, 0.022),
                    m, col,
                    loc=(sx, sy * over_y * 0.5, (ridge_z + eave_z) * 0.5),
                    rot=(sy * -slope_ang, 0.0, 0.0),
                    bevel=0.005,
                )
            )
            # Scalloped curved valance drop tab at front & rear eave
            parts.append(
                make_beveled_box(
                    f"Awn_Val_{i}_{sy:+d}",
                    (stripe_w * 0.94, 0.018, 0.12),
                    m, col,
                    loc=(sx, sy * over_y, eave_z - 0.055),
                    bevel=0.006,
                )
            )
            parts.append(
                make_cylinder(
                    f"Awn_Scallop_{i}_{sy:+d}",
                    stripe_w * 0.47, stripe_w * 0.47, 0.018, m, col,
                    segments=14,
                    loc=(sx, sy * over_y, eave_z - 0.11),
                    rot=(math.pi * 0.5, 0.0, 0.0),
                )
            )
    # Brass valance edge rods with finials
    for sy in (-1, 1):
        parts.append(
            make_cylinder(
                f"Awn_Rod_{sy:+d}", 0.009, 0.009, over_x * 2.08, mats["Brass"], col,
                segments=10, loc=(0.0, sy * over_y, eave_z), rot=(0.0, math.pi * 0.5, 0.0),
            )
        )
        for ex in (-1, 1):
            parts.append(
                make_sphere_uv(
                    f"Awn_Finial_{sy:+d}_{ex:+d}", 0.018, mats["Brass"], col,
                    loc=(ex * (over_x + 0.045), sy * over_y, eave_z),
                )
            )

    return join_objects_into_mesh("Cosmetic_Awning_Striped", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cosmetic_lights_warm_bulbs(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Draped festoon wire with brass socket collars & warm glowing Edison bulbs around canopy."""
    parts: List[bpy.types.Object] = []
    px, py = THELA_SMALL_POST_X + 0.02, THELA_SMALL_POST_Y + 0.02
    z = THELA_SMALL_CANOPY_Z - 0.04

    corners = [(-px, -py, z), (px, -py, z), (px, py, z), (-px, py, z)]
    for side in range(4):
        p0 = corners[side]
        p1 = corners[(side + 1) % 4]
        sag = 0.095 if side in (0, 2) else 0.065
        pts = sample_catenary(p0, p1, sag=sag, steps=14)
        parts.append(
            make_tube_along_points(f"WB_Cord_{side}", pts, 0.0055, mats["RubberDark"], col, radial_segments=8)
        )
        bulb_count = 7 if side in (0, 2) else 4
        for bi in range(bulb_count):
            t = (bi + 0.5) / bulb_count
            idx = min(len(pts) - 1, int(round(t * (len(pts) - 1))))
            bp = pts[idx]
            # Socket collar + glowing bulb globe
            parts.append(
                make_cylinder(
                    f"WB_Sock_{side}_{bi}", 0.011, 0.013, 0.026, mats["Brass"], col,
                    segments=10, loc=(bp.x, bp.y, bp.z - 0.018),
                )
            )
            parts.append(
                make_sphere_uv(
                    f"WB_Bulb_{side}_{bi}", 0.024, mats["WarmBulbGlow"], col,
                    u_segments=12, v_segments=8, loc=(bp.x, bp.y, bp.z - 0.044), scale=(1.0, 1.0, 1.18),
                )
            )

    return join_objects_into_mesh("Cosmetic_Lights_WarmBulbs", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cosmetic_lights_diwali_jhalar(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Festive Diwali fairy-light curtain hanging along front & sides of canopy."""
    parts: List[bpy.types.Object] = []
    px, py = THELA_SMALL_POST_X + 0.05, THELA_SMALL_POST_Y + 0.05
    z = THELA_SMALL_CANOPY_Z - 0.05
    glow_mats = (mats["DiwaliWarm"], mats["DiwaliCoral"], mats["DiwaliMint"])

    # Horizontal header wires across front (-Y) and both sides (±X)
    runs = [
        ((-px, -py, z), (px, -py, z), 15),
        ((-px, py, z), (-px, -py, z), 7),
        ((px, -py, z), (px, py, z), 7),
    ]
    for r_idx, (p0, p1, strands) in enumerate(runs):
        a, b = Vector(p0), Vector(p1)
        parts.append(
            make_tube_along_points(f"DJ_Header_{r_idx}", [a, b], 0.004, mats["RubberDark"], col, radial_segments=6)
        )
        for s in range(strands):
            t = (s + 0.5) / strands
            top = a.lerp(b, t)
            drop_len = 0.24 + 0.14 * (0.5 + 0.5 * math.sin(s * 1.45 + r_idx))
            bot = Vector((top.x, top.y, top.z - drop_len))
            parts.append(
                make_tube_along_points(f"DJ_Drop_{r_idx}_{s}", [top, bot], 0.0026, mats["Copper"], col, radial_segments=6)
            )
            num_leds = 4 if drop_len < 0.30 else 5
            for k in range(num_leds):
                kt = (k + 0.6) / num_leds
                lp = top.lerp(bot, kt)
                gm = glow_mats[(s + k + r_idx) % len(glow_mats)]
                parts.append(
                    make_sphere_uv(
                        f"DJ_LED_{r_idx}_{s}_{k}", 0.014, gm, col,
                        u_segments=10, v_segments=6, loc=lp, scale=(0.9, 0.9, 1.35),
                    )
                )

    return join_objects_into_mesh("Cosmetic_Lights_DiwaliJhalar", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cosmetic_garland_marigold(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Lush marigold & mango-leaf toran swags across front/sides + hanging nimbu-mirchi charm!"""
    parts: List[bpy.types.Object] = []
    px, py = THELA_SMALL_POST_X + 0.04, THELA_SMALL_POST_Y + 0.04
    z = THELA_SMALL_CANOPY_Z - 0.03

    # Front double swag + side swags
    swags = [
        ((-px, -py, z), (0.0, -py, z), 0.18, 13),
        ((0.0, -py, z), (px, -py, z), 0.18, 13),
        ((-px, py, z), (-px, -py, z), 0.14, 11),
        ((px, -py, z), (px, py, z), 0.14, 11),
    ]
    for s_idx, (p0, p1, sag, count) in enumerate(swags):
        pts = sample_catenary(p0, p1, sag=sag, steps=count - 1)
        parts.append(
            make_tube_along_points(f"GM_String_{s_idx}", pts, 0.004, mats["RopeTan"], col, radial_segments=6)
        )
        for i, pt in enumerate(pts):
            # Alternating puffy marigold & saffron blossoms
            fmat = mats["Marigold"] if (i % 2 == 0) else mats["Saffron"]
            parts.append(
                make_sphere_uv(
                    f"GM_Flower_{s_idx}_{i}", 0.036, fmat, col,
                    u_segments=10, v_segments=7, loc=pt, scale=(1.05, 1.05, 0.88),
                )
            )
            # Pointed mango leaves tucked along top/bottom every other flower
            if i % 2 == 1 and 0 < i < len(pts) - 1:
                parts.append(
                    make_sphere_uv(
                        f"GM_Leaf_{s_idx}_{i}", 0.022, mats["MangoLeaf"], col,
                        u_segments=8, v_segments=6,
                        loc=(pt.x, pt.y - (0.015 if s_idx < 2 else 0.0), pt.z - 0.048),
                        scale=(0.65, 0.25, 1.9),
                    )
                )

    # Vertical marigold tassel drop at front corners
    for sx in (-1, 1):
        for k in range(6):
            fmat = mats["Marigold"] if k % 2 == 0 else mats["Saffron"]
            parts.append(
                make_sphere_uv(
                    f"GM_Tassel_{sx:+d}_{k}", 0.032, fmat, col,
                    u_segments=10, v_segments=6,
                    loc=(sx * px, -py, z - 0.04 - k * 0.056),
                    scale=(1.0, 1.0, 0.86),
                )
            )

    # Iconic hanging nimbu-mirchi charm at front-left center (-0.28, -py, z - 0.14)
    nx, ny, nz = -0.58, -py - 0.02, z - 0.05
    parts.append(
        make_tube_along_points(
            "NM_Cord", [(nx, ny, nz), (nx, ny, nz - 0.34)], 0.003, mats["RopeTan"], col, radial_segments=6
        )
    )
    # Plump yellow lemon at base
    parts.append(
        make_sphere_uv(
            "NM_Lemon", 0.029, mats["LemonYellow"], col,
            u_segments=12, v_segments=8, loc=(nx, ny, nz - 0.29), scale=(0.95, 0.95, 1.15),
        )
    )
    # 7 curved green chilies strung vertically above the lemon
    for c in range(7):
        ang = c * 1.1
        cz = nz - 0.07 - c * 0.030
        dx = math.cos(ang) * 0.045
        dy = math.sin(ang) * 0.032
        c_pts = sample_bezier_quad(
            (nx, ny, cz),
            (nx + dx * 0.55, ny + dy * 0.55, cz - 0.012),
            (nx + dx, ny + dy, cz - 0.030),
            steps=6,
        )
        radii = [0.0085, 0.0095, 0.0088, 0.0072, 0.0052, 0.0030, 0.0014]
        parts.append(
            make_tube_along_points(
                f"NM_Chili_{c}", c_pts, 0.008, mats["ChiliGreen"], col, radial_segments=8, radii=radii,
            )
        )

    return join_objects_into_mesh("Cosmetic_Garland_Marigold", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cosmetic_signboard(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Ornate roof-mounted fascia signboard with arch crest, brass corners & embossed kulhad emblem."""
    parts: List[bpy.types.Object] = []
    py = -THELA_SMALL_POST_Y - 0.04
    base_z = THELA_SMALL_CANOPY_Z + 0.02
    bw, bh, bd = 1.44, 0.36, 0.048

    # Iron support struts mounting cleanly to canopy front rail
    for sx in (-0.52, 0.52):
        parts.append(
            make_cylinder(
                f"SB_Strut_{sx:+.2f}", 0.014, 0.014, 0.22, mats["IronDark"], col,
                segments=10, loc=(sx, py + 0.03, base_z + 0.06),
            )
        )
    # Main wooden fascia board + raised cream inner panel
    parts.append(
        make_beveled_box(
            "SB_Board", (bw, bd, bh), mats["AgedTeak"], col,
            loc=(0.0, py, base_z + bh * 0.5 + 0.02), bevel=0.010,
        )
    )
    parts.append(
        make_beveled_box(
            "SB_Border", (bw - 0.07, 0.024, bh - 0.07), mats["WallCream"], col,
            loc=(0.0, py - bd * 0.5 + 0.002, base_z + bh * 0.5 + 0.02), bevel=0.006,
        )
    )
    parts.append(
        make_beveled_box(
            "SB_Face", (bw - 0.12, 0.020, bh - 0.12), mats["Vermilion"], col,
            loc=(0.0, py - bd * 0.5 - 0.004, base_z + bh * 0.5 + 0.02), bevel=0.005,
        )
    )
    # Decorative arched crest crown at top center
    parts.append(
        make_cylinder(
            "SB_Crest", 0.20, 0.20, bd * 0.85, mats["Brass"], col,
            segments=20, loc=(0.0, py, base_z + bh + 0.01), rot=(math.pi * 0.5, 0.0, 0.0), bevel=0.006,
        )
    )
    # Embossed stylized teacup emblem on center front
    emblem_y = py - bd * 0.5 - 0.020
    emblem_z = base_z + bh * 0.5 + 0.01
    parts.append(
        make_cylinder(
            "SB_EmblemCup", 0.056, 0.070, 0.095, mats["Marigold"], col,
            segments=18, loc=(0.0, emblem_y, emblem_z), bevel=0.006,
        )
    )
    parts.append(
        make_cylinder(
            "SB_EmblemPlate", 0.088, 0.072, 0.016, mats["WallCream"], col,
            segments=18, loc=(0.0, emblem_y, emblem_z - 0.054), bevel=0.004,
        )
    )
    # Stylized embossed text bars flanking emblem (clean cartoony readability)
    for sx in (-1, 1):
        for r_i, (rw, rz) in enumerate(((0.34, 0.04), (0.28, -0.04))):
            parts.append(
                make_beveled_box(
                    f"SB_Bar_{sx:+d}_{r_i}", (rw, 0.014, 0.036), mats["WallCream"], col,
                    loc=(sx * 0.36, emblem_y + 0.004, emblem_z + rz), bevel=0.005,
                )
            )
    # Brass corner brackets
    for sx in (-1, 1):
        for sz in (-1, 1):
            parts.append(
                make_beveled_box(
                    f"SB_Corner_{sx:+d}_{sz:+d}", (0.068, bd + 0.016, 0.068), mats["Brass"], col,
                    loc=(sx * (bw * 0.5 - 0.012), py, base_z + bh * 0.5 + 0.02 + sz * (bh * 0.5 - 0.012)),
                    bevel=0.006,
                )
            )

    return join_objects_into_mesh("Cosmetic_Signboard", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cosmetic_glass_showcase(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Countertop brass-and-steel glass snack display case resting flush on Thela_Small counter."""
    parts: List[bpy.types.Object] = []
    # Placed left-front on Thela_Small countertop (z = 0.98)
    cx, cy, cz_base = -0.50, -0.22, THELA_SMALL_COUNTER_Z + 0.002
    sw, sd, sh = 0.62, 0.34, 0.38

    # Base tray frame
    parts.append(
        make_beveled_box(
            "GS_Base", (sw, sd, 0.028), mats["SteelDark"], col,
            loc=(cx, cy, cz_base + 0.014), bevel=0.005,
        )
    )
    # Corner brass posts + top frame bars
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(
                make_beveled_box(
                    f"GS_Post_{sx:+d}_{sy:+d}", (0.020, 0.020, sh), mats["Brass"], col,
                    loc=(cx + sx * (sw * 0.5 - 0.010), cy + sy * (sd * 0.5 - 0.010), cz_base + sh * 0.5),
                    bevel=0.004,
                )
            )
    for sy in (-1, 1):
        parts.append(
            make_beveled_box(
                f"GS_TopX_{sy:+d}", (sw, 0.020, 0.020), mats["Brass"], col,
                loc=(cx, cy + sy * (sd * 0.5 - 0.010), cz_base + sh - 0.010), bevel=0.004,
            )
        )
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"GS_TopY_{sx:+d}", (0.020, sd, 0.020), mats["Brass"], col,
                loc=(cx + sx * (sw * 0.5 - 0.010), cy, cz_base + sh - 0.010), bevel=0.004,
            )
        )
    # Clear glass front, top, and side panels
    parts.append(
        make_beveled_box(
            "GS_GlassFront", (sw - 0.032, 0.008, sh - 0.038), mats["GlassShowcase"], col,
            loc=(cx, cy - sd * 0.5 + 0.010, cz_base + sh * 0.5 + 0.004), bevel=0.002,
        )
    )
    parts.append(
        make_beveled_box(
            "GS_GlassTop", (sw - 0.032, sd - 0.032, 0.008), mats["GlassShowcase"], col,
            loc=(cx, cy, cz_base + sh - 0.010), bevel=0.002,
        )
    )
    for sx in (-1, 1):
        parts.append(
            make_beveled_box(
                f"GS_GlassSide_{sx:+d}", (0.008, sd - 0.032, sh - 0.038), mats["GlassShowcase"], col,
                loc=(cx + sx * (sw * 0.5 - 0.010), cy, cz_base + sh * 0.5 + 0.004), bevel=0.002,
            )
        )
    # 2 interior display shelves + tiny steel rail brackets
    for i, sz in enumerate((cz_base + 0.145, cz_base + 0.265)):
        parts.append(
            make_beveled_box(
                f"GS_Shelf_{i}", (sw - 0.044, sd - 0.056, 0.009), mats["GlassShowcase"], col,
                loc=(cx, cy - 0.01, sz), bevel=0.002,
            )
        )
        for sx in (-1, 1):
            parts.append(
                make_beveled_box(
                    f"GS_ShelfBrk_{i}_{sx:+d}", (0.014, sd - 0.05, 0.012), mats["Brass"], col,
                    loc=(cx + sx * (sw * 0.5 - 0.022), cy - 0.01, sz - 0.008), bevel=0.002,
                )
            )
    # Rear sliding rail handles (+Y vendor side)
    for hx in (-0.12, 0.12):
        parts.append(
            make_sphere_uv(
                f"GS_Knob_{hx:+.2f}", 0.011, mats["Brass"], col,
                loc=(cx + hx, cy + sd * 0.5 - 0.002, cz_base + 0.19),
            )
        )

    return join_objects_into_mesh("Cosmetic_GlassShowcase", parts, col, target_origin=(0.0, 0.0, 0.0))


def build_cosmetic_brass_bell_radio(
    mats: Dict[str, bpy.types.Material],
    col: bpy.types.Collection,
) -> bpy.types.Object:
    """Hanging temple brass chai bell on curved bracket + vintage tabletop wooden transistor radio."""
    parts: List[bpy.types.Object] = []

    # 1. Hanging brass bell on right-front canopy post
    bx = THELA_SMALL_POST_X
    by = -THELA_SMALL_POST_Y
    bz = THELA_SMALL_CANOPY_Z - 0.26
    brk_pts = sample_bezier_quad(
        (bx, by, bz + 0.10),
        (bx + 0.14, by - 0.10, bz + 0.14),
        (bx + 0.18, by - 0.16, bz + 0.04),
        steps=10,
    )
    parts.append(
        make_tube_along_points("BBR_Bracket", brk_pts, 0.0085, mats["IronDark"], col, radial_segments=8)
    )
    bell_x, bell_y, bell_top_z = bx + 0.18, by - 0.16, bz + 0.04
    # Lathe-turned flared temple bell
    bell_prof = [
        (0.0, 0.022),
        (0.012, 0.020),
        (0.018, 0.004),
        (0.026, -0.025),
        (0.036, -0.068),
        (0.056, -0.105),
        (0.062, -0.118),
        (0.053, -0.120),
        (0.046, -0.100),
        (0.024, -0.035),
        (0.0, -0.022),
    ]
    parts.append(
        make_lathe(
            "BBR_Bell", bell_prof, mats["Brass"], col,
            segments=26, loc=(bell_x, bell_y, bell_top_z),
        )
    )
    # Clapper ball + hanging pull cord
    parts.append(
        make_sphere_uv("BBR_Clapper", 0.013, mats["Brass"], col, loc=(bell_x, bell_y, bell_top_z - 0.116))
    )
    cord_pts = sample_bezier_quad(
        (bell_x, bell_y, bell_top_z - 0.12),
        (bell_x + 0.012, bell_y - 0.010, bell_top_z - 0.24),
        (bell_x, bell_y, bell_top_z - 0.34),
        steps=8,
    )
    parts.append(
        make_tube_along_points("BBR_Cord", cord_pts, 0.004, mats["Vermilion"], col, radial_segments=8)
    )
    parts.append(
        make_sphere_uv("BBR_Tassel", 0.016, mats["Marigold"], col, loc=(bell_x, bell_y, bell_top_z - 0.345), scale=(0.8, 0.8, 1.3))
    )

    # 2. Vintage wooden transistor radio sitting right corner of Thela_Small counter
    rx, ry, rz = 0.68, 0.20, THELA_SMALL_COUNTER_Z + 0.002
    rw, rd, rh = 0.24, 0.11, 0.155
    parts.append(
        make_beveled_box(
            "BBR_RadioBody", (rw, rd, rh), mats["AgedTeak"], col,
            loc=(rx, ry, rz + rh * 0.5), rot=(0.0, 0.0, math.radians(-22.0)), bevel=0.012, segments=3,
        )
    )
    # Front face rotated coordinates helper
    rad_ang = math.radians(-22.0)
    fwd = Vector((math.sin(rad_ang), -math.cos(rad_ang), 0.0))
    right = Vector((math.cos(rad_ang), math.sin(rad_ang), 0.0))
    base = Vector((rx, ry, rz + rh * 0.5))

    # Cream speaker grille bezel + slats
    spk_center = base + fwd * (rd * 0.5 + 0.003) - right * 0.045
    parts.append(
        make_beveled_box(
            "BBR_RadioGrille", (0.115, 0.010, 0.105), mats["WallCream"], col,
            loc=spk_center, rot=(0.0, 0.0, rad_ang), bevel=0.004,
        )
    )
    for s in range(5):
        sz_off = -0.036 + s * 0.018
        parts.append(
            make_beveled_box(
                f"BBR_Slat_{s}", (0.095, 0.012, 0.006), mats["DarkWood"], col,
                loc=spk_center + fwd * 0.004 + Vector((0, 0, sz_off)), rot=(0.0, 0.0, rad_ang), bevel=0.001,
            )
        )
    # Tuning dial glow window + twin brass knobs
    dial_c = base + fwd * (rd * 0.5 + 0.004) + right * 0.062 + Vector((0, 0, 0.026))
    parts.append(
        make_beveled_box(
            "BBR_Dial", (0.064, 0.010, 0.042), mats["WarmBulbGlow"], col,
            loc=dial_c, rot=(0.0, 0.0, rad_ang), bevel=0.003,
        )
    )
    for kx in (0.042, 0.082):
        kp = base + fwd * (rd * 0.5 + 0.010) + right * kx + Vector((0, 0, -0.030))
        parts.append(
            make_cylinder(
                f"BBR_Knob_{kx:.2f}", 0.014, 0.012, 0.018, mats["Brass"], col,
                segments=14, loc=kp, rot=(math.pi * 0.5, 0.0, rad_ang), bevel=0.002,
            )
        )
    # Telescoping whip antenna
    ant_base = base + Vector((0, 0, rh * 0.5)) - right * 0.08
    ant_tip = ant_base + right * 0.09 + Vector((0, 0, 0.28))
    parts.append(
        make_tube_along_points("BBR_Antenna", [ant_base, ant_tip], 0.0035, mats["Steel"], col, radial_segments=8, radii=[0.0048, 0.0018])
    )
    parts.append(
        make_sphere_uv("BBR_AntTip", 0.0055, mats["Steel"], col, loc=ant_tip)
    )

    return join_objects_into_mesh("Cosmetic_BrassBell_Radio", parts, col, target_origin=(0.0, 0.0, 0.0))


def generate_all(mats: Dict[str, bpy.types.Material] | None = None) -> Dict[str, bpy.types.Object]:
    mats = mats or build_palette_materials()
    col_thele = get_or_create_collection("Thele")
    col_cos = get_or_create_collection("Cosmetics")

    assets: Dict[str, bpy.types.Object] = {
        "Thela_Small": build_thela_small(mats, col_thele),
        "Thela_Big": build_thela_big(mats, col_thele),
        "Cosmetic_Awning_Striped": build_cosmetic_awning_striped(mats, col_cos),
        "Cosmetic_Lights_WarmBulbs": build_cosmetic_lights_warm_bulbs(mats, col_cos),
        "Cosmetic_Lights_DiwaliJhalar": build_cosmetic_lights_diwali_jhalar(mats, col_cos),
        "Cosmetic_Garland_Marigold": build_cosmetic_garland_marigold(mats, col_cos),
        "Cosmetic_Signboard": build_cosmetic_signboard(mats, col_cos),
        "Cosmetic_GlassShowcase": build_cosmetic_glass_showcase(mats, col_cos),
        "Cosmetic_BrassBell_Radio": build_cosmetic_brass_bell_radio(mats, col_cos),
    }
    return assets
