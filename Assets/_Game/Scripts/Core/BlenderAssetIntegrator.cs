using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ChaiThela.Core
{
    /// <summary>
    /// Safe editor/runtime utility for attaching real exported Blender FBX visuals
    /// from Assets/_Game/Art/BlenderExports/ and Assets/_Game/Art/Imported_SortThemPaws/
    /// while preserving parent colliders, SnapAnchors, GrabbableItems, SeatSpots, and IInteractables.
    /// </summary>
    public static class BlenderAssetIntegrator
    {
        public const string VisualContainerName = "VisualModel";

        /// <summary>
        /// Verified asset catalog mapping logical keys to exact project-relative FBX paths.
        /// </summary>
        public static readonly Dictionary<string, string> AssetCatalog = new Dictionary<string, string>
        {
            // 6 Snap-Fit Modular Thela Cosmetics (pixel-matched to bare Thela_Basic_Chai.fbx!)
            { "Cosm_Awning_Striped_Classic",  "Assets/_Game/Art/BlenderExports/ThelaCosmetics/Cosm_Awning_Striped_Classic.fbx" },
            { "Cosm_Awning_RoyalTeal_Tin",    "Assets/_Game/Art/BlenderExports/ThelaCosmetics/Cosm_Awning_RoyalTeal_Tin.fbx" },
            { "Cosm_Awning_BlueTirpal",       "Assets/_Game/Art/BlenderExports/ThelaCosmetics/Cosm_Awning_BlueTirpal.fbx" },
            { "Cosm_Tablecloth_Marigold",     "Assets/_Game/Art/BlenderExports/ThelaCosmetics/Cosm_Tablecloth_Marigold.fbx" },
            { "Cosm_Garland_MarigoldToran",   "Assets/_Game/Art/BlenderExports/ThelaCosmetics/Cosm_Garland_MarigoldToran.fbx" },
            { "Cosm_Signboard_VintageBrass",  "Assets/_Game/Art/BlenderExports/ThelaCosmetics/Cosm_Signboard_VintageBrass.fbx" },

            // 16 Mixamo-Compatible Humanoid Rigged Indian Characters (21 bones each)
            { "Rigged_Commuter_Rajesh",   "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Commuter_Rajesh.fbx" },
            { "Rigged_Aunty_Sunita",      "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Aunty_Sunita.fbx" },
            { "Rigged_Student_Arjun",     "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Student_Arjun.fbx" },
            { "Rigged_Student_Priya",     "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Student_Priya.fbx" },
            { "Rigged_Constable_Ramesh",  "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Constable_Ramesh.fbx" },
            { "Rigged_Corporate_Vikram",  "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Corporate_Vikram.fbx" },
            { "Rigged_Chhotu_Helper",     "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Chhotu_Helper.fbx" },
            { "Rigged_OldUncle_Sharma",   "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_OldUncle_Sharma.fbx" },
            { "Rigged_AutoDriver_Munna",  "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_AutoDriver_Munna.fbx" },
            { "Rigged_Doctor_Meera",      "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Doctor_Meera.fbx" },
            { "Rigged_GymBro_Kabir",      "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_GymBro_Kabir.fbx" },
            { "Rigged_Grandma_Dadi",      "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Grandma_Dadi.fbx" },
            { "Rigged_Vlogger_Saurav",    "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Vlogger_Saurav.fbx" },
            { "Rigged_VloggerWife_Ritu",  "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_VloggerWife_Ritu.fbx" },
            { "Rigged_Chef_Halwai",       "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Chef_Halwai.fbx" },
            { "Rigged_Delivery_Rider",    "Assets/_Game/Art/BlenderExports/RiggedCharacters/Rigged_Delivery_Rider.fbx" },

            // Expansion Pack Add-Ons & Extra Utensils/Stoves
            { "AddOn_Raincover_Basic",    "Assets/_Game/Art/BlenderExports/ExpansionPack/ThelaAddOns/AddOn_Raincover_Frame_Basic.fbx" },
            { "AddOn_Raincover_Advanced", "Assets/_Game/Art/BlenderExports/ExpansionPack/ThelaAddOns/AddOn_Raincover_Frame_Advanced.fbx" },
            { "AddOn_SideWing_Left",      "Assets/_Game/Art/BlenderExports/ExpansionPack/ThelaAddOns/AddOn_SideWing_Left.fbx" },
            { "AddOn_SideWing_Right",     "Assets/_Game/Art/BlenderExports/ExpansionPack/ThelaAddOns/AddOn_SideWing_Right.fbx" },
            { "AddOn_FairyLights_Jhalar", "Assets/_Game/Art/BlenderExports/ExpansionPack/ThelaAddOns/AddOn_FairyLights_Jhalar.fbx" },
            { "AddOn_Bunting_Flags",      "Assets/_Game/Art/BlenderExports/ExpansionPack/ThelaAddOns/AddOn_Bunting_Flags.fbx" },
            { "AddOn_Diya_CornerBracket", "Assets/_Game/Art/BlenderExports/ExpansionPack/ThelaAddOns/AddOn_Diya_CornerBracket.fbx" },
            { "Utensil_Plate_Small",      "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Utensil_Plate_Steel_Small.fbx" },
            { "Utensil_Plate_Large",      "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Utensil_Plate_Steel_Large.fbx" },
            { "Utensil_Tiffin_3Tier",     "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Utensil_Tiffin_3Tier.fbx" },
            { "Utensil_Tiffin_4Tier",     "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Utensil_Tiffin_4Tier.fbx" },
            { "Utensil_Dabba_Small",      "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Utensil_Dabba_Small.fbx" },
            { "Utensil_Dabba_Medium",     "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Utensil_Dabba_Medium.fbx" },
            { "Utensil_Dabba_Large",      "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Utensil_Dabba_Large.fbx" },
            { "GasStove_1Burner",         "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Appliance_GasStove_1Burner.fbx" },
            { "GasStove_2Burner",         "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Appliance_GasStove_2Burner.fbx" },
            { "GasStove_4Burner",         "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Appliance_GasStove_4Burner.fbx" },
            { "GasStove_5Burner",         "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Appliance_GasStove_5Burner.fbx" },
            { "EmptyDisplayCase_Small",   "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Case_Empty_Display_Small.fbx" },
            { "EmptyDisplayCase_Large",   "Assets/_Game/Art/BlenderExports/ExpansionPack/Utensils/Case_Empty_Display_Large.fbx" },

            // Sprint 2 Props (blank Chalkboard, UsedGlass Crate, ON/OFF bulbs, Brass Bell, Ketli V2)
            { "Prop_UsedGlass_Crate",     "Assets/_Game/Art/BlenderExports/Sprint2Props/Prop_UsedGlass_Crate.fbx" },
            { "Prop_Bulb_Warm_ON",        "Assets/_Game/Art/BlenderExports/Sprint2Props/Prop_Bulb_Warm_ON.fbx" },
            { "Prop_Bulb_Warm_OFF",       "Assets/_Game/Art/BlenderExports/Sprint2Props/Prop_Bulb_Warm_OFF.fbx" },
            { "Prop_BrassBell_Counter",   "Assets/_Game/Art/BlenderExports/Sprint2Props/Prop_BrassBell_Counter.fbx" },
            { "Prop_Ketli_Thermos_V2",    "Assets/_Game/Art/BlenderExports/Sprint2Props/Prop_Ketli_Thermos_V2.fbx" },

            // Street Life Surprise Pack (BlenderSource/street_life_pack_master.blend)
            { "Char_IndieDog_Standing",   "Assets/_Game/Art/BlenderExports/StreetLifePack/Char_IndieDog_Standing.fbx" },
            { "Env_StreetBench_Desi",     "Assets/_Game/Art/BlenderExports/StreetLifePack/Env_StreetBench_Desi.fbx" },
            { "Prop_Chalkboard_ChaiMenu", "Assets/_Game/Art/BlenderExports/StreetLifePack/Prop_Chalkboard_ChaiMenu.fbx" },
            { "Env_Planter_Marigold",     "Assets/_Game/Art/BlenderExports/StreetLifePack/Env_Planter_Marigold.fbx" },
            { "Env_PostBox_Red",          "Assets/_Game/Art/BlenderExports/StreetLifePack/Env_PostBox_Red.fbx" },
            { "Prop_DoodhCan_Milk",       "Assets/_Game/Art/BlenderExports/StreetLifePack/Prop_DoodhCan_Milk.fbx" },
            { "Prop_Cycle_Desi",          "Assets/_Game/Art/BlenderExports/StreetLifePack/Prop_Cycle_Desi.fbx" },
            { "Env_Overhead_FairLights_Span", "Assets/_Game/Art/BlenderExports/StreetLifePack/Env_Overhead_FairLights_Span.fbx" },

            // Core Ingredients (open filled dabbe & fresh spices)
            { "Ing_ChaiPatti",            "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Dabba_ChaiPatti.fbx" },
            { "Ing_Sugar",                "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Dabba_Sugar.fbx" },
            { "Ing_Gud",                  "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Dabba_Gud_Jaggery.fbx" },
            { "Ing_KaliMirch",            "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Dabba_KaliMirch.fbx" },
            { "Ing_Adrak",                "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Adrak_GingerRoot.fbx" },
            { "Ing_Elaichi",              "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Elaichi_CardamomPods.fbx" },
            { "Ing_MilkPouch",            "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Milk_PouchAndGlass.fbx" },
            { "Ing_Nimbu",                "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Nimbu_Lemons.fbx" },
            { "Ing_Biscuits",             "Assets/_Game/Art/BlenderExports/CoreAssets/CoreIngredients/Ing_Biscuits_ParleG.fbx" },

            // Core Thelas
            { "Thela_Basic",          "Assets/_Game/Art/BlenderExports/CoreAssets/CoreThelas/Thela_Basic_Chai.fbx" },
            { "Thela_Starter",        "Assets/_Game/Art/BlenderExports/CoreAssets/CoreThelas/Thela_Chatai_Starter.fbx" },
            { "Thela_Flagship",       "Assets/_Game/Art/BlenderExports/CoreAssets/CoreThelas/Thela_Flagship_Advanced.fbx" },

            // Core Characters
            { "Char_Aunty",           "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCharacters/Char_NPC_Aunty_F.fbx" },
            { "Char_Commuter",        "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCharacters/Char_NPC_Commuter_M.fbx" },
            { "Char_DeliveryRider",   "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCharacters/Char_NPC_DeliveryRider.fbx" },
            { "Char_Student",         "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCharacters/Char_NPC_Student_M.fbx" },

            // Core Cooking & Vessels
            { "Cup_CuttingGlass",     "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Cup_CuttingGlass_Fluted.fbx" },
            { "Cup_Kulhad",           "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Cup_Kulhad_Terracotta.fbx" },
            { "Cup_Paper",            "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Cup_Paper_Disposable.fbx" },
            { "FoodCase_BreadPakoda", "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Food_DisplayCase_BreadPakoda.fbx" },
            { "FoodCase_Jalebi",      "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Food_DisplayCase_Jalebi.fbx" },
            { "FoodCase_Poha",        "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Food_DisplayCase_Poha.fbx" },
            { "FoodCase_Samosa",      "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Food_DisplayCase_Samosa.fbx" },
            { "GasCylinder",          "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Prop_GasCylinder_LPG.fbx" },
            { "IngredientDabba",      "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Prop_IngredientDabba_Spice.fbx" },
            { "MilkJug",              "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Prop_MilkJug_Steel.fbx" },
            { "WaterJug",             "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Prop_WaterJug_Blue.fbx" },
            { "Stove_3Burner",        "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Stove_Commercial_3Burner.fbx" },
            { "MortarPestle",         "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Tool_MortarPestle_Brass.fbx" },
            { "Broom",                "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Tool_PhoolJhaadu_Broom.fbx" },
            { "ServingTray",          "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Tool_ServingTray_Brass.fbx" },
            { "TeaSpoon",             "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Tool_TeaSpoon_Brass.fbx" },
            { "WaterPipe",            "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Tool_WaterPipe_Hose.fbx" },
            { "Kadhai",               "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Vessel_Kadhai_Iron.fbx" },
            { "Patila",               "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Vessel_Patila_Chai.fbx" },
            { "PressureCooker",       "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Vessel_PressureCooker.fbx" },
            { "Tawa",                 "Assets/_Game/Art/BlenderExports/CoreAssets/CoreCooking/Vessel_Tawa_Pan.fbx" },

            // Core Furniture & World
            { "Building_CornerA",     "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Env_Building_CornerShop_A.fbx" },
            { "Building_CornerB",     "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Env_Building_CornerShop_B.fbx" },
            { "BusStop",              "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Env_BusStop_Shelter.fbx" },
            { "CrossroadsSign",       "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Env_Crossroads_Signpost.fbx" },
            { "NeemTree",             "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Env_NeemTree.fbx" },
            { "StreetLamp",           "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Env_StreetLamp.fbx" },
            { "FoldingChair",         "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Furn_FoldingChair_Blue.fbx" },
            { "PlasticStool",         "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Furn_PlasticStool_Red.fbx" },
            { "WoodenTable",          "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Furn_WoodenTable_Small.fbx" },
            { "Dustbin",              "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Prop_Dustbin_Blue.fbx" },
            { "AutoRickshaw",         "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Vehicle_AutoRickshaw.fbx" },
            { "DeliveryScooter",      "Assets/_Game/Art/BlenderExports/CoreAssets/CoreFurnitureAndWorld/Vehicle_DeliveryScooter.fbx" },

            // Roadmap: ChaiTools
            { "CashNoteJar",          "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_CashNoteJar.fbx" },
            { "Chutney_Imli",         "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_ChutneyBottle_Imli.fbx" },
            { "Chutney_Mint",         "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_ChutneyBottle_Mint.fbx" },
            { "DisplayCase_Empty",    "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_DisplayCase_Empty.fbx" },
            { "Gamchha",              "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_Gamchha_Cloth.fbx" },
            { "Ketli",                "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_Ketli_Thermos.fbx" },
            { "NimbuPaaniMixer",      "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_NimbuPaani_Mixer.fbx" },
            { "Sharbat_Rose",         "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_SharbatBottle_Rose.fbx" },
            { "UPI_Soundbox",         "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_UPI_QRSoundbox.fbx" },
            { "WaterBucket",          "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_WaterBucket_Steel.fbx" },
            { "WaterPurifier",        "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Prop_WaterPurifier_Tank.fbx" },
            { "Channi",               "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Tool_Channi_Strainer.fbx" },
            { "Lighter_Brass",        "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Tool_Lighter_BrassWindproof.fbx" },
            { "Lighter_LongNozzle",   "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Tool_Lighter_LongNozzle.fbx" },
            { "Lighter_Matchbox",     "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Tool_Lighter_Matchbox.fbx" },
            { "Lighter_Piezo",        "Assets/_Game/Art/BlenderExports/RoadmapAssets/ChaiTools/Tool_Lighter_Piezo.fbx" },

            // Roadmap: Characters
            { "Char_Chhotu",          "Assets/_Game/Art/BlenderExports/RoadmapAssets/Characters/Char_Chhotu_Helper.fbx" },
            { "Char_Constable",       "Assets/_Game/Art/BlenderExports/RoadmapAssets/Characters/Char_Constable_NPC.fbx" },
            { "Char_CorporateExec",   "Assets/_Game/Art/BlenderExports/RoadmapAssets/Characters/Char_Corporate_Exec.fbx" },
            { "Char_VloggerGuy",      "Assets/_Game/Art/BlenderExports/RoadmapAssets/Characters/Char_Vlogger_Guy.fbx" },
            { "Char_VloggerWife",     "Assets/_Game/Art/BlenderExports/RoadmapAssets/Characters/Char_Vlogger_Wife.fbx" },

            // Roadmap: LargeEquipment & Vehicles
            { "Raincover_Flagship",   "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Cosmetic_Raincover_Flagship.fbx" },
            { "Raincover_Starter",    "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Cosmetic_Raincover_Starter.fbx" },
            { "Dishwasher_Large",     "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Equip_Dishwasher_Large.fbx" },
            { "Dishwasher_Medium",    "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Equip_Dishwasher_Medium.fbx" },
            { "Dishwasher_Small",     "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Equip_Dishwasher_Small.fbx" },
            { "SpaceHeater",          "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Equip_Heater_Space.fbx" },
            { "SideWing",             "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Module_Universal_SideWing.fbx" },
            { "BannerStand",          "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Prop_BannerStand_Ad.fbx" },
            { "PatioUmbrella",        "Assets/_Game/Art/BlenderExports/RoadmapAssets/LargeEquipment/Shelter_Umbrella_Patio.fbx" },
            { "BaraatUmbrella",       "Assets/_Game/Art/BlenderExports/RoadmapAssets/VehiclesAndEvents/Prop_Baraat_Umbrella.fbx" },
            { "DroppedWallet",        "Assets/_Game/Art/BlenderExports/RoadmapAssets/VehiclesAndEvents/Prop_DroppedWallet.fbx" },
            { "CargoCycle",           "Assets/_Game/Art/BlenderExports/RoadmapAssets/VehiclesAndEvents/Vehicle_CargoCycle_Basket.fbx" },
            { "KachraGaadi",          "Assets/_Game/Art/BlenderExports/RoadmapAssets/VehiclesAndEvents/Vehicle_KachraGaadi.fbx" },

            // Imported SortThemPaws
            { "Dog_Base",             "Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_base.fbx" },
            { "Dog_Sit",              "Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_base_sit.fbx" },
            { "Dog_Sleep",            "Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_base_sleep.fbx" },
            { "Dog_Beagle",           "Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_beagle.fbx" },
            { "ChalkboardMenu",       "Assets/_Game/Art/Imported_SortThemPaws/Environment/sign_menu_chalkboard.fbx" },
            { "StreetBench",          "Assets/_Game/Art/Imported_SortThemPaws/Environment/street_bench_wood_iron.fbx" },
            { "PalmTree",             "Assets/_Game/Art/Imported_SortThemPaws/Environment/tree_palm_tropical.fbx" },
            { "CityBicycle",          "Assets/_Game/Art/Imported_SortThemPaws/Environment/vehicle_bicycle_city.fbx" },
            { "Scooter_Delivery",     "Assets/_Game/Art/Imported_SortThemPaws/Environment/vehicle_scooter_delivery.fbx" },
            { "AutoRickshaw_Alt",     "Assets/_Game/Art/Imported_SortThemPaws/Environment/veh_spec_rickshaw_auto_tuk_tuk.fbx" },
            { "CycleRickshaw",        "Assets/_Game/Art/Imported_SortThemPaws/Environment/veh_spec_rickshaw_cycle_pedicab.fbx" },
            { "RainPuddle",           "Assets/_Game/Art/Imported_SortThemPaws/Environment/water_rain_puddle_flat.fbx" },
            { "Stockpot_Steel",       "Assets/_Game/Art/Imported_SortThemPaws/Food/app_stockpot_stainless_soup.fbx" },
            { "CandyJar_Glass",       "Assets/_Game/Art/Imported_SortThemPaws/Food/sweet_candy_jar_glass.fbx" },
            { "Lantern_Tin",          "Assets/_Game/Art/Imported_SortThemPaws/Props/hol_aut_lantern_rustic_tin_punched.fbx" },
            { "Bucket_Plastic",       "Assets/_Game/Art/Imported_SortThemPaws/Props/home_util_bucket_plastic_carry_handle.fbx" },
            { "Boombox",              "Assets/_Game/Art/Imported_SortThemPaws/Props/mus_ret_boombox_ghetto_blaster_twin.fbx" },
            { "Radio_Retro",          "Assets/_Game/Art/Imported_SortThemPaws/Props/mus_ret_transistor_radio_leather_handle.fbx" },
            { "StorefrontAwning",     "Assets/_Game/Art/Imported_SortThemPaws/Props/sign_awning_storefront.fbx" }
        };

        /// <summary>
        /// Resolves a catalog key to its verified FBX path, or returns the input unchanged if already a path.
        /// </summary>
        public static string ResolvePath(string keyOrPath)
        {
            if (string.IsNullOrEmpty(keyOrPath)) return null;
            if (AssetCatalog.TryGetValue(keyOrPath, out string mapped))
                return mapped;
            return keyOrPath;
        }

        /// <summary>
        /// Loads an FBX prefab in the Unity Editor via AssetDatabase, with a safe graceful null fallback at runtime.
        /// </summary>
        public static GameObject LoadModelAsset(string fbxRelativePath)
        {
            string resolved = ResolvePath(fbxRelativePath);
            if (string.IsNullOrEmpty(resolved)) return null;

#if UNITY_EDITOR
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(resolved);
            if (asset != null) return asset;
#endif
            // Graceful runtime fallback if a model is also mirrored under Resources/BlenderModels/
            string fileName = System.IO.Path.GetFileNameWithoutExtension(resolved);
            if (!string.IsNullOrEmpty(fileName))
                return Resources.Load<GameObject>($"BlenderModels/{fileName}");

            return null;
        }

        /// <summary>
        /// Convenience wrapper that looks up an asset by key in AssetCatalog and attaches it cleanly.
        /// </summary>
        public static GameObject TryAttachByKey(
            GameObject target,
            string catalogKey,
            Vector3 localOffset,
            Vector3 localEuler,
            float targetHeightOrWidth,
            bool fitByHeight = true,
            bool disablePrimitiveRenderers = true,
            bool centerXZ = true)
        {
            string path = ResolvePath(catalogKey);
            if (string.IsNullOrEmpty(path)) return null;
            return AttachVisualModel(target, path, localOffset, localEuler, targetHeightOrWidth, fitByHeight, disablePrimitiveRenderers, centerXZ);
        }

        /// <summary>
        /// Attaches a visual-only FBX model under a "VisualModel" container child on target.
        /// Auto-normalizes scale to targetHeightOrWidth, grounds its bottom at localOffset.y,
        /// strips colliders from the visual-only hierarchy, and optionally disables primitive MeshRenderers.
        /// </summary>
        public static GameObject AttachVisualModel(
            GameObject target,
            string fbxRelativePath,
            Vector3 localOffset,
            Vector3 localEuler,
            float targetHeightOrWidth,
            bool fitByHeight = true,
            bool disablePrimitiveRenderers = true,
            bool centerXZ = true)
        {
            if (target == null || string.IsNullOrEmpty(fbxRelativePath))
                return null;

            GameObject prefab = LoadModelAsset(fbxRelativePath);
            if (prefab == null)
                return null;

            // Reuse or create the "VisualModel" container
            Transform container = target.transform.Find(VisualContainerName);
            if (container == null)
            {
                var containerGo = new GameObject(VisualContainerName);
                containerGo.transform.SetParent(target.transform, false);
                container = containerGo.transform;
            }
            else
            {
                for (int i = container.childCount - 1; i >= 0; i--)
                {
                    var ch = container.GetChild(i).gameObject;
#if UNITY_EDITOR
                    if (!Application.isPlaying) Object.DestroyImmediate(ch);
                    else Object.Destroy(ch);
#else
                    Object.Destroy(ch);
#endif
                }
            }

            container.localPosition = Vector3.zero;
            container.localRotation = Quaternion.identity;
            container.localScale = Vector3.one;

            GameObject instance;
#if UNITY_EDITOR
            if (!Application.isPlaying)
                instance = PrefabUtility.InstantiatePrefab(prefab, container) as GameObject ?? Object.Instantiate(prefab, container);
            else
                instance = Object.Instantiate(prefab, container);
#else
            instance = Object.Instantiate(prefab, container);
#endif
            instance.name = prefab.name;
            instance.transform.localPosition = Vector3.zero;
            // Preserve the FBX prefab's own baked Z-up -> Y-up import rotation!
            instance.transform.localRotation = Quaternion.Euler(localEuler) * prefab.transform.localRotation;
            instance.transform.localScale = Vector3.one;

            // Strip any colliders from visual-only hierarchy so parent physics/interactables stay intact
            var colliders = instance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) Object.DestroyImmediate(colliders[i]);
                else Object.Destroy(colliders[i]);
#else
                Object.Destroy(colliders[i]);
#endif
            }

            // Compute combined local-space bounds (relative to container) to scale and ground accurately
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0 && targetHeightOrWidth > 0.0001f)
            {
                Bounds combined = CalculateLocalBounds(container, renderers);
                float metric = fitByHeight
                    ? combined.size.y
                    : Mathf.Max(combined.size.x, combined.size.z);

                if (metric > 0.0001f)
                {
                    float scaleFactor = targetHeightOrWidth / metric;
                    instance.transform.localScale = Vector3.one * scaleFactor;
                    // Recompute bounds after scaling for exact grounding
                    combined = CalculateLocalBounds(container, renderers);
                }

                // Ground bottom (min.y) cleanly at localOffset.y; optionally preserve native X/Z pivot (e.g., Patila bowl center!)
                Vector3 shift = new Vector3(
                    centerXZ ? (localOffset.x - combined.center.x) : localOffset.x,
                    localOffset.y - combined.min.y,
                    centerXZ ? (localOffset.z - combined.center.z) : localOffset.z);
                instance.transform.localPosition += shift;
            }
            else
            {
                instance.transform.localPosition = localOffset;
            }

            if (disablePrimitiveRenderers)
                DisablePlaceholderRenderers(target.transform, container);

            return instance;
        }

        private static Bounds CalculateLocalBounds(Transform space, Renderer[] renderers)
        {
            bool hasBounds = false;
            Bounds result = new Bounds(Vector3.zero, Vector3.zero);
            Matrix4x4 worldToLocal = space.worldToLocalMatrix;

            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                Bounds b = r.bounds;
                Vector3 c = b.center;
                Vector3 e = b.extents;

                // Transform all 8 corners into container local space
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = c + new Vector3(e.x * sx, e.y * sy, e.z * sz);
                            Vector3 localCorner = worldToLocal.MultiplyPoint3x4(corner);
                            if (!hasBounds)
                            {
                                result = new Bounds(localCorner, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                result.Encapsulate(localCorner);
                            }
                        }
                    }
                }
            }

            return result;
        }

        private static void DisablePlaceholderRenderers(Transform root, Transform visualContainer)
        {
            var mrs = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < mrs.Length; i++)
            {
                var mr = mrs[i];
                if (mr == null) continue;
                if (mr.transform == visualContainer || mr.transform.IsChildOf(visualContainer))
                    continue;
                mr.enabled = false;
            }
        }
    }
}
