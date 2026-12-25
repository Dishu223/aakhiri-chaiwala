using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Single source of truth for real-world consistent metric dimensions (1 Unity unit = 1 meter).
    /// Mirrored identically inside Assets/_Game/Art/BlenderSource/scripts/asset_scale_spec.py
    /// so every Blender FBX and Unity procedural mesh aligns seamlessly with zero scale mismatch.
    /// </summary>
    public static class AssetScaleSpec
    {
        // Characters (standing height)
        public const float HumanHeight = 1.72f;
        public const float HumanShoulderWidth = 0.44f;
        public const float HumanEyeHeight = 1.60f;

        // Small & Big Thela
        public static readonly Vector3 ThelaSmallSize = new Vector3(1.92f, 0.98f, 0.92f);   // W x CounterH x D
        public static readonly Vector3 ThelaBigSize = new Vector3(2.85f, 1.02f, 1.12f);     // W x CounterH x D
        public const float ThelaWheelRadius = 0.25f;
        public const float ThelaBigWheelRadius = 0.28f;
        public const float ThelaCanopyHeight = 2.24f;
        public const float ThelaBigCanopyHeight = 2.42f;

        // Furniture (ergonomic match to 1.72m human!)
        public const float PlasticStoolHeight = 0.43f;
        public const float PlasticStoolDiameter = 0.34f;
        public const float FoldingChairSeatHeight = 0.46f;
        public const float FoldingChairBackHeight = 0.84f;
        public const float TeaTableHeight = 0.58f;
        public static readonly Vector2 TeaTableTopSize = new Vector2(0.76f, 0.76f);
        public static readonly Vector3 CharpaiBenchSize = new Vector3(1.42f, 0.44f, 0.64f);

        // Cups & Vessels (real-world scale + subtle stylized readability bump ~1.12x)
        public const float KulhadHeight = 0.091f;
        public const float CuttingGlassHeight = 0.094f;
        public const float PaperCupHeight = 0.091f;
        public const float SteelTumblerHeight = 0.105f;
        public const float PatilaHeight = 0.153f;
        public const float PatilaDiameter = 0.28f;
        public const float KettleHeight = 0.22f;
        public const float MilkJugHeight = 0.215f;
        public const float GasCylinderHeight = 0.58f;
        public const float GasCylinderDiameter = 0.324f;
        public const float StoveHeight = 0.098f;
        public static readonly Vector2 StoveFootprint = new Vector2(0.36f, 0.34f);

        // Dabbe & Utensils
        public const float DabbaHeight = 0.11f;
        public const float DabbaDiameter = 0.144f;
        public const float SpoonLength = 0.19f;
        public const float LadleLength = 0.34f;
        public const float StrainerLength = 0.23f;
        public const float ChimtaLength = 0.26f;

        // Cleaning & Handheld Devices
        public const float BroomLength = 0.94f;
        public const float WaterPipeCoilDiameter = 0.36f;
        public const float DustbinHeight = 0.56f;
        public static readonly Vector3 SmartphoneSize = new Vector3(0.078f, 0.162f, 0.011f);
        public const float LanternHeight = 0.245f;
        public const float DiyaDiameter = 0.088f;
    }
}
