AAKHIRI CHAI — RAILWAY STATION v3 (10x WORLD + CIRCULAR DYNAMIC TRAINS + QA & LIGHTING FIX)
===========================================================================================

HOW TO INSTALL (100% DROP-IN):
1. Extract this ZIP directly into your Unity project root (merging into Assets/_Game/).
2. Let Unity compile (zero console errors).
3. Click top menu:  Chai Thela -> Generate Railway Station Preview Scene
4. Press Play!

WHAT'S NEW IN v3:
- PlayMode Dullness & MissingReferenceException FIXED:
  VolumeProfile sub-assets are now persisted with AssetDatabase.AddObjectToAsset, plus
  StationPostFXRuntimeGuard enforces identical Golden-Dusk ACES look in Edit & Play Mode.
- 2-Agent Geometry & Walkability QA PASSED:
  * Platform canopies split cleanly around both Foot Over Bridges (zero roof/truss clipping).
  * FOB inner trusses have open 2.5m stair portals, relocated piers, flush 6.20m deck collider,
    smooth tilted stair-ramp colliders, guardrails, and 180m platform end ramps.
  * Floating OHE Boom 2 fixed; OHE/signal stanchions moved off platforms; catenary clears FOBs.
  * Concourse archway opened (5.8m clearance) with smooth 9-deg entrance ramp.
  * StationWalkwayGraph added for seamless player & NPC pathfinding across all platforms.
- 10x Map Size Expansion (900m x 650m):
  180m platforms, infield farmland & village, Chai Town grid, 2 elevated water tanks,
  E-W highway, N-S bypass with level crossing, 360-deg dusk hills, chunked GPU foliage.
- Fully Functional Dynamic Circular-Track Trains:
  3 concentric stadium loops (PF1 Rajdhani Express, PF2 Deccan Passenger, PF3 Chai Jn. Shuttle)
  with realistic braking, 36-46s station dwell, slow heavy departure, articulated bogies,
  spinning wheels, live 3-aspect signal gantries, and a Live Timetable HUD.

PLAYMODE CONTROLS:
  [1-6] Camera Presets   |  [7] Follow Live Train (cycles all 3)
  [V]   Walk Mode (PF1 CharacterController capsule to walk stairs, bridges & ramps!)
  [F]   Toggle Bokeh DOF |  [B] Toggle Volumetrics |  [H] Hide HUD
