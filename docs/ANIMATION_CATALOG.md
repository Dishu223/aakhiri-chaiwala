# Ek Cup Aur / Aakhiri Chai — Master Animation Catalog

> **Project:** `ChaiThelaPrototype` (Unity 6 URP · Stylized Cartoony *"Chai Dusk"* palette)
> **Updated:** 2026-12-26
> **Role:** Animation Director Reference & Pipeline Spec
> **Companion Docs:** [ASSETS_CATALOG.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/ASSETS_CATALOG.md) · [WHATS_NEXT_ROADMAP.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/WHATS_NEXT_ROADMAP.md) · [FEATURES_AND_REQUIREMENTS.md](file:///C:/Users/divya/.gemini/antigravity/scratch/ChaiThelaPrototype/docs/FEATURES_AND_REQUIREMENTS.md)

---

## Quick Overview & Priority Distribution

Every animation is tagged with a unique ID, its gameplay trigger, duration/loop behavior, implementation method, and sprint priority:

| Prefix | Category | Count | Primary Tech Stack |
| :--- | :--- | :---: | :--- |
| `FP-` | 1. First-Person Player Hands & Cooking Actions | 15 | Procedural C# Tween + Hybrid VFX (optional FP arms rig) |
| `NPC-` | 2. Customer & Ambient NPC Animations | 18 | Blender Humanoid Rig/Clips + Procedural IK/Ragdoll Tweens |
| `CHH-` | 3. *Chhotu* Helper Role Animations | 4 | Blender Rig/Clips + Hand Socket Props |
| `DOG-` | 4. Stray Dog & Animal Animations | 8 | Blender Quadruped Rig/Clips (on `dog_base.fbx` / `dog_beagle.fbx`) |
| `WLD-` | 5. World, Vehicle & Stall Prop Animations | 9 | Procedural C# Tween + Hinge/Spring Physics |
| `VFX-` | 6. Stylized VFX & Juice Animations | 6 | Hybrid VFX + C# UI/Shader Tweens |
| **Total** | | **60** | |

### Priority Tiers
- **`P0 Overhaul`** — Core tactile feel & visual believability; must ship in the current visual/animation overhaul.
- **`P1 Sprint 2`** — High-value comedy, living street, and role-depth animations for the next sprint.
- **`P2 Polish`** — Delightful micro-details, festival/vlogger cameos, and cozy dusk ambience.

### Implementation Method Key
- **`Blender Rig/Clip`** — Keyframed skeletal animation exported from Blender (`.fbx`, 30 FPS, baked constraints, root motion optional) into Unity `Animator` controllers.
- **`Procedural C# Tween`** — Driven in Unity C# via damped springs, `AnimationCurve`s, `Mathf.SmoothDamp`, or parabolic/Bezier interpolation (zero bone bloat, instant tuning).
- **`Hybrid VFX + Tween`** — Combines a lightweight C# transform tween with URP Particle System / `LineRenderer` / Shader Graph motion / `AudioSource` hit sync.

---

## 1. First-Person Player Hands & Cooking Actions (`FP-01`–`FP-15`)

> **Cartoony Feel Tip:** First-person cooking actions should feel **snappy and springy**—use a 2–3 frame anticipation pull-back (`~0.08s`), a brisk action swing, and an ease-out-back overshoot settle (`1.06×`). Hook every action into `PlayerInteractor.cs` and sync foley with `ProceduralAudioBank.cs`.

| ID & Name | Trigger / Gameplay Moment | Duration / Loop Type | Implementation Method | Priority |
| :--- | :--- | :--- | :--- | :--- |
| **`FP-01` Pour Liquid (Water / Milk / Chai)** | Hold primary interact over `ChaiPatila` or `CupItem` with `LiquidJugVisual` / `KetliThermos` | `0.35s` tilt-in + **Loop while held** + `0.25s` recover | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-02` High-Pour *Chai Uchhalna* (Froth)** | Hold `Shift` + Pour into `Cup_CuttingGlass_Fluted` | `0.40s` arc raise + **Loop while held** | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`FP-03` Scoop Dry Ingredient & Shake Excess** | Interact on `IngredientDabba` with `Tool_TeaSpoon_Brass` (`patti`, `cheeni`, `elaichi`) | `0.95s` **One-Shot** (`0.25s` dip → `0.25s` lift → `0.20s` double-flick shake → `0.25s` drop into patila) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-04` Crush *Adrak* / *Elaichi* (Mortar & Pestle)** | Each click on `MortarPestle` (`Tool_MortarPestle_Brass`) | `0.38s` **One-Shot** (raise → impact squash → rebound; chains rhythmically) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-05` Strike Gas Lighter & Flint Spark** | Use `LighterItem` aimed at `BurnerSlotInteractable` | `0.32s` **One-Shot** (thumb flick recoil + spark burst + flame bloom) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-06` Strain Tea Through *Channi*** | Hold `ChanniStrainer` over cup rim while pouring from `Vessel_Patila_Chai` | **Loop while pouring** (subtle tremble + wet sludge swell on mesh) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-07` *Channi* Rim Smack (*Thak-Thak*)** | Interact on `DustbinInteract` holding clogged `ChanniStrainer` | `0.55s` **One-Shot** (2 rapid downward taps on rim + particle tea-leaf puff) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-08` Slap *Bun-Maska* & Wipe Butter Knife** | Place halved bun on `Vessel_Tawa_Pan` → press interact to butter | `0.75s` **One-Shot** (knife spread wipe → crisp bun-clap squash + steam puff) | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`FP-09` Stir *Patila* (Circular Swirl)** | Hold stir tool / spoon inside `ChaiPatila` | `0.80s` **Loop** (elliptical wrist circle + liquid vortex UV rotation) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-10` Flip *Samosa* / *Pakoda* in *Kadhai*** | Interact on frying snack inside `Vessel_Kadhai_Iron` | `0.62s` **One-Shot** (skimmer scoop → parabolic 180° flip → oil splash burst) | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`FP-11` Place / Stack Cups** | Release `CupItem` onto counter, `ServingTray`, or `CupStackDispenser` | `0.28s` **One-Shot** (parabolic snap-in + tiny bounce settle + clink) | `Procedural C# Tween` | `P0 Overhaul` |
| **`FP-12` Sweep *Phool Jhaadu* (Floor Clean)** | Hold interact with `Tool_PhoolJhaadu_Broom` over dirt/shards | `0.60s` **Loop** (left-right pendulum arc + dust cone burst per pass) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`FP-13` Broom Swing Attack (*Bonk!*)** | Primary click / attack input holding `Tool_PhoolJhaadu_Broom` | `0.36s` **One-Shot** (`0.08s` windup → `0.10s` whip-swing → `0.18s` hit-stop & settle) | `Procedural C# Tween` | `P1 Sprint 2` |
| **`FP-14` Spray Water Pipe / Rinse Hose** | Hold interact with `Tool_WaterPipe_Hose` aimed at floor or dishes | **Loop while held** (hand recoil jitter + curved water jet + mist splashes) | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`FP-15` Ring Counter Bell & Wipe *Gamchha*** | Tap `BrassBellInteract` / drag `GamchhaCloth` over counter | Bell: `0.22s` **One-Shot** plunge; Wipe: `0.50s` **Loop** figure-8 scrub + steel glint | `Procedural C# Tween` | `P0 Overhaul` |

### Key Implementation Notes (`FP-*`)
- **Live Curved Pour Stream (`FP-01` / `FP-02`):** Use a 12-segment `LineRenderer` driven by a quadratic Bezier (`spoutTip → midDrop → targetSurface`) with scrolling foam/tea alpha texture and slight width taper. Shift thickness & splash scale dynamically with tilt angle.
- **Hit-Stop & Micro-Shake:** Add a `35–50ms` hit-stop and tiny camera pitch punch (`0.4°–0.9°`) on `FP-04` mortar impact, `FP-07` rim smack, and `FP-13` broom *bonk*.
- **Double-Handed Feel:** Mirror idle breathing bob (`sin(t * 2.1) * 0.008m`) gently on held items; blend smoothly to the active action pose via `Vector3.Lerp` / `Quaternion.Slerp` so grabbing mid-pour never pops.

---

## 2. Customer & Ambient NPC Animations (`NPC-01`–`NPC-18`)

> **Target Rigs:** `Char_NPC_Commuter_M.fbx`, `Char_NPC_Aunty_F.fbx`, `Char_NPC_Student_M.fbx`, `Char_NPC_DeliveryRider.fbx` (shared stylized Humanoid avatar in Unity). Keep silhouette poses bold and readable from the counter (`1.5m–8m` away).

| ID & Name | Trigger / Gameplay Moment | Duration / Loop Type | Implementation Method | Priority |
| :--- | :--- | :--- | :--- | :--- |
| **`NPC-01` Idle Breathing & Weight Shift** | Waiting in queue, browsing menu, or standing on footpath | `3.6s` **Loop** (chest rise, hip sway, occasional head glance) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-02` Walk — Hurried Commuter** | `Char_NPC_Commuter_M` rushing to bus stop / office rush | `0.78s` **Loop** (forward lean, brisk arm pump, wristwatch peek) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-03` Walk — Relaxed Aunty** | `Char_NPC_Aunty_F` strolling from market/temple | `1.15s` **Loop** (unhurried hip swing, handbag arm crook, warm look-around) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`NPC-04` Walk — Swaggering Student** | `Char_NPC_Student_M` heading to/from college | `0.95s` **Loop** (loose shoulder bounce, wide stride, head bob) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`NPC-05` Run / Flee in Panic** | Broom bonk escalation (`NpcHitReaction`), *kachra*/raid scramble, dog chase | `0.55s` **Loop** (high knees, flailing elbows, torso lean) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`NPC-06` Sit Down (Stool vs. Chair)** | `CustomerAgent` arrives at assigned `SeatSpot` | `0.90s` **One-Shot** (`Stool`: lower straight, knees tight; `Chair`: turn, hand brace, lean back) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-07` Seated Idle (Stool vs. Chair)** | Waiting or chatting while seated on `SeatSpot` | `3.2s` **Loop** (`Stool`: slight lean-in/foot tap; `Chair`: relaxed back-rest, crossed ankle) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-08` Stand Up (Stool vs. Chair)** | Order finished, leaving table, or patience expired | `0.85s` **One-Shot** (forward weight shift → push off knees/seat → upright settle) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-09` Drink Cutting Chai / *Kulhad*** | Cup picked up while seated/standing post-serve | `2.4s` **Loop / Repeat 3×** (blow steam puff → lift to lips → tilt sip → satisfied head nod *"Ahhh!"*) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-10` Eat *Samosa* / *Poha* / *Bun-Maska*** | Snack item served on plate / tray | `2.0s` **Loop / Repeat 3×** (bite-to-mouth raise → chew bob → finger wipe) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`NPC-11` Comical Chai-Spill Slip & Fall** | NPC steps onto active `ChaiSlipTrap` puddle | `1.15s` **One-Shot** (foot kicks skyward → arm windmill → butt-thud bounce + cup toss) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-12` Scramble Back Up (After Slip)** | Follows `NPC-11` after `0.8s` dazed beat | `1.05s` **One-Shot** (push off ground → dust off hip → sheepish/indignant shake) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`NPC-13` Evict / Fall Off Chair (Grabbed)** | Player yanks stool/chair out from under seated `CustomerAgent` | `0.95s` **One-Shot** (airborne flail → comical rear drop → glare recovery) | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`NPC-14` Wave / Beckon (Order Ready)** | Player rings `BrassBellInteract` or calls completed order | `1.4s` **One-Shot** (cheerful arm raise + double-wave toward counter) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-15` Clap / Cheer (Perfect Brew)** | Receiving a Gold-zone / *Kadak* Perfect brew or free biscuit | `1.6s` **One-Shot** (double chest clap + joyful hop + head nod) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-16` Angry Foot-Tap & Glare** | Patience timer `< 25%` or expired order | `1.2s` **Loop** (arms crossed, rapid toe tap, impatient head shake) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`NPC-17` Phone Selfie / Vlogger Pan** | Local Food Vlogger event (or student selfie cameo) | `2.8s` **Loop** (arm extended holding phone prop, peace sign / slow 60° pan) | `Blender Rig/Clip` | `P2 Polish` |
| **`NPC-18` Constable *Lathi* Inspect** | Patrol event after 3+ broom bonks or encroachment warning | `2.4s` **One-Shot** (stern hands-behind-back stride → finger wag + subtle *lathi* tap on ground) | `Blender Rig/Clip` | `P2 Polish` |

### Key Implementation Notes (`NPC-*`)
- **Seamless Sitting Pipeline (`NPC-06` → `NPC-07` → `NPC-08`):** Use two distinct Animator bools (`IsSeated`, `SeatIsChair`) driven by `SeatSpot.cs`. Align NPC root to the seat's `entryAnchor` via `0.25s` `MoveTowards` + `Slerp` *before* firing `SitDown` so feet never clip through the stool rim.
- **Upper-Body Mask:** Put `NPC-09` (drinking), `NPC-10` (eating), `NPC-14` (waving), and `NPC-16` (glare/arms) on an **Upper-Body Avatar Mask** so NPCs can smoothly wave, sip, or glare while standing *or* sitting!
- **Cup Hand Socket:** Anchor served cups to `RightHand_Socket` during `NPC-09` and release back to `TableSlot` when empty (for the clink-return loop).

---

## 3. *Chhotu* Helper Role Animations (`CHH-01`–`CHH-04`)

> **Target Script:** `ChhotuHelperAI.cs`. Compact, energetic silhouette (`~0.82×` adult height) so the player can read Chhotu's active role across the entire tapri in half a second.

| ID & Name | Trigger / Gameplay Moment | Duration / Loop Type | Implementation Method | Priority |
| :--- | :--- | :--- | :--- | :--- |
| **`CHH-01` Pourer Steady Tilt** | Chhotu in **Pourer** role filling cups from `KetliThermos` | `1.1s` **Loop** (two-handed steady tilt, leaned-in focus, tiny wrist lift cutoff) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`CHH-02` Cleaner Sweeping Bend** | Chhotu in **Cleaner** role sweeping spills & cup litter | `0.85s` **Loop** (hunched waist, vigorous `Tool_PhoolJhaadu_Broom` figure-8 sweeps) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`CHH-03` Runner Sprint w/ Tray Balance** | Chhotu in **Runner** role hauling milk crates or full `ServingTray` | `0.58s` **Loop** (fast tip-toe sprint, one palm flat under tray overhead, leaning into turns) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`CHH-04` Chef Stir & Steam-Fan** | Chhotu in **Chef** role tending `Vessel_Kadhai_Iron` / `ChaiPatila` | `1.3s` **Loop** (stirring ladle swirl with right hand while left hand fans brow / wafts steam) | `Blender Rig/Clip` | `P2 Polish` |

---

## 4. Stray Dog & Animal Animations (`DOG-01`–`DOG-08`)

> **Target Assets:** `dog_base.fbx` (standing Indie pariah mascot), `dog_base_sit.fbx`, `dog_base_sleep.fbx`, `dog_beagle.fbx` (unified `palette.png`) wired into `StrayDogAI.cs`. Use **one clean quadruped rig** so every animation shares between coat variants!

| ID & Name | Trigger / Gameplay Moment | Duration / Loop Type | Implementation Method | Priority |
| :--- | :--- | :--- | :--- | :--- |
| **`DOG-01` Idle Sit** | Resting beside the biscuit jar / counter corner waiting for a treat | `3.0s` **Loop** (upright chest, soft head tilt, slow blink) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`DOG-02` Curled Sleep Breathing** | Afternoon lull / late night tucked beneath charpai or awning shade | `3.8s` **Loop** (gentle ribcage expand/contract, ear twitch every 2nd cycle) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`DOG-03` Happy Tail Wag** | Additive layer when player approaches, pets, or holds Parle-G biscuit | `0.38s` **Loop** (brisk pendulum tail wag + subtle hip wiggle) | `Procedural C# Tween` | `P0 Overhaul` |
| **`DOG-04` Eating Biscuit (Chomp + Head Dip)** | Player tosses a ₹5 Parle-G or pours milk into sidewalk bowl | `1.2s` **One-Shot** (nose dip → 3 snappy chomps → satisfied lick) | `Blender Rig/Clip` | `P0 Overhaul` |
| **`DOG-05` Happy Trot / Run Around *Thela*** | Excited patrolling after being fed ("Good Boy Guard" buff) | `0.62s` **Loop** (bouncy alternating paw trot, ears flopping, head high) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`DOG-06` Excited Bark Hop** | Alerting player to troublemaker/freeloader or celebrating a treat | `0.68s` **One-Shot** (tiny front-paw hop → jaw open bark → wag settle) | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`DOG-07` Cautious Sniff Approach** | First encounter or new food dropped on asphalt | `1.4s` **Loop** (low head, creeping slow steps, nose bob) | `Blender Rig/Clip` | `P1 Sprint 2` |
| **`DOG-08` Walking Away** | Dismissed, scared by broom swing, or heading down alley at dusk | `0.85s` **Loop** (relaxed straight-line walk, tail lowered neutral) | `Blender Rig/Clip` | `P1 Sprint 2` |

### Key Implementation Notes (`DOG-*`)
- **Layering:** Drive `DOG-03` (tail wag) procedurally on the `Tail_01`/`Tail_02` bones via a `LateUpdate` sine wave scaled by `happiness (0..1)` so the pup can wag while sitting, sniffing, *or* trotting without duplicating clips!
- **Cozy Polish:** Even if full quadruped rigging is staggered, `DOG-02` (sleep breathing) + `DOG-03` (tail wag) + `DOG-04` (head-dip chomp) can run immediately in `P0` as lightweight C# scale/rotation tweens on the existing Sort Them Paws meshes.

---

## 5. World, Vehicle & Stall Prop Animations (`WLD-01`–`WLD-09`)

> **Pipeline Note:** Almost every prop animation should be **100% Procedural C# Tweens** — zero Animator controller overhead, silky framerate-independent springs, and trivial parameter tweaks in the Inspector.

| ID & Name | Trigger / Gameplay Moment | Duration / Loop Type | Implementation Method | Priority |
| :--- | :--- | :--- | :--- | :--- |
| **`WLD-01` Auto-Rickshaw Bounce & Wheel Spin** | Background chauraha traffic (`veh_spec_rickshaw_auto_tuk_tuk.fbx`) | **Continuous Loop** (wheel rotation from velocity + 6 Hz engine chug bounce) | `Procedural C# Tween` | `P0 Overhaul` |
| **`WLD-02` *Kachra Gaadi* Arrival & Lid Tilt** | Morning pickup sequence (`KachraGaadiController.cs`) | `3.2s` approach + `0.55s` **One-Shot** hinged lid pop open / shut | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`WLD-03` Delivery Rider Pull-Up & Box Drop** | Restock crate arrives (`DeliveryRider.cs` + `vehicle_scooter_delivery.fbx`) | `1.8s` brake lean-in + `0.45s` box parabolic toss onto sidewalk + dust puff | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`WLD-04` Under-Deck Cabinet Doors Swing** | Toggle `AdvancedStorageDoors.cs` on the Hero *Thela* | `0.42s` **One-Shot** (hinge `0° ↔ 105°`, ease-out-back overshoot + latch clack) | `Procedural C# Tween` | `P0 Overhaul` |
| **`WLD-05` Gas Stove Knob Twist & Click Back** | Ignite / adjust heat on `GasKnob.cs` / `MultiBurnerStove.cs` | `0.26s` **One-Shot** (rotate `0° → 90°/180°` + micro detent bounce + spark cue) | `Procedural C# Tween` | `P0 Overhaul` |
| **`WLD-06` Brass Bell Swing & Clapper Ring** | Player taps `BrassBellInteract.cs` | `1.4s` **Damped Spring** (bell body pitch rock + opposite-phase clapper tap) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`WLD-07` Awning / Raincover Roll-Down** | Monsoon downpour event or dusk close-up | `1.2s` **One-Shot** (Z-axis unroll scale + slight wind-flap settle) | `Procedural C# Tween` | `P1 Sprint 2` |
| **`WLD-08` Bunting / Fairy Light Breeze Sway** | Ambient marigold garlands & festive *jhalar* on canopy | `4.2s` **Continuous Loop** (phase-offset pendulum sine wave scaled by wind) | `Procedural C# Tween` | `P2 Polish` |
| **`WLD-09` Hanging Utensil Swing** | Player pushes cart, closes door, or breezes hit hanging *channi*/ladles | **Damped Spring** (1–3s decay, angular impulse transferred from cart velocity) | `Procedural C# Tween` | `P2 Polish` |

---

## 6. Stylized VFX & Juice Animations (`VFX-01`–`VFX-06`)

> **Visual Target:** Warm, tactile, *readable* cartoon VFX matching `ChaiDuskVolumeProfile` & `GameJuiceFX.cs`. Avoid noisy photorealistic smoke — favor crisp layered billboard quads, soft cel-shaded rings, and snappy UI pop-ins.

| ID & Name | Trigger / Gameplay Moment | Duration / Loop Type | Implementation Method | Priority |
| :--- | :--- | :--- | :--- | :--- |
| **`VFX-01` Boiling Bubble Ring Pulse** | `ChaiPatila` crosses simmer/boil threshold (`TimingNeedleUI` active) | **Loop** (expanding concentric rings + rising 3D sphere foam bubbles, speed scales w/ heat) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`VFX-02` Curling Steam Ribbons** | Hot chai in `ChaiPatila`, poured `CupItem`, sizzling *tawa*, *bun-maska* | **Continuous Loop** (2–4 sinuous translucent ribbons curling upward + alpha fade) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`VFX-03` Sizzle Smoke Burst** | Butter hits *tawa*, samosa drops in *kadhai*, or scorched/burnt warning | `0.70s` **One-Shot** (radial expanding puff cluster + upward drift; darkens on burn) | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`VFX-04` Rain Sheet + Splash Ripples** | Monsoon weather phase active in `TimeCycleController.cs` | **Loop** (slanted rain streaks + flat expanding ring ripples on puddles/asphalt) | `Hybrid VFX + Tween` | `P1 Sprint 2` |
| **`VFX-05` Coin Burst Arc & Receipt Print-Scroll** | Order paid / tip payout (`CashNoteJar`, `UpiSoundbox`, `ThermalHisabUI`) | Coins: `0.65s` **One-Shot** fountain arc; Receipt: `0.90s` **One-Shot** stepwise paper feed + tear wobble | `Hybrid VFX + Tween` | `P0 Overhaul` |
| **`VFX-06` Speech Bubble Pop-In** | Customer order, Hinglish gossip, or reaction (`SpeechBubble.cs`) | `0.26s` **One-Shot** (scale `0 → 1.14 → 1.0` overshoot + gentle float bob while visible; `0.16s` pop-out) | `Procedural C# Tween` | `P0 Overhaul` |

---

## Unity 6 & Blender Animation Pipeline Checklist

### 1. Blender Rig & Export Standards
- **FPS & Scale:** Always animate at **30 FPS**, metric **1.0 unit = 1m**, facing **-Y forward** in Blender (exports cleanly to Unity **+Z forward**).
- **FBX Naming:** Prefix clips with category & action — e.g. `NPC_SitDown_Stool`, `NPC_Drink_Kulhad`, `DOG_Eat_Biscuit`, `CHH_Run_Tray`.
- **Single Shared Rig:**
  - All adult NPCs share **one Humanoid skeleton** (`Char_NPC_Humanoid`). Author clips once, retarget automatically across Commuter, Aunty, Student, and Delivery Rider.
  - All street dogs share **one Quadruped skeleton** (`Dog_Quad_Rig`) across `dog_base`, `dog_base_sit`, `dog_base_sleep`, and `dog_beagle`.
- **Socket Empties (Required):** Include `RightHand_Socket`, `LeftHand_Socket`, `Mouth_Anchor`, and `Tail_01`/`Tail_02` bones so props (cups, snacks, *lathi*, biscuits, trays) attach cleanly with zero floating.
- **Root Motion:** Export locomotion (`Walk`, `Run`, `Trot`) **in-place** — `NavMeshAgent` / `CustomerAgent.cs` drives world velocity to avoid double-movement sliding.

### 2. Unity Animator Setup
- **NPC Controller Layers:**
  - `Base Layer` — Full-body locomotion, `SitDown`/`SeatedIdle`/`StandUp`, `SlipFall`/`ScrambleUp`, `Cheer`.
  - `UpperBody Layer` (Avatar Mask, Weight `0→1` smoothly blended over `0.18s`) — `Drink`, `Eat`, `Wave`, `AngryGlare`, `SelfiePan`.
- **Dog Controller Layers:**
  - `Base Layer` — `Sit`, `Sleep`, `Eat`, `Trot`, `Sniff`, `BarkHop`, `WalkAway`.
  - `Procedural LateUpdate` — Additive `TailWag` sine swing driven by `StrayDogAI.Happiness`.
- **Cross-Fade Timing:** Default transition duration `0.15s–0.22s` for locomotion/idle blends; `0.06s–0.08s` snappy cut for slapstick comedy (`SlipFall`, `BarkHop`, `BroomBonk`).

### 3. Procedural C# Tween Rules (Juice!)
- **Anticipation → Action → Overshoot:** Every one-shot prop/hand tween (`FP-*`, `WLD-*`, `VFX-06`) uses ease-out-back (`c1 = 1.70158`) or a damped spring (`stiffness = 180`, `damping = 14`) instead of robotic linear `Lerp`.
- **Zero GC Allocations:** Never allocate coroutines or `new AnimationCurve()` inside per-frame loops; drive state via lightweight struct timers (`elapsed += Time.deltaTime`).
- **Sound Sync:** Emit an audio callback/event at the exact normalized impact time (`t = 0.42` for mortar strike, `t = 0.35` for *channi* smack, `t = 0.15` for lighter flint spark) so motion and foley land on the same frame.

---

## Rollout Order (Recommended)

1. **Wave 1 (`P0 Overhaul` — 33 items):** Lock all core cooking feedback (`FP-01, 03, 04, 05, 06, 07, 09, 11, 12, 15`), essential NPC lifecycle (`NPC-01, 02, 06, 07, 08, 09, 11, 14, 15, 16`), cozy dog presence (`DOG-01, 02, 03, 04`), key stall props (`WLD-01, 04, 05, 06`), and readable VFX (`VFX-01, 02, 03, 05, 06`).
2. **Wave 2 (`P1 Sprint 2` — 22 items):** Expand comedy, Chhotu roles, street vehicles, rain/weather, and walk variety (`NPC-03, 04, 05, 10, 12, 13`, `CHH-01..03`, `DOG-05..08`, `FP-02, 08, 10, 13, 14`, `WLD-02, 03, 07`, `VFX-04`).
3. **Wave 3 (`P2 Polish` — 5 items):** Layer charming secondary motion and rare event cameos (`NPC-17, 18`, `CHH-04`, `WLD-08, 09`).
