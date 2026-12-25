using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.Core
{
    /// <summary>
    /// Detailed Big Thela (2.85m W, dual-burner, 3-tier interior spice shelves, sliding drawers,
    /// locked cash galla box, cup rail, hinged service ledge) + starter Chatai mat.
    /// Follows AssetScaleSpec metric dimensions identically to Blender scripts.
    /// </summary>
    public static class ExpandedThelaAssets
    {
        public static GameObject BuildBigThela(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Thela_Big");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Thela_Big";

            float w = AssetScaleSpec.ThelaBigSize.x;   // 2.85
            float h = AssetScaleSpec.ThelaBigSize.y;   // 1.02
            float d = AssetScaleSpec.ThelaBigSize.z;   // 1.12
            float wr = AssetScaleSpec.ThelaBigWheelRadius; // 0.28

            var wood = GamePalette.MakeToon("Mat_BigThelaWood", GamePalette.AgedTeak, 0.2f, 0.08f, 0.004f);
            var darkWood = GamePalette.MakeToon("Mat_BigThelaDark", GamePalette.DarkWood, 0.14f, 0.06f, 0.003f);
            var red = GamePalette.MakeToon("Mat_BigThelaRed", GamePalette.Vermilion, 0.22f, 0.12f, 0.004f);
            var steel = GamePalette.MakeToon("Mat_BigThelaSteel", GamePalette.Steel, 0.28f, 0.42f, 0.003f);
            var iron = GamePalette.MakeToon("Mat_BigThelaIron", GamePalette.OutlineInk, 0.16f, 0.25f, 0.002f);
            var brass = GamePalette.MakeToon("Mat_BigThelaBrass", GamePalette.Brass, 0.26f, 0.48f, 0.003f);
            var teal = GamePalette.MakeToon("Mat_BigThelaTeal", GamePalette.RoyalTeal, 0.22f, 0.16f, 0.003f);

            // Recessed lower chassis & upper deck (hollow rear interior for drawers & compartments!)
            ProceduralMeshFactory.MakePrimitive("LowerDeck", PrimitiveType.Cube, darkWood, root.transform,
                new Vector3(0, 0.28f, 0), Vector3.zero, new Vector3(w - 0.06f, 0.05f, d - 0.08f), true);
            ProceduralMeshFactory.MakePrimitive("FrontWall", PrimitiveType.Cube, wood, root.transform,
                new Vector3(0, 0.64f, d * 0.5f - 0.05f), Vector3.zero, new Vector3(w, 0.68f, 0.06f), true);
            ProceduralMeshFactory.MakePrimitive("FrontAccentPanel", PrimitiveType.Cube, teal, root.transform,
                new Vector3(0, 0.64f, d * 0.5f - 0.01f), Vector3.zero, new Vector3(w - 0.22f, 0.50f, 0.03f));
            ProceduralMeshFactory.MakePrimitive("SideWall_L", PrimitiveType.Cube, wood, root.transform,
                new Vector3(-w * 0.5f + 0.04f, 0.64f, 0), Vector3.zero, new Vector3(0.06f, 0.68f, d - 0.06f), true);
            ProceduralMeshFactory.MakePrimitive("SideWall_R", PrimitiveType.Cube, wood, root.transform,
                new Vector3(w * 0.5f - 0.04f, 0.64f, 0), Vector3.zero, new Vector3(0.06f, 0.68f, d - 0.06f), true);

            // Interior dividers (3 spacious compartments!)
            ProceduralMeshFactory.MakePrimitive("Divider_1", PrimitiveType.Cube, darkWood, root.transform,
                new Vector3(-0.48f, 0.64f, 0), Vector3.zero, new Vector3(0.04f, 0.66f, d - 0.14f));
            ProceduralMeshFactory.MakePrimitive("Divider_2", PrimitiveType.Cube, darkWood, root.transform,
                new Vector3(0.48f, 0.64f, 0), Vector3.zero, new Vector3(0.04f, 0.66f, d - 0.14f));
            ProceduralMeshFactory.MakePrimitive("MidShelf_Center", PrimitiveType.Cube, darkWood, root.transform,
                new Vector3(0, 0.62f, 0.05f), Vector3.zero, new Vector3(0.92f, 0.04f, d - 0.20f));

            // Double sliding drawers in right bay + brass pulls!
            for (int i = 0; i < 2; i++)
            {
                float dy = 0.78f - i * 0.22f;
                float pullZ = i == 0 ? -0.53f : -0.45f; // top drawer slightly ajar to show interior depth!
                ProceduralMeshFactory.MakePrimitive($"DrawerFront_{i}", PrimitiveType.Cube, red, root.transform,
                    new Vector3(0.92f, dy, pullZ), Vector3.zero, new Vector3(0.82f, 0.18f, 0.04f));
                ProceduralMeshFactory.MakePrimitive($"DrawerPull_{i}", PrimitiveType.Cylinder, brass, root.transform,
                    new Vector3(0.92f, dy, pullZ - 0.035f), new Vector3(0, 0, 90), new Vector3(0.025f, 0.09f, 0.025f));
            }

            // Locked wooden/steel Cash Galla box inside top-right counter edge
            ProceduralMeshFactory.MakePrimitive("CashGallaBox", PrimitiveType.Cube, darkWood, root.transform,
                new Vector3(1.12f, h - 0.09f, -0.32f), Vector3.zero, new Vector3(0.42f, 0.14f, 0.34f));
            ProceduralMeshFactory.MakePrimitive("CashGallaTrim", PrimitiveType.Cube, brass, root.transform,
                new Vector3(1.12f, h - 0.02f, -0.32f), Vector3.zero, new Vector3(0.44f, 0.02f, 0.36f));
            ProceduralMeshFactory.MakePrimitive("CashGallaLock", PrimitiveType.Cylinder, brass, root.transform,
                new Vector3(1.12f, h - 0.09f, -0.50f), new Vector3(90, 0, 0), new Vector3(0.04f, 0.02f, 0.04f));

            // Stainless steel deck + hinged customer serving ledge
            ProceduralMeshFactory.MakePrimitive("SteelDeck", PrimitiveType.Cube, steel, root.transform,
                new Vector3(0, h, 0), Vector3.zero, new Vector3(w + 0.08f, 0.06f, d + 0.06f), true);
            ProceduralMeshFactory.MakePrimitive("ServingLedge", PrimitiveType.Cube, wood, root.transform,
                new Vector3(0, h - 0.06f, d * 0.5f + 0.18f), Vector3.zero, new Vector3(w - 0.14f, 0.045f, 0.32f), true);

            // Overhead 2-tier spice rack + brass hanging cup rail!
            for (int i = -1; i <= 1; i += 2)
                ProceduralMeshFactory.MakePrimitive($"RackPost_{i}", PrimitiveType.Cylinder, iron, root.transform,
                    new Vector3(i * (w * 0.46f), 1.72f, d * 0.44f), Vector3.zero, new Vector3(0.05f, 0.72f, 0.05f));
            for (int i = -1; i <= 1; i += 2)
                ProceduralMeshFactory.MakePrimitive($"RearPost_{i}", PrimitiveType.Cylinder, iron, root.transform,
                    new Vector3(i * (w * 0.46f), 1.72f, -d * 0.44f), Vector3.zero, new Vector3(0.05f, 0.72f, 0.05f));
            ProceduralMeshFactory.MakePrimitive("OverheadSpiceShelf", PrimitiveType.Cube, steel, root.transform,
                new Vector3(0, 1.56f, d * 0.32f), Vector3.zero, new Vector3(w - 0.30f, 0.035f, 0.28f));
            ProceduralMeshFactory.MakePrimitive("BrassCupRail", PrimitiveType.Cylinder, brass, root.transform,
                new Vector3(0, 1.44f, d * 0.38f), new Vector3(0, 0, 90), new Vector3(0.022f, (w - 0.45f) * 0.5f, 0.022f));

            // Dual-burner recessed cook wells on left deck
            for (int b = 0; b < 2; b++)
            {
                float bx = -0.95f + b * 0.48f;
                ProceduralMeshFactory.MakePrimitive($"BurnerRing_{b}", PrimitiveType.Cylinder, brass, root.transform,
                    new Vector3(bx, h + 0.04f, -0.05f), Vector3.zero, new Vector3(0.18f, 0.02f, 0.18f));
                ProceduralMeshFactory.MakePrimitive($"Knob_{b}", PrimitiveType.Cylinder, red, root.transform,
                    new Vector3(bx, h - 0.01f, -d * 0.5f - 0.02f), new Vector3(90, 0, 0), new Vector3(0.06f, 0.025f, 0.06f));
            }

            // Heavy spoked wheels + axles + push handles
            ProceduralMeshFactory.BuildSpokedWheel("Wheel_FL", root.transform, new Vector3(-w * 0.36f, wr, d * 0.54f), wr, iron, wood, brass);
            ProceduralMeshFactory.BuildSpokedWheel("Wheel_FR", root.transform, new Vector3(w * 0.36f, wr, d * 0.54f), wr, iron, wood, brass);
            ProceduralMeshFactory.BuildSpokedWheel("Wheel_BL", root.transform, new Vector3(-w * 0.36f, wr, -d * 0.54f), wr, iron, wood, brass);
            ProceduralMeshFactory.BuildSpokedWheel("Wheel_BR", root.transform, new Vector3(w * 0.36f, wr, -d * 0.54f), wr, iron, wood, brass);
            ProceduralMeshFactory.MakePrimitive("HandleGrip", PrimitiveType.Cylinder, red, root.transform,
                new Vector3(-w * 0.5f - 0.26f, 0.96f, 0), new Vector3(90, 0, 0), new Vector3(0.06f, 0.42f, 0.06f));

            // Scalloped canopy
            ProceduralMeshFactory.MakePart("BigAwning", ProceduralMeshFactory.CreateScallopedAwningMesh(w + 0.24f, d + 0.32f, 0.22f), red,
                root.transform, new Vector3(0, AssetScaleSpec.ThelaBigCanopyHeight, 0.02f), Vector3.zero, Vector3.one);

            return root;
        }

        public static GameObject BuildChataiMat(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Prop_Chatai_Mat");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Chatai_Mat";

            var straw = GamePalette.MakeToon("Mat_ChataiStraw", GamePalette.RopeTan, 0.12f, 0.03f, 0.002f);
            var border = GamePalette.MakeToon("Mat_ChataiBorder", GamePalette.Vermilion, 0.15f, 0.04f, 0.002f);

            ProceduralMeshFactory.MakePrimitive("FlatWeave", PrimitiveType.Cube, straw, root.transform,
                new Vector3(0, 0.014f, 0), Vector3.zero, new Vector3(1.85f, 0.028f, 1.15f), true);
            ProceduralMeshFactory.MakePrimitive("TrimFront", PrimitiveType.Cube, border, root.transform,
                new Vector3(0, 0.016f, 0.55f), Vector3.zero, new Vector3(1.86f, 0.030f, 0.08f));
            ProceduralMeshFactory.MakePrimitive("TrimBack", PrimitiveType.Cube, border, root.transform,
                new Vector3(0, 0.016f, -0.55f), Vector3.zero, new Vector3(1.86f, 0.030f, 0.08f));
            ProceduralMeshFactory.MakePrimitive("RolledEdge", PrimitiveType.Cylinder, straw, root.transform,
                new Vector3(0.92f, 0.07f, 0), new Vector3(90, 0, 0), new Vector3(0.14f, 0.58f, 0.14f));
            return root;
        }
    }
}
