ChaiThela Systemic Core v2 — Hose, Nested Snap & Cooking Depth
==============================================================
Extract directly into your Unity project root (merging into Assets/_Game/Scripts/).

Included Upgraded Scripts (9 files):
1. Assets/_Game/Scripts/Systemic/Thela/PlaceableItem.cs
   - Nested Snap Hierarchy Persistence (SetNestedHierarchyHeld + OriginalWorldScale)
2. Assets/_Game/Scripts/Systemic/Thela/SnapShelfSlot.cs
   - Scale-preserving snap, widened StoveBurnerGrate aim radius, BurnerMountSlot sync
3. Assets/_Game/Scripts/Systemic/Cooking/BurnerMountSlot.cs
   - 100% reliable heat-safe vessel detection, SnapShelfSlot sync, carried LPG hose attach
4. Assets/_Game/Scripts/Systemic/Cooking/LPGCylinderConnector.cs
   - Interactive LPG hose pickup ([E]/[RMB]), live sagging LineRenderer to hand,
     multi-burner stove manifold attach, 2.8m max hose distance + auto-disconnect
5. Assets/_Game/Scripts/Systemic/Cooking/ModularGasBurner.cs
   - +35% lid-retains-heat boil speed bonus + carried LPG hose attach
6. Assets/_Game/Scripts/Systemic/Cooking/ThermalRecipeEngine.cs
   - Composable Gud + Adrak/Elaichi/Kali Mirch + (Bina Cheeni) naming & 45% overboil warning
7. Assets/_Game/Scripts/Systemic/Containers/UniversalContainer.cs
   - Full Mixture transfer (TransferMixtureTo), proportional RemoveAmount, active 4°C fridge
     cooling (halved when door open), [Shift+E] Fill All, stationary appliance pickup guard,
     [RMB] Taste/Sip readout
8. Assets/_Game/Scripts/Systemic/Core/SystemicInteractionResolver.cs
   - Explicit volume/count/direction HUD prompts, complete off-hand Channi straining with
     IsClogged & IsStrained guard, realistic chiller shelving, expanded ingredient mapping
9. Assets/_Game/Scripts/Gameplay/PlayerInteractor.cs
   - Nested hierarchy carry/place hooks, MiniFridge/Cooler pickup guard, carried LPG hose
     flow, auto-PlaceableItem for heat-safe vessels, contextual [RMB] Taste/Sip & Lid toggle
