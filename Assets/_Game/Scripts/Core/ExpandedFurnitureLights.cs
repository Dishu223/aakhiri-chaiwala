using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Stylized detailed Indian furniture, lights/lamps, and handheld smartphone props,
    /// sized strictly from AssetScaleSpec (1 unit = 1m).
    /// </summary>
    public static class ExpandedFurnitureLights
    {
        public static GameObject BuildFoldingChair(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Furn_FoldingChair");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Furn_FoldingChair";

            var steel = GamePalette.MakeToon("Mat_ChairSteel", GamePalette.SteelDark, 0.2f, 0.35f, 0.002f);
            var canvas = GamePalette.MakeToon("Mat_ChairCanvas", GamePalette.RoyalTeal, 0.2f, 0.06f, 0.003f);
            float sh = AssetScaleSpec.FoldingChairSeatHeight; // 0.46
            float bh = AssetScaleSpec.FoldingChairBackHeight; // 0.84

            // Slanted X-frame tubular legs
            ProceduralMeshFactory.MakePrimitive("LegFL", PrimitiveType.Cylinder, steel, root.transform, new Vector3(-0.20f, sh * 0.55f, 0.08f), new Vector3(-16, 0, 0), new Vector3(0.028f, sh * 0.6f, 0.028f));
            ProceduralMeshFactory.MakePrimitive("LegFR", PrimitiveType.Cylinder, steel, root.transform, new Vector3(0.20f, sh * 0.55f, 0.08f), new Vector3(-16, 0, 0), new Vector3(0.028f, sh * 0.6f, 0.028f));
            ProceduralMeshFactory.MakePrimitive("LegBL", PrimitiveType.Cylinder, steel, root.transform, new Vector3(-0.20f, bh * 0.5f, -0.10f), new Vector3(12, 0, 0), new Vector3(0.028f, bh * 0.52f, 0.028f));
            ProceduralMeshFactory.MakePrimitive("LegBR", PrimitiveType.Cylinder, steel, root.transform, new Vector3(0.20f, bh * 0.5f, -0.10f), new Vector3(12, 0, 0), new Vector3(0.028f, bh * 0.52f, 0.028f));

            // Seat & backrest slat
            ProceduralMeshFactory.MakePrimitive("Seat", PrimitiveType.Cube, canvas, root.transform, new Vector3(0, sh, 0.02f), Vector3.zero, new Vector3(0.42f, 0.04f, 0.40f), true);
            ProceduralMeshFactory.MakePrimitive("Backrest", PrimitiveType.Cube, canvas, root.transform, new Vector3(0, bh - 0.12f, -0.18f), new Vector3(12, 0, 0), new Vector3(0.42f, 0.22f, 0.036f));
            return root;
        }

        public static GameObject BuildCharpaiBench(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Furn_CharpaiBench");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Furn_CharpaiBench";

            var wood = GamePalette.MakeToon("Mat_CharpaiWood", GamePalette.AgedTeak, 0.18f, 0.08f, 0.003f);
            var rope = GamePalette.MakeToon("Mat_CharpaiRope", GamePalette.RopeTan, 0.14f, 0.04f, 0.001f);
            var ropeAccent = GamePalette.MakeToon("Mat_CharpaiAccent", GamePalette.Saffron, 0.16f, 0.04f, 0.001f);

            float w = AssetScaleSpec.CharpaiBenchSize.x; // 1.42
            float h = AssetScaleSpec.CharpaiBenchSize.y; // 0.44
            float d = AssetScaleSpec.CharpaiBenchSize.z; // 0.64

            // Turned wooden legs
            Vector3[] legs =
            {
                new(-w * 0.46f, h * 0.5f, -d * 0.42f), new(w * 0.46f, h * 0.5f, -d * 0.42f),
                new(-w * 0.46f, h * 0.5f, d * 0.42f),  new(w * 0.46f, h * 0.5f, d * 0.42f)
            };
            for (int i = 0; i < 4; i++)
                ProceduralMeshFactory.MakePrimitive($"Leg_{i}", PrimitiveType.Cylinder, wood, root.transform, legs[i], Vector3.zero, new Vector3(0.085f, h * 0.5f, 0.085f), true);

            // Perimeter rails
            ProceduralMeshFactory.MakePrimitive("RailF", PrimitiveType.Cylinder, wood, root.transform, new Vector3(0, h - 0.04f, d * 0.42f), new Vector3(0, 0, 90), new Vector3(0.07f, w * 0.5f, 0.07f));
            ProceduralMeshFactory.MakePrimitive("RailB", PrimitiveType.Cylinder, wood, root.transform, new Vector3(0, h - 0.04f, -d * 0.42f), new Vector3(0, 0, 90), new Vector3(0.07f, w * 0.5f, 0.07f));
            ProceduralMeshFactory.MakePrimitive("RailL", PrimitiveType.Cylinder, wood, root.transform, new Vector3(-w * 0.46f, h - 0.04f, 0), new Vector3(90, 0, 0), new Vector3(0.07f, d * 0.46f, 0.07f));
            ProceduralMeshFactory.MakePrimitive("RailR", PrimitiveType.Cylinder, wood, root.transform, new Vector3(w * 0.46f, h - 0.04f, 0), new Vector3(90, 0, 0), new Vector3(0.07f, d * 0.46f, 0.07f));

            // Woven cross-rope grid
            for (int x = -5; x <= 5; x++)
                ProceduralMeshFactory.MakePrimitive($"RopeZ_{x}", PrimitiveType.Cube, (Mathf.Abs(x) % 2 == 0) ? rope : ropeAccent,
                    root.transform, new Vector3(x * 0.11f, h - 0.025f, 0), Vector3.zero, new Vector3(0.045f, 0.018f, d - 0.08f));
            for (int z = -2; z <= 2; z++)
                ProceduralMeshFactory.MakePrimitive($"RopeX_{z}", PrimitiveType.Cube, rope,
                    root.transform, new Vector3(0, h - 0.018f, z * 0.105f), Vector3.zero, new Vector3(w - 0.14f, 0.016f, 0.042f));

            return root;
        }

        public static GameObject BuildHurricaneLamp(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Lamp_Hurricane");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Lamp_Hurricane";

            var brass = GamePalette.MakeToon("Mat_LampBrass", GamePalette.Brass, 0.25f, 0.48f, 0.002f);
            var glass = GamePalette.MakeLitTransparent("Mat_LampGlass", new Color(0.95f, 0.90f, 0.72f, 0.42f));
            var flame = GamePalette.MakeToon("Mat_LampFlame", GamePalette.Marigold, 0.3f, 0.1f, 0f, GamePalette.Marigold * 2.5f);

            ProceduralMeshFactory.MakePrimitive("OilBase", PrimitiveType.Cylinder, brass, root.transform, new Vector3(0, 0.04f, 0), Vector3.zero, new Vector3(0.15f, 0.04f, 0.15f));
            ProceduralMeshFactory.MakePrimitive("GlassChimney", PrimitiveType.Sphere, glass, root.transform, new Vector3(0, 0.14f, 0), Vector3.zero, new Vector3(0.11f, 0.15f, 0.11f));
            ProceduralMeshFactory.MakePrimitive("FlameCore", PrimitiveType.Sphere, flame, root.transform, new Vector3(0, 0.12f, 0), Vector3.zero, new Vector3(0.032f, 0.055f, 0.032f));
            ProceduralMeshFactory.MakePrimitive("Cap", PrimitiveType.Cylinder, brass, root.transform, new Vector3(0, 0.23f, 0), Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f));
            ProceduralMeshFactory.MakePrimitive("GuardL", PrimitiveType.Cylinder, brass, root.transform, new Vector3(-0.07f, 0.14f, 0), Vector3.zero, new Vector3(0.015f, 0.10f, 0.015f));
            ProceduralMeshFactory.MakePrimitive("GuardR", PrimitiveType.Cylinder, brass, root.transform, new Vector3(0.07f, 0.14f, 0), Vector3.zero, new Vector3(0.015f, 0.10f, 0.015f));
            return root;
        }

        public static GameObject BuildClayDiya(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Lamp_ClayDiya");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Lamp_ClayDiya";

            var clay = GamePalette.MakeToon("Mat_DiyaClay", GamePalette.TerracottaCup, 0.2f, 0.06f, 0.002f);
            var flame = GamePalette.MakeToon("Mat_DiyaFlame", GamePalette.Marigold, 0.4f, 0.1f, 0f, GamePalette.Marigold * 2.8f);

            ProceduralMeshFactory.MakePrimitive("Bowl", PrimitiveType.Cylinder, clay, root.transform, new Vector3(0, 0.016f, 0), Vector3.zero, new Vector3(0.088f, 0.016f, 0.088f));
            ProceduralMeshFactory.MakePrimitive("Spout", PrimitiveType.Cube, clay, root.transform, new Vector3(0, 0.022f, 0.042f), new Vector3(12, 0, 0), new Vector3(0.026f, 0.016f, 0.032f));
            ProceduralMeshFactory.MakePrimitive("Flame", PrimitiveType.Capsule, flame, root.transform, new Vector3(0, 0.042f, 0.040f), Vector3.zero, new Vector3(0.018f, 0.024f, 0.018f));
            return root;
        }

        public static GameObject BuildSmartphone(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Prop_Smartphone");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.AddComponent<BlenderAssetSlot>().AssetName = "Prop_Smartphone";

            var s = AssetScaleSpec.SmartphoneSize; // 0.078 x 0.162 x 0.011
            var body = GamePalette.MakeToon("Mat_PhoneBody", GamePalette.UiEspresso, 0.25f, 0.45f, 0.001f);
            var brass = GamePalette.MakeToon("Mat_PhoneRim", GamePalette.Brass, 0.28f, 0.55f, 0.001f);
            var screen = GamePalette.MakeToon("Mat_PhoneScreen", GamePalette.UiParchment, 0.15f, 0.3f, 0f, GamePalette.UiParchment * 0.35f);

            ProceduralMeshFactory.MakePrimitive("Bezel", PrimitiveType.Cube, brass, root.transform, new Vector3(0, s.y * 0.5f, 0), Vector3.zero, new Vector3(s.x, s.y, s.z));
            ProceduralMeshFactory.MakePrimitive("Chassis", PrimitiveType.Cube, body, root.transform, new Vector3(0, s.y * 0.5f, -0.001f), Vector3.zero, new Vector3(s.x * 0.94f, s.y * 0.96f, s.z));
            ProceduralMeshFactory.MakePrimitive("Screen", PrimitiveType.Cube, screen, root.transform, new Vector3(0, s.y * 0.5f, s.z * 0.45f), Vector3.zero, new Vector3(s.x * 0.86f, s.y * 0.88f, 0.002f));
            ProceduralMeshFactory.MakePrimitive("CameraBump", PrimitiveType.Cube, body, root.transform, new Vector3(-0.018f, s.y * 0.78f, -s.z * 0.65f), Vector3.zero, new Vector3(0.024f, 0.032f, 0.006f));
            return root;
        }
    }
}
