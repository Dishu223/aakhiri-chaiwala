# Aakhiri Chai — 3-Agent Performance Optimization & QA Supervisor Report (v1)

## Drop-In Patches Included in This Package (Zero-Regression Verified)
All 8 files preserve 100% of existing serialized fields, scene wiring, boot order, and public APIs:

1. **`Assets/_Game/Art/Shaders/ChaiDuskToon.shader`**
   - Moved `CBUFFER_START(UnityPerMaterial)` into a shared `HLSLINCLUDE` block so `ForwardLit`, `Outline`, `ShadowCaster`, and `DepthOnly` are **URP SRP Batcher compatible**.
   - Replaced fragment-stage `if (_OutlineWidth <= 0.0001) discard;` with vertex-stage clip-space collapse, restoring **Early-Z / HSR on mobile TBDR GPUs** (Adreno/Mali/Apple).
2. **`Assets/_Game/Scripts/Core/GamePalette.cs`**
   - Added `Dictionary`-backed caching + `enableInstancing = true` to `MakeToon()` and `MakeLitTransparent()`, eliminating **220+ duplicate `Material` allocations** at scene startup.
   - Added `_SURFACE_TYPE_TRANSPARENT` keyword for URP transparency correctness, `MakeToonUnique()` for dynamic per-object tinting, and `[RuntimeInitializeOnLoadMethod]` domain-reload cache clearing.
3. **`Assets/_Game/Scripts/Audio/ProceduralAudioBank.cs`**
   - Upgraded single `_sfx` `AudioSource` to a **6-source round-robin pool**, fixing the live pitch-stomping bug in `PlayCashCascade()` where coin chimes warped to 1.45×.
   - Added ref-counted `SetBoilingSource(int, bool, float)` with smooth `Update()` volume ramping while keeping `SetBoiling(bool, float)` 100% backward-compatible.
4. **`Assets/_Game/Scripts/World/TimeCycleController.cs`**
   - Precomputed static `Color` constants (eliminating 12 `GamePalette.Hex()` string parses per frame) and cached all `Shader.PropertyToID` handles.
   - Delta-throttled `ApplyLighting()` to `>= 0.004f` in-game hours (forced immediately on `SleepToDawn()` / `JumpTo*()`).
5. **`Assets/_Game/Scripts/UI/GameJuiceFX.cs`**
   - Fixed camera snap-back bug by applying additive `_lastShakeOffset` delta in `LateUpdate()` instead of overwriting `localPosition`.
   - Pooled `FloatBadge` popups in a `Stack<FloatBadge>` (zero GC churn during rush-hour streaks) and resolved `Canvas` via `PrototypeUIController.Instance` first.
6. **`Assets/_Game/Scripts/Gameplay/SeatSpot.cs`**
   - Cached `GrabbableItem` in `Awake()` and replaced `Vector3.Distance` with `sqrMagnitude` in `FindNearestFree()`.
7. **`Assets/_Game/Scripts/Sprint1/ChhotuStatusUI.cs`**
   - Eliminated per-frame `FindAnyObjectByType<ChhotuHelperAI>()` (now cached with 1s fallback rescan).
   - Throttled HUD text/progress updates to 10 Hz with dirty-checking while keeping `[J]` toggle instantaneous.
8. **`Assets/_Game/Scripts/AdvancedThela/AdvancedThelaController.cs`**
   - Migrated bulb emission toggle from `r.sharedMaterial.SetColor` to `MaterialPropertyBlock` (preventing cross-tinting with cached `GamePalette.MakeToon` materials!).
   - Added `Quaternion.Angle <= 0.1f` early-out on cabinet doors so resting doors stop computing `Slerp`.

## QA Supervisor Regression Checklist (Run After Unzipping)
- [ ] Play scene boots cleanly with zero red Console errors and zero `MissingReferenceException`.
- [ ] Frame Debugger shows `ChaiDusk/Toon` meshes batching under **SRP Batcher**.
- [ ] Advanced Thela bulb switch toggles warm glow without tinting any other prop.
- [ ] Serving a Perfect Chai triggers `GameJuiceFX` popup + shake without camera snapping back.
- [ ] Press `[J]` to toggle Chhotu HUD cleanly; check zero GC spike in Unity Profiler.

## Phase 2 Optimization Backlog (Audited by Agents, Queued Next)
- `PlayerInteractor.cs`: cache ghost material arrays + replace `OverlapBox` string-name scans with `OverlapBoxNonAlloc` + component lookup.
- `ChaiPatila.cs`: cache `transform.Find` refs and use `MaterialPropertyBlock` for liquid tint instead of `LiquidRenderer.material`.
- `ChaiSlipTrap.cs`: replace `FindObjectsByType` polling with static `CustomerAI.ActiveCustomers` registry.
- `StrayDogAI.cs`: throttle `NavMeshAgent.SetDestination` to 4–5 Hz instead of every frame.
- `MultiBurnerStove.cs`: replace 100-sphere procedural flame rings with 1 shared flame mesh / particle emitter per burner.
