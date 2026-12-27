AAKHIRI CHAI — STEP 0: SHARED TRAIT FOUNDATION & UNIFIED REAL-WORLD METRIC SCALE
Unity 6.5 (6000.5.7f1, DX12, URP 17, ENABLE_INPUT_SYSTEM)
====================================================================================

WHAT'S INCLUDED (Code-Reviewed, Zero Collisions, Zero Obsolete APIs)
--------------------------------------------------------------------
1. Assets/_Game/Scripts/Systemic/Foundation/RealWorldScaleRegistry.cs
   - Single source of truth for mm-accurate real-world dimensions across 41 assets
     (1 Unity unit = 1 meter).
   - Rotation-invariant, idempotent local-space mesh normalizer
     (`NormalizeToRealWorldMeters`) so cups, plates, patilas, jugs, stoves, fridges,
     and storage boxes all respect real-world relative proportions.

2. Assets/_Game/Scripts/Systemic/Foundation/SystemicTraitInterfaces.cs
   - All 9 composable trait interfaces:
     ILiquidVessel (zero-overflow ml), ISurfaceCarrier (snap slots), IStackable,
     ILidCoverable (diameter matching), IThermalBody (fridge/burner/ambient),
     ICleanable (Gamchha + dishwasher), IFragilePhysics (shatter/scatter),
     IStorableItem (integer StorageUnits), IStorageBox (16/32/64u crates),
     and IShopLifecycle.

3. Assets/_Game/Scripts/Systemic/Foundation/AssetItemProfileSO.cs
   - Zero-code extensibility ScriptableObject (`Create -> Chai Thela -> Asset Item Profile`).
   - Add any future plate, tray, cup, jug, katori, or storage box purely via Inspector.

4. Assets/_Game/Scripts/Systemic/Foundation/SystemicAssetController.cs
   - Unified MonoBehaviour implementing all 9 traits from its assigned AssetItemProfileSO.
   - Enforces zero-overflow clamping (`min(requested, sourceAvailable, targetRemaining)`),
     tracks actual MatterStateMask on transfers, handles circular vs rectangular tray
     snap layouts, scale-safe local offsets, lid detachment on shatter, and thermal
     propagation to carried items.

5. Assets/_Game/Scripts/Editor/Systemic/AssetProfileValidatorEditor.cs
   - Adds 3 Unity Editor menu tools under `Chai Thela/`:
     * `Chai Thela -> Step 0: Generate Default Real-World Asset Profiles`
       (creates 16 starter profiles in `Assets/_Game/Data/AssetProfiles`, preserving any
       existing customized profiles)
     * `Chai Thela -> Step 0: Normalize Selected Objects To Real-World Scale`
       (normalizes selected scene/prefab objects with a SystemicAssetController + Profile)
     * `Chai Thela -> Validate All Asset Profiles`
       (audits all profiles for scale, capacity, lid, and storage-box sanity)

HOW TO INSTALL & VERIFY (2 MINUTES)
-----------------------------------
1. Extract this ZIP into your Unity project root (so `Assets/_Game/...` merges cleanly).
2. Let Unity recompile — expect 0 errors and 0 warnings.
3. Run: `Chai Thela -> Step 0: Generate Default Real-World Asset Profiles`
4. Run: `Chai Thela -> Validate All Asset Profiles` (expect 0 warnings).
5. Optional: Attach `SystemicAssetController` + a profile to any existing prefab and run
   `Chai Thela -> Step 0: Normalize Selected Objects To Real-World Scale` to see real-world
   proportions snap into place.

NEXT UP: Step 1 — Plain Plate (`PlainPlate` 260mm full tactile interactions).
