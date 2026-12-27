AAKHIRI CHAI — STEP 1: PLAIN PLATE (260mm) FULL SYSTEMIC PACKAGE
Unity 6.5 (6000.5.7f1, DX12, URP 17, ENABLE_INPUT_SYSTEM)
=================================================================

WHAT'S INCLUDED (Code-Reviewed, Zero Compile Errors, Real-World Metric Scale)
-----------------------------------------------------------------------------
1. Assets/_Game/Scripts/Systemic/Plates/PlainPlateItem.cs
   - 260mm x 22mm real-world Plain Plate (Steel & Breakable Ceramic variants).
   - Solids, chutneys & sauces ONLY (strictly rejects free liquids like water/milk/chai).
   - 6-Point Surface Capacity Budget with concentric snap slots:
     * Small Cup / Glass (or Stack) = 1.5 pts (up to 4 glasses/stacks)
     * Katori / Dona (or Stack)     = 2.0 pts (up to 3 katoris/stacks)
     * Solid Food (Samosa/Biscuit)  = 1.5 pts (up to 4 pieces)
     * Chutney / Sauce Dollop       = 0.5 pts (max 2 on rim)
   - Self-Stacking up to 8 clean/empty plates (12mm vertical step + auto collider resize).
   - [E] grabs whole stack or snaps held cups/katoris/plates; [RMB] pops 1 plate or top vessel.
   - Patila Lid-Cover: hold empty 260mm plate, aim at any Patila with PatilaLidReceiver, press [E]
     to snap it on top as a lid; press [E] on the lid to lift it off!
   - Throw Physics ([G]): scatters contents/carried items; Breakable Ceramic Plate shatters into
     6 physics shards on hard impact!

2. Assets/_Game/Scripts/Systemic/Plates/PlainPlateZones.cs
   - `ShelfPlateZone`: Holds single plates OR full plate stacks in 300mm-spaced slots.
   - `FridgeThermalZone`: Chills plates + all food/chutney/cups on them to 4°C (~11x slower spoilage).
   - `PatilaLidReceiver`: Diameter-checked lid receiver (`plateDiam >= patilaRim - 5mm`).

3. Assets/_Game/Scripts/Sprint1/GamchhaCloth.cs
   - Backward-compatible upgrade: hold a dirty plate in one hand + Gamchha in your active hand,
     press [LMB] to scrub the plate sparkling clean! (Counter wipe unchanged.)

4. Assets/_Game/Scripts/Sprint1/DishwasherUnit.cs
   - Backward-compatible upgrade: load dirty single plates (in addition to cups) into the
     Dishwasher, wash on timer, and grab sparkling clean plates back with [E]!

5. Assets/_Game/Scripts/Editor/Systemic/PlainPlateSetupEditor.cs
   - `Chai Thela -> Step 1: Spawn Plain Plate Test Bench`
     Spawns 2 Steel Plates (stackable), 1 Breakable Ceramic Plate, an unscaled 3-Slot Shelf,
     and an unscaled 550x840x550mm Mini Fridge right in the open scene.
   - `Chai Thela -> Step 1: Auto-Wire Patila Lid Receivers In Scene`
     Attaches `PatilaLidReceiver` to every `ChaiPatila` in the active scene.

HOW TO INSTALL & TEST (2 MINUTES)
---------------------------------
1. Extract this ZIP into your Unity project root (overwrite `GamchhaCloth.cs` and `DishwasherUnit.cs`).
2. Let Unity recompile — expect 0 errors.
3. Run: `Chai Thela -> Step 1: Auto-Wire Patila Lid Receivers In Scene`
4. Run: `Chai Thela -> Step 1: Spawn Plain Plate Test Bench`
5. Hit Play and test:
   - Stack the 2 Steel Plates ([E]), place stack on Shelf ([E]), pop 1 plate ([RMB]).
   - Snap Cutting Glasses (or a stack!) onto a plate ([E]), carry all together, pop with [RMB].
   - Cover your Patila with an empty 260mm plate ([E]), then lift it off ([E]).
   - Put a plate in the Mini Fridge ([E]) to chill it to 4°C.
   - Hold a dirty plate in one hand + Gamchha in your active hand and press [LMB] to wipe clean,
     or load the plate into the Dishwasher!
   - Throw the Breakable Ceramic Plate ([G]) at the ground to watch it shatter!

NEXT UP: Step 2 — Drinking Cups (CuttingGlass 100ml, ClayKulhad 150ml, PaperCup 150ml, SteelTumbler 200ml).
