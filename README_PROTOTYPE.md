# Ek Cup Aur — Chai-Samosa Thela Prototype (Unity 6 URP)

## Quick Start (After Opening Unity)
1. Click the Unity Editor window so it finishes compiling the latest scripts (if a dialog is open, dismiss it).
2. From the top menu bar, click:
   **`Chai Thela → Build Complete Playable Prototype Scene`**
   This builds and saves `Assets/_Game/Scenes/ChaiThelaPrototype.unity` with the entire stylized **Indian Chauraha**, baked **NavMesh**, roaming NPCs, Chai **Thela** with 7 modular cosmetics, full cooking station, cleaning tools, GTA-style phone, and handcrafted **Chai Dusk** UI.
3. Press **Play ▶**!

## Controls
- **WASD / Shift**: Walk / Sprint (First-Person)
- **E / Left Click**: Grab/Use (Scoop spices from *dabbe*, pour water/milk, ignite gas knob, start Timing Bar, pour cup, serve customer, pick up broom/pipe/furniture, or **push the whole Thela** via the rear handles!)
- **Right Click / F**: Place held Stool/Table cleanly (with green ghost preview) · Rinse Patila
- **Q / G**: Put tool back cleanly / Toss item
- **Space / Click**: Stop the **Genshin-style Timing Bar** in the gold band for **KADAK!** chai
- **Tab / P**: Toggle **Chai Phone** (`Ghadi` + Sleep / Jump to Golden Dusk & Night, `KiranaKart` live scooter delivery, `Hisab` ₹ ledger)
- **C**: Toggle **Thela Modular Cosmetics Drawer** (Awning, Warm Bulbs, Diwali *Jhalar*, Marigold + *Nimbu-Mirchi*, Signboard, Glass Samosa Case, Bell & Radio + 4 Paint Schemes)
- **H**: Controls Card

## Docs
- End-to-End Plan: saved in conversation artifacts (`chai_thela_implementation_plan.md`)
- Simple-Language Features & Requirements: [docs/FEATURES_AND_REQUIREMENTS.md](docs/FEATURES_AND_REQUIREMENTS.md)

## Blender FBX Drop-In Pipeline
Every prop, cup, *dabba*, utensil, NPC, thela, and modular cosmetic has a `BlenderAssetSlot` component. Once **Blender** is open with the official **Blender Lab MCP** add-on enabled and started, we can generate the detailed Blender FBXs, render previews, and place them in `Assets/_Game/Resources/BlenderModels/<AssetName>.fbx` so they swap in automatically with zero code changes!
