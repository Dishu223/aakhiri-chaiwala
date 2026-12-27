AAKHIRI CHAI — SYSTEMIC CORE v3 (ULTIMATE INTERACTABILITY & POLISH PACK)
========================================================================

HOW TO INSTALL (100% DROP-IN):
1. Extract this ZIP directly into your Unity project root (merging into Assets/_Game/).
2. Let Unity compile (zero errors) and press Play!
3. SystemicEquipmentAutoBinder runs automatically on scene load to wire every Fridge,
   Cooler, Display Case, Gas Cylinder, Stove, Cash Box, Drawer, Water Tap, Dustbin,
   Awning, and prop!

WHAT'S FIXED IN v3:
1. FRIDGE & ALL EQUIPMENT 100% INTERACTABLE:
   - Replaces doorway-blocking solid root BoxColliders on Mini-Fridge / Cooler / Display Case
     with hollow chassis walls + animated HingedApplianceDoor leaves.
   - GlassDisplayCase is now stationary (cannot be accidentally picked up).
   - Auto-binds Cash Box, Drawers, Water Tap (fills held jugs!), Dustbin (empties burnt pots!),
     Awning/Umbrella, and decorative props via EquipmentInteractable + SystemicEquipmentAutoBinder.
2. NESTED PLATE / TRAY PARENTING FIXED:
   - Food & Katoris placed onto a Plate/Tray (both snapped AND free-placed!) now parent cleanly
     with kinematic physics lock & IgnoreCollision so grabbing the plate carries EVERYTHING rigidly
     in your hand and puts everything down together!
   - Aiming directly at a single katori/samosa on the plate still lets you grab it off cleanly.
3. TIGHTER SNAP DISTANCE:
   - Reduced snap radius from ~0.48m-0.70m down to 0.15m-0.26m so items only snap when very close
     to the target slot (with line-of-sight occlusion so closed fridges/walls never snap).
4. ZERO INTERACTION THROUGH OBJECTS:
   - Replaced unsorted RaycastAll + SphereCast fallback with strict first-hit solid occlusion.
     Walls, closed fridge doors, and blocking props strictly block interaction behind them.
5. LMB POURING & CLEAN INPUT SEPARATION:
   - Hold [LMB] to pour from any UniversalContainer OR Milk/Water Jug into compatible liquid targets.
   - Aiming Milk Jug at Biscuit Jar and pressing [LMB] or [E] shows "Can't pour Milk into Biscuit Jar"
     and NEVER accidentally picks up the Biscuit Jar!
6. VISIBLE CYLINDER & STOVE [RMB] PIPE CONTROLS:
   - Aiming at LPG Cylinder shows: [E] Open/Close Regulator Valve | [RMB] Grab Gas Pipe
   - Right-click Cylinder to grab the live sagging hose nozzle; right-click Stove to connect!
   - Stove defaults disconnected until piped to an open LPG Cylinder.
