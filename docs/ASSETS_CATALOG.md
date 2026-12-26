# Ek Cup Aur — Master Assets Catalog

> **Project:** `ChaiThelaPrototype` (Unity 6 URP, Stylized *"Chai Dusk"* palette)
> **Updated:** 2026-12-25
> **Scope:** Complete inventory of (1) Procedural Unity runtime/editor meshes, (2) Blender mid-poly source generators, (3) Curated imported `Sort Them Paws` FBX library (`24` assets, unified `palette.png`), (4) Newly authored `gen_expansion_assets.py` (`12` priority Indian street props), and (5) Prioritized roadmap of future detailed assets.

---

## Visual Highlights & Reference Previews

### Sort Them Paws Curated Library Packs

| Dogs (Mascots & Street Pups) | Food & Produce | Urban & Street | Vehicles & Rickshaws |
| :---: | :---: | :---: | :---: |
| ![Dog Base](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_dog_base.png) | ![Food Pack](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_food_pack.png) | ![Urban Pack](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_urban_pack.png) | ![Vehicles Pack](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_vehicles_pack.png) |

| Music & Retro Audio | Nature & Monsoon | Tools & Utility | Batch 2 Dogs |
| :---: | :---: | :---: | :---: |
| ![Music Pack](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_music_pack.png) | ![Nature Pack](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_nature_pack.png) | ![Tools Pack](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_tools_pack.png) | ![Batch 2 Dogs](../Assets/_Game/Art/Imported_SortThemPaws/Previews/preview_batch2_dogs.png) |

### Sample Curated Asset Thumbnails

| Sitting Street Dog | Auto-Rickshaw (Tuk-Tuk) | Cycle Rickshaw | Transistor Radio | Tin Lantern | Glass Candy Jar |
| :---: | :---: | :---: | :---: | :---: | :---: |
| ![dog_base_sit](../Assets/_Game/Art/Imported_SortThemPaws/Previews/dog_base_sit.png) | ![auto_tuk_tuk](../Assets/_Game/Art/Imported_SortThemPaws/Previews/veh_spec_rickshaw_auto_tuk_tuk.png) | ![cycle_pedicab](../Assets/_Game/Art/Imported_SortThemPaws/Previews/veh_spec_rickshaw_cycle_pedicab.png) | ![transistor_radio](../Assets/_Game/Art/Imported_SortThemPaws/Previews/mus_ret_transistor_radio_leather_handle.png) | ![tin_lantern](../Assets/_Game/Art/Imported_SortThemPaws/Previews/hol_aut_lantern_rustic_tin_punched.png) | ![candy_jar](../Assets/_Game/Art/Imported_SortThemPaws/Previews/sweet_candy_jar_glass.png) |

> **Art-Direction Note:** Visual inspection confirms the `Sort Them Paws` pack shares a single cohesive low-poly faceted palette (`palette.png`, MD5 `934B3C0B09DD251FC3054C2EF3BDD4BA`). The dogs and radio are charming right out of the box for foreground/cameo props; `veh_spec_rickshaw_auto_tuk_tuk` and `veh_spec_rickshaw_cycle_pedicab` are ultra-low-poly blockout silhouettes best suited for **background street traffic / distant dressing** until upgraded with mid-poly Blender hero models.

---

## 1. Curated Imported FBX Assets (`Sort Them Paws`)

Destination root: `Assets/_Game/Art/Imported_SortThemPaws/`
Source root: `D:\Antigravity Projects\Sort Them Paws - Blender\`
Total FBX count: **24** (`698.5 KB` total FBX geometry; `16.2 MB` total folder incl. showcase PNGs, 24 studio thumbnails, and `palette.png`).
No sci-fi, fantasy, medieval, or nautical packs were included.

### Unified Texture & Previews
- `palette.png` ← `exports/palette.png` (2,409 B, shared identically across all 12 general asset packs and main exports)
- `Previews/*.png` ← 24 matching studio thumbnails + 8 pack showcase PNGs

### `Animals/` (4 FBX)

| File | Source Path (relative to Sort Them Paws root) | Size | Role / Why It Fits **Ek Cup Aur** |
| :--- | :--- | ---: | :--- |
| [dog_base.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_base.fbx) | `exports/dogs/dog_base.fbx` | 55.9 KB | Cute standing stylized pup — cozy Indian pariah street-dog mascot wandering near the tapri |
| [dog_base_sit.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_base_sit.fbx) | `exports/dogs/dog_base_sit.fbx` | 65.9 KB | Sitting dog patiently waiting by the counter for a Parle-G biscuit |
| [dog_base_sleep.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_base_sleep.fbx) | `exports/dogs/dog_base_sleep.fbx` | 69.0 KB | Curled-up napping street dog tucked beneath the charpai / awning shade |
| [dog_beagle.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Animals/dog_beagle.fbx) | `exports_batch2/dogs/dog_beagle.fbx` | 60.1 KB | Second coat variety (spotted brown/white) roaming the chauraha sidewalk |

### `Environment/` (8 FBX)

| File | Source Path (relative to Sort Them Paws root) | Size | Role / Why It Fits **Ek Cup Aur** |
| :--- | :--- | ---: | :--- |
| [veh_spec_rickshaw_auto_tuk_tuk.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/veh_spec_rickshaw_auto_tuk_tuk.fbx) | `general_assets/vehicles_transport/fbx/veh_spec_rickshaw_auto_tuk_tuk.fbx` | 32.8 KB | Iconic yellow/green tuk-tuk blockout — great background/distant Indian chauraha traffic |
| [veh_spec_rickshaw_cycle_pedicab.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/veh_spec_rickshaw_cycle_pedicab.fbx) | `general_assets/vehicles_transport/fbx/veh_spec_rickshaw_cycle_pedicab.fbx` | 30.3 KB | Red cycle-rickshaw silhouette — classic North Indian street vehicle for lane depth |
| [vehicle_scooter_delivery.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/vehicle_scooter_delivery.fbx) | `general_assets/urban_city/fbx/vehicle_scooter_delivery.fbx` | 26.8 KB | Delivery scooter matching `DeliveryRider.cs` (swappable visual base) |
| [vehicle_bicycle_city.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/vehicle_bicycle_city.fbx) | `general_assets/urban_city/fbx/vehicle_bicycle_city.fbx` | 27.1 KB | Parked commuter bicycle leaning near the shopfront wall |
| [street_bench_wood_iron.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/street_bench_wood_iron.fbx) | `general_assets/urban_city/fbx/street_bench_wood_iron.fbx` | 20.4 KB | Wood-and-iron sidewalk waiting bench complementing the charpai |
| [sign_menu_chalkboard.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/sign_menu_chalkboard.fbx) | `general_assets/urban_city/fbx/sign_menu_chalkboard.fbx` | 19.9 KB | A-frame menu chalkboard for daily chai rates (*Cutting ₹10, Kulhad ₹15*) |
| [tree_palm_tropical.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/tree_palm_tropical.fbx) | `general_assets/nature_outdoors/fbx/tree_palm_tropical.fbx` | 26.1 KB | Coastal/highway tropical palm backdrop contrasting with procedural neem trees |
| [water_rain_puddle_flat.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Environment/water_rain_puddle_flat.fbx) | `general_assets/nature_outdoors/fbx/water_rain_puddle_flat.fbx` | 19.5 KB | Flat stylized rain puddle for monsoon ambience along curb drains |

### `Props/` (7 FBX)

| File | Source Path (relative to Sort Them Paws root) | Size | Role / Why It Fits **Ek Cup Aur** |
| :--- | :--- | ---: | :--- |
| [mus_ret_transistor_radio_leather_handle.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Props/mus_ret_transistor_radio_leather_handle.fbx) | `general_assets/music_audio/fbx/mus_ret_transistor_radio_leather_handle.fbx` | 21.4 KB | Vintage leather-handle transistor radio for evening Bollywood tunes |
| [mus_ret_cassette_tape_compact_single.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Props/mus_ret_cassette_tape_compact_single.fbx) | `general_assets/music_audio/fbx/mus_ret_cassette_tape_compact_single.fbx` | 20.9 KB | Companion cassette tape lying next to the counter radio |
| [mus_ret_boombox_ghetto_blaster_twin.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Props/mus_ret_boombox_ghetto_blaster_twin.fbx) | `general_assets/music_audio/fbx/mus_ret_boombox_ghetto_blaster_twin.fbx` | 29.9 KB | Twin-speaker boombox upgrade tier for festive tapri atmosphere |
| [hol_aut_lantern_rustic_tin_punched.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Props/hol_aut_lantern_rustic_tin_punched.fbx) | `general_assets/seasonal_holiday/fbx/hol_aut_lantern_rustic_tin_punched.fbx` | 20.9 KB | Punched tin lantern adding warm dusk hanging-light variety |
| [home_util_bucket_plastic_carry_handle.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Props/home_util_bucket_plastic_carry_handle.fbx) | `general_assets/home_interior/fbx/home_util_bucket_plastic_carry_handle.fbx` | 20.0 KB | Plastic wash bucket for rinsing cutting glasses beside the cart |
| [constr_drum_barrel_steel.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Props/constr_drum_barrel_steel.fbx) | `general_assets/urban_city/fbx/constr_drum_barrel_steel.fbx` | 22.6 KB | Steel roadside drum barrel for alley corners / barricade dressing |
| [sign_awning_storefront.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Props/sign_awning_storefront.fbx) | `general_assets/urban_city/fbx/sign_awning_storefront.fbx` | 20.3 KB | Striped background bazaar shop awning |

### `Food/` (5 FBX)

| File | Source Path (relative to Sort Them Paws root) | Size | Role / Why It Fits **Ek Cup Aur** |
| :--- | :--- | ---: | :--- |
| [prod_fruit_basket_woven.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Food/prod_fruit_basket_woven.fbx) | `general_assets/food_restaurant/fbx/prod_fruit_basket_woven.fbx` | 20.5 KB | Woven basket for lemons, bananas, or packaged snacks |
| [prod_corn_cob_roasted.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Food/prod_corn_cob_roasted.fbx) | `general_assets/food_restaurant/fbx/prod_corn_cob_roasted.fbx` | 19.8 KB | Roasted *bhutta* corn cob — quintessential monsoon Indian street snack |
| [sweet_candy_jar_glass.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Food/sweet_candy_jar_glass.fbx) | `general_assets/food_restaurant/fbx/sweet_candy_jar_glass.fbx` | 23.8 KB | Countertop glass jar (*barni*) for *imli* candies, biscuits & *supari* |
| [app_stockpot_stainless_soup.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Food/app_stockpot_stainless_soup.fbx) | `general_assets/food_restaurant/fbx/app_stockpot_stainless_soup.fbx` | 21.0 KB | Large stainless stockpot for bulk tea/milk boiling |
| [prod_onion_red_bulb.fbx](../Assets/_Game/Art/Imported_SortThemPaws/Food/prod_onion_red_bulb.fbx) | `general_assets/food_restaurant/fbx/prod_onion_red_bulb.fbx` | 20.4 KB | Red onion prep garnish for poha & samosa stalls |

---

## 2. Existing Unity Procedural Assets (`Assets/_Game/Scripts/`)

All runtime/editor procedural meshes are generated cleanly in C# with `AssetScaleSpec.cs` metric dimensions and `GamePalette.cs` *"Chai Dusk"* materials.

| Script | Asset / Builder Method | Notes |
| :--- | :--- | :--- |
| `Core/ProceduralMeshFactory.cs` | `CreateKulhadMesh` | Lathe-turned terracotta kulhad cup |
| | `CreateCuttingGlassMesh` | Fluted cutting-chai glass |
| | `CreatePaperCupMesh` | Tapered paper tea cup |
| | `CreatePatilaMesh` | Cooking patila vessel |
| | `CreateGasCylinderMesh` | Red LPG domestic cylinder |
| | `CreateDabbaMesh` | Parameterized masala spice dabba |
| | `CreateMilkJugMesh` | Dairy dolchi milk jug |
| | `CreateStoolTopMesh` | Molded round plastic stool seat |
| | `CreateLanternMesh` | Classic hanging lantern body |
| | `CreateSamosaMesh` | Triangular samosa pastry |
| | `CreateScallopedAwningMesh` | Arched scalloped fabric awning |
| | `BuildSpokedWheel` | Spoked cart wheel (rim + hub + spokes) |
| | `BuildStylizedNpc` | Stylized NPC character (skin/outfit/hair style variants) |
| `Core/ExpandedThelaAssets.cs` | `BuildBigThela` | Larger upgraded multi-bay chai cart |
| | `BuildChataiMat` | Woven striped floor seating mat |
| `Core/ExpandedFurnitureLights.cs` | `BuildFoldingChair` | Classic Indian metal/slat folding chair |
| | `BuildCharpaiBench` | Rope-woven wooden charpai seating bench |
| | `BuildHurricaneLamp` | Vintage kerosene hurricane lantern |
| | `BuildClayDiya` | Festive terracotta oil lamp (*diya*) |
| | `BuildSmartphone` | In-game vendor smartphone prop |
| `Core/ExpandedUtensilsFoodClothes.cs` | `BuildKettle` | Aluminum tapri kettle |
| | `BuildSteelTumbler` | Stainless steel tumbler |
| | `BuildLadleAndStrainer` | Serving ladle & tea strainer (*channi*) |
| | `BuildStreetFoodSpread` | Assorted street snacks counter spread |
| | `AttachVendorClothes` | Modular vendor outfit attachments |
| `AdvancedThela/AdvancedThelaBuilder.cs` | `BuildAdvancedThela` | Hero modular cart: 10-spoke wheels, mudguards, slatted underside cabinet & doors, interior props, supply crate, main deck & service ledge, hanging utensil rail, side resting rack, 3-tier display shelves, arched striped canopy (`CreateSolidArchedCanopyMesh` + `CreateStripedCanopyTexture`), marigold garland, brass signboard & UI canvas |
| `AdvancedThela/StoveAndCookware.cs` | `StoveTierCatalog` | Buyable multi-burner stove tiers (1–5 burners) |
| | `CookwareVisualFactory.BuildPatila` | Patila cookware + soft steam FX |
| | `CookwareVisualFactory.BuildKadhai` | Deep iron/steel frying *kadhai* + steam FX |
| | `CookwareVisualFactory.BuildPressureCooker` | Whistle pressure cooker + steam FX |
| | `CookwareVisualFactory.BuildTawaPan` | Flat cast-iron *tawa* griddle + steam FX |
| `AdvancedThela/FoodDisplayCases.cs` | `DisplayCaseCatalog` / `FoodCaseFactory` | Glass vitrine cases with trapezoid glass (`CreateTrapezoidGlassMesh`) for: Samosas (`PopulateSamosas`), Poha (`PopulatePoha`), Bread Pakodas (`PopulateBreadPakodas` + `CreateBreadPakodaMesh`), and Jalebis (`PopulateJalebis` + `CreateJalebiSpiralMesh`) |
| `World/IndianStreetGenerator.cs` | `BuildChauraha` | Full intersection road, curbs & sidewalks |
| | `BuildRowBuildings` | Painted Indian bazaar row buildings with signage |
| | `BuildStreetLamp` | Iron street lamp post (optional dusk point light) |
| | `BuildNeemTree` | Stylized roadside neem tree |
| | `BuildAutoRickshaw` | Procedural chauraha auto-rickshaw |
| | `BuildBusStop` | Roadside bus shelter |

---

## 3. Existing Blender Mid-Poly Scripts (`Assets/_Game/Art/BlenderSource/scripts/`)

Shared core: `asset_scale_spec.py` (single source of truth mirroring `AssetScaleSpec.cs` & `GamePalette.cs`, plus context-free `bmesh` utilities, `join_objects_into_mesh`, `export_asset_fbx`) and `export_all_and_render.py` (batch exporter & studio preview renderer).

| Script | Asset Name(s) |
| :--- | :--- |
| `gen_thele.py` | `Thela_Small`, `Thela_Big`, `Cosmetic_Awning_Striped`, `Cosmetic_Lights_WarmBulbs`, `Cosmetic_Lights_DiwaliJhalar`, `Cosmetic_Garland_Marigold` (incl. nimbu-mirchi), `Cosmetic_Signboard`, `Cosmetic_GlassShowcase`, `Cosmetic_BrassBell_Radio` |
| `gen_furniture_and_lights.py` | `Furn_PlasticStool`, `Furn_FoldingChair`, `Furn_TeaTable`, `Furn_CharpaiBench`, `Lamp_BrassLantern`, `Lamp_Hurricane`, `Lamp_ClayDiya`, `Prop_Dustbin`, `Prop_Chatai_Mat`, `Prop_Smartphone` |
| `gen_utensils_and_food.py` | `Cup_Kulhad`, `Cup_CuttingGlass`, `Cup_Paper`, `Cup_SteelTumbler`, `Prop_Saucer`, `Prop_ChaiPatila` (separate child `ChaiLiquid`), `Prop_Kettle_Aluminum`, `Prop_MilkJug`, `Prop_WaterJug`, `Prop_Stove_Gas`, `Prop_GasCylinder`, `Prop_Spoon_Tea`, `Prop_Ladle_Chai`, `Prop_Strainer_Channi`, `Prop_Tongs_Chimta`, `Prop_MortarPestle`, `Dabba_ChaiPatti`, `Dabba_Sugar`, `Dabba_Adrak`, `Dabba_Elaichi`, `Dabba_KaliMirch`, `Prop_SamosaPlate`, `Prop_BreadPakoda`, `Prop_BunMaska`, `Prop_PohaBowl`, `Prop_ChutneyBottle_Green`, `Prop_ChutneyBottle_Tamarind`, `Tool_Jhaadu_Broom`, `Tool_WaterPipe` |
| `gen_characters_and_clothes.py` | `Char_Vendor`, `NPC_Commuter`, `NPC_Aunty`, `NPC_Student`, `Cloth_Gamchha`, `Cloth_Apron`, `Cloth_NehruJacket`, `Cloth_GandhiTopi`, `Cloth_FlatCap`, `Cloth_Wristwatch`, `Cloth_Satchel` |

---

## 4. NEW Blender Expansion Script (`gen_expansion_assets.py`)

Path: [gen_expansion_assets.py](../Assets/_Game/Art/BlenderSource/scripts/gen_expansion_assets.py)
Collection: `Expansion_Props` · Syntax check: `python -m py_compile` **PASS**
Strictly follows `asset_scale_spec.py` conventions (1 BU = 1 m, Z-up, front `-Y`, bottom-center origins, zero `read_factory_settings()`, pure `bmesh` + `join_objects_into_mesh`). Ready to export to FBX as soon as Blender is reconnected.

| # | Asset Name | Key Geometric Details |
| :-: | :--- | :--- |
| 1 | `Prop_BiscuitPack_ParleG` | Golden glucose biscuit wrapper, red stripe band, medallion & crimped foil end seals + 4 loose docked biscuits |
| 2 | `Prop_NewspaperBundle` | 6 stacked jittered broadsheets with masthead & photo blocks, bound with crossed jute *sutli* twine & bow knot |
| 3 | `Prop_Matka_Terracotta_Ladle` | Hand-thrown round clay water pot on coiled rope *indhuni* ring, brass front tap spigot, wooden lid & leaning brass ladle |
| 4 | `Prop_Dona_SamosaChutney` | Fluted stitched dry sal-leaf bowl with bamboo pins, 2 puffed triangular samosas, green/tamarind chutneys & 2 green chilies |
| 5 | `Prop_TiffinCarrier_Steel` | 4-tier Mumbai *dabbawala* stainless tiffin with color-coded bands, vertical clamp arms, brass latch pins & arched wooden-grip handle |
| 6 | `Lamp_EmergencyLantern_LED` | Boxy vermilion rechargeable lantern with front switch plate, dual glowing LED tubes behind acrylic diffuser & folding handle |
| 7 | `Prop_Tarpaulin_RainSheet` | Rippled 1.8m × 1.15m royal-blue monsoon plastic *tirpal* with brass corner eyelets & coiled guy-ropes |
| 8 | `Sign_RoadsideMilestone` | Iconic Indian PWD domed yellow-and-white concrete km milestone with stenciled border strips & red plinth stripe |
| 9 | `Prop_BucketAndMug_Steel` | Ribbed stainless tapri wash *balti* with tilted wood-grip bail, soapy water disc & companion blue plastic *magga* mug |
| 10 | `Prop_BananaBunch_Hanging` | 2-tier arched cluster of 9 ripe bananas with brown tips, curved central stalk & brass canopy S-hook |
| 11 | `Prop_SnackStrip_Hanging` | Hanging vertical ribbon of 6 puffed red/green/orange foil *namkeen* packets with crimped seals & top brass peg hook |
| 12 | `Prop_ChhotuApron_Hooked` | Draped teal-and-marigold helper waist apron with kangaroo coin pocket, hanging side ties & neck loop on a brass wall peg |

---

## 5. Prioritized Roadmap — Detailed Assets Still Needed

| Priority | Asset | Category | Why It Elevates **Ek Cup Aur** |
| :---: | :--- | :--- | :--- |
| **P0** | Stray Cow / Buffalo (*Gai*) | Ambient Life | Unmistakable Indian chauraha silhouette — gently sauntering or resting across the road |
| **P0** | Pigeon Flock (*Kabootar*) | Ambient Life | Animated pecking/fluttering birds around crumbs & bus stop |
| **P0** | Hero Auto-Rickshaw (w/ detailed interior) | Hero Vehicle | Upgrades the procedural box rickshaw & ultra-low-poly tuk-tuk blockout with meter, handlebar, curtain, cushion & Hindi bumper motto |
| **P0** | Chai Tapri Shuttered Shopfront | Environment | Corrugated rolling steel shutter (open/half-down/closed states for day-night cycle!) |
| **P1** | Monsoon Golf/Stick Umbrella | Weather Prop | Held by customers or clamped onto thela corner during rain events |
| **P1** | Petromax / Gas Pressure Lantern | Lighting | Iconic hissed warm-white tapri upgrade above hurricane lamp |
| **P1** | Sugarcane Juice Machine (*Ganna Ras*) | Expansion Cart | Adjacent rival/unlockable drink station with spinning brass rollers & lemon tray |
| **P1** | Nimbu-Paani / Soda Pushcart | Expansion Cart | Ice-block box, stacked syrup bottles, hand-squeezer & soda opener |
| **P1** | Bollywood Cassette Radio (mid-poly hero) | Interactive Prop | Replaces low-poly imported blockout with tactile cassette deck, analog dial & sticker wear |
| **P2** | Train Platform Cement Bench | Environment | Alternative biome landmark (railway station chai stall level!) |
| **P2** | Roadside Pan/Gutkha Kiosk (*Gumti*) | Environment | Colorful neighboring street stall for chauraha density |
| **P2** | Overhead Tangled Utility Wires & Junction Box | Environment | Subtle authentic Indian skyline framing at dusk |
| **P2** | Brass *Samovar* / Large Samobar Kettle | Upgrade Vessel | High-capacity endgame tea dispenser |
| **P2** | Poha/Pakora Serving *Thali* + Newspaper Cone (*Thonga*) | Food Prop | Additional take-away street snack packaging variants |
| **P2** | *Chhotu* Helper Character (rigged/swappable) | Character | Junior stall assistant NPC wearing `Prop_ChhotuApron_Hooked` |
| **P3** | Painted *Horn OK Please* Delivery Tempo | Traffic | Hero background truck passing the chauraha intersection |
| **P3** | Roadside Shrine / Banyan Tree *Chabutra* | Landmark | Warm storytelling corner with hanging bells and marigold petals |


---

## Live Blender Generated Roadmap Assets (`36` QA-Passed `.fbx` Assets)

> Generated directly in **Blender 5.3.1** via `blender-asset-generator` and independently signed off **`PASS`** by `blender-asset-qa-checker` after a visual polish pass.
>
> **Master `.blend`:** `Assets/_Game/Art/BlenderSource/roadmap_assets_master.blend`
> **Export Root:** `Assets/_Game/Art/BlenderExports/RoadmapAssets/` (Unity Y-up `.fbx`, bottom-center pivot `z = 0.0`, "Chai Dusk" Principled BSDF materials)

### Studio Showcase Renders
- Batch 1 — Tools, Appliances & Vessels: `asset_previews/qa_batch1_tools.png`
- Batch 2 — Dishwashers, Shelters, Raincovers & Expansion: `asset_previews/qa_batch2_equipment.png`
- Batch 3 — Vehicles & Event Props: `asset_previews/qa_batch3_vehicles_events.png`
- Batch 4 — New Roadmap Characters: `asset_previews/qa_batch4_characters.png`

### Asset Inventory (`36` Exported `.fbx` Files)

| Category | Count | Assets |
|---|---:|---|
| **`ChaiTools/`** | 18 | `Tool_Channi_Strainer`, `Dish_BunMaska_Plate`, `Prop_ChutneyBottle_Mint`, `Prop_ChutneyBottle_Imli`, `Prop_Gamchha_Cloth`, `Prop_WaterPurifier_Tank`, `Prop_WaterBucket_Steel`, `Prop_Ketli_Thermos`, `Tool_Lighter_Matchbox`, `Tool_Lighter_Piezo`, `Tool_Lighter_BrassWindproof`, `Tool_Lighter_LongNozzle`, `Prop_SharbatBottle_Rose`, `Prop_NimbuPaani_Mixer`, `Prop_CashNoteJar`, `Prop_UPI_QRSoundbox`, `Prop_Agarbatti_Holder`, `Prop_DisplayCase_Empty` |
| **`LargeEquipment/`** | 9 | `Equip_Dishwasher_Small`, `Equip_Dishwasher_Medium`, `Equip_Dishwasher_Large`, `Shelter_Umbrella_Patio`, `Cosmetic_Raincover_Starter`, `Cosmetic_Raincover_Flagship`, `Module_Universal_SideWing`, `Prop_BannerStand_Ad`, `Equip_Heater_Space` |
| **`VehiclesAndEvents/`** | 4 | `Vehicle_KachraGaadi`, `Vehicle_CargoCycle_Basket`, `Prop_DroppedWallet`, `Prop_Baraat_Umbrella` |
| **`Characters/`** | 5 | `Char_Constable_NPC`, `Char_Corporate_Exec`, `Char_Vlogger_Guy`, `Char_Vlogger_Wife`, `Char_Chhotu_Helper` |


---

## Recreated Core Exclusive Game Assets (`40` QA-Passed `.fbx` Assets)

> Recreated directly in **Blender 5.3.1** via `blender-asset-generator` and signed off **`PASS`** by `blender-asset-qa-checker` (Round 2) — leaving `RoadmapAssets/` and `Imported_SortThemPaws/` untouched.
>
> **Master `.blend`:** `Assets/_Game/Art/BlenderSource/core_assets_master.blend`
> **Export Root:** `Assets/_Game/Art/BlenderExports/CoreAssets/` (Unity Y-up `.fbx`, bottom-center pivot `z = 0.0`, "Chai Dusk" Principled BSDF materials)

### Studio Showcase Renders
- Batch 1 — Starter *Chatai*, Basic *Thela* & Flagship Multi-Shelf *Thela*: `asset_previews/core_batch1_thelas.png`
- Batch 2 — Cooking Vessels, Stove, LPG, Cups, Tools & 4 Filled Display Cases: `asset_previews/core_batch2_cooking.png`
- Batch 3 — Furniture, Auto-Rickshaw, Delivery Scooter, Buildings, Neem Tree & Street Props: `asset_previews/core_batch3_world_vehicles.png`
- Batch 4 — Base Stylized NPCs (Commuter M, Aunty F, Student M, Delivery Rider): `asset_previews/core_batch4_characters.png`

| Category | Count | Assets |
|---|---:|---|
| **`CoreThelas/`** | 3 | `Thela_Chatai_Starter`, `Thela_Basic_Chai`, `Thela_Flagship_Advanced` |
| **`CoreCooking/`** | 21 | `Vessel_Patila_Chai`, `Vessel_Kadhai_Iron`, `Vessel_PressureCooker`, `Vessel_Tawa_Pan`, `Stove_Commercial_3Burner`, `Prop_GasCylinder_LPG`, `Cup_Kulhad_Terracotta`, `Cup_CuttingGlass_Fluted`, `Cup_Paper_Disposable`, `Tool_TeaSpoon_Brass`, `Tool_MortarPestle_Brass`, `Tool_ServingTray_Brass`, `Tool_PhoolJhaadu_Broom`, `Tool_WaterPipe_Hose`, `Prop_IngredientDabba_Spice`, `Prop_MilkJug_Steel`, `Prop_WaterJug_Blue`, `Food_DisplayCase_Samosa`, `Food_DisplayCase_Poha`, `Food_DisplayCase_BreadPakoda`, `Food_DisplayCase_Jalebi` |
| **`CoreFurnitureAndWorld/`** | 12 | `Furn_PlasticStool_Red`, `Furn_FoldingChair_Blue`, `Furn_WoodenTable_Small`, `Prop_Dustbin_Blue`, `Vehicle_AutoRickshaw`, `Vehicle_DeliveryScooter`, `Env_Building_CornerShop_A`, `Env_Building_CornerShop_B`, `Env_NeemTree`, `Env_StreetLamp`, `Env_BusStop_Shelter`, `Env_Crossroads_Signpost` |
| **`CoreCharacters/`** | 4 | `Char_NPC_Commuter_M`, `Char_NPC_Aunty_F`, `Char_NPC_Student_M`, `Char_NPC_DeliveryRider` |


---

## Hero Detail, Modularity & Dedicated Ingredients Pass (`19` Updated/New `.fbx` Assets — Macro QA `PASS`)

> Upgraded inside `Assets/_Game/Art/BlenderSource/core_assets_master.blend` and signed off **`PASS`** in Round 2 macro close-up review by `blender-asset-qa-checker`.

### Macro Close-Up Studio Renders
- Hero Thelas (Modular interiors, spice ledges, hanging utensils, *nimbu-mirchi*, chai-cup emblems): `asset_previews/hero_thelas_closeup.png`
- Hero Utensils (Brushed steel stove, smooth *tawa*, *kadhai* w/ samosas & pakodas, *patila*, cooker, *okhli-musal*, walnut tray): `asset_previews/hero_utensils_closeup.png`
- Hero Ingredients (`9` NEW dedicated `.fbx` assets): `asset_previews/hero_ingredients_closeup.png`

| Category | Count | Assets |
|---|---:|---|
| **`CoreThelas/` (upgraded)** | 3 | `Thela_Chatai_Starter`, `Thela_Basic_Chai`, `Thela_Flagship_Advanced` |
| **`CoreCooking/` (upgraded)** | 7 | `Vessel_Patila_Chai`, `Vessel_Kadhai_Iron`, `Vessel_PressureCooker`, `Vessel_Tawa_Pan`, `Stove_Commercial_3Burner`, `Tool_MortarPestle_Brass`, `Tool_ServingTray_Brass` |
| **`CoreIngredients/` (NEW)** | 9 | `Ing_Dabba_ChaiPatti`, `Ing_Dabba_Sugar`, `Ing_Dabba_Gud_Jaggery`, `Ing_Dabba_KaliMirch`, `Ing_Adrak_GingerRoot`, `Ing_Elaichi_CardamomPods`, `Ing_Nimbu_Lemons`, `Ing_Milk_PouchAndGlass`, `Ing_Biscuits_ParleG` |

**Grand Total Studio Assets:** `36` Roadmap FBXs + `40` Core FBXs + `9` NEW Hero Ingredients FBXs = **`85` live QA-passed Blender FBX assets** (+ `24` curated `Sort Them Paws` FBXs = **`109` total assets**).
