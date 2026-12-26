# ChaiThela Systemic Core v1 — Unity 6 Integration Guide

Unzip this archive directly into your `ChaiThelaPrototype/` project root. All scripts live cleanly under `Assets/_Game/Scripts/Systemic/` (namespace `ChaiThela.Systemic`) so they will **not** break or overwrite any of your existing prototype scripts.

## Included Scripts
1. **`Core/SubstanceData.cs`** — ScriptableObject for any liquid, paste/chutney, dry spice, bulk food (*poha*, *maggi*), or discrete snack (*samosa*, *jalebi*, *bread pakoda*). Right-click in Unity Project → `Create → AakhiriChaiwala → Systemic → Substance Data`.
2. **`Core/FoodQualityState.cs`** — Heat (`°C`), freshness decay, rain exposure, toppings layering (*Poha + Jalebi*), and Cursed Concoction scoring (`KadakGold` → `Ruined`/`Cursed`).
3. **`Containers/UniversalContainer.cs`** — Single component powering Generic Jugs, S/M/L/XL *Dabbe* (with lid toggle), Steel *Katoris*, Paper *Donas*, Big Plates, Multi-Compartment *Thali* Plates, *Ketlis*, and Glass Display Cases. Tap `[E]` = instant 100% fill; Hold `LMB` = slow precision pour.
4. **`Containers/DualModePourController.cs`** — Attach to your Player GameObject (next to `PlayerInteractor`). Drives Hold-`LMB` slow pouring tilt + off-hand *Channi* 2-hand straining synergy.
5. **`Thela/PlaceableItem.cs`** — Real-world `EmptyWeightKg` + live contents weight, `ItemSizeTier`, and non-destructive `VisualRoot` wobble hook.
6. **`Thela/PlaceableSurfaceAndShelf.cs`** — `FreePlaceSurface` (open thela deck, side wings, big plate tops for placing chutney *katoris*) + `SnapShelfSlot` & `AttachableShelf` (crisp snap slots for Small & Big Shelves).
7. **`Thela/ThelaLoadAndWobbleController.cs`** — Real-world weight meter, Wheel Capacity upgrades (`WoodenSpoked`, `RubberCycle`, `HeavyAuto`), visible overload sag & squeak comedy, spring-damper motion wobble + clink audio, and optional `ThelaLayoutPreset` templates.
8. **`Cooking/ModularGasBurner.cs`** — Free-placeable 1-to-5 burner gas stove: turn knob (gas hisses) → spark with Lighter in either hand (`*WHOOSH!*`), unlit hiss comic *POOF!* singe, and earnable `HasAutoIgnition` QOL upgrade.
9. **`Stats/StallAuraStats.cs`** — Attach `StallAuraContributor` to Parle-G jars, cold-drink coolers, lights, and garlands to dynamically boost Patience, Tips, Reputation, and Footfall.
10. **`NPC/AdvancedNpcBrain.cs`** — 11 comedy archetypes, Named Regulars with 5-Heart loyalty & *Udhari* tabs, voice-ready Hinglish dialogue (`OptionalVoiceClip` ready for later), weird-vessel reactions (*chai in a katori!*), Cursed Concoction reactions, and Rival Dog-Swarm reactions.

## Quick 3-Minute Unity Test
1. Create 4 `SubstanceData` assets: `MasalaChai` (`Liquid`, `Drinkable | ServesHot`), `MintChutney` (`Paste`, `Chutney`), `IndoriPoha` (`BulkFood`, `ServesHot`), and `Jalebi` (`DiscretePiece`, `Topping | FriedSnack`).
2. Add `UniversalContainer` + `PlaceableItem` to a Jug, a Paper *Dona*, and a Steel *Katori*.
3. Add `DualModePourController` to your Player object and `ThelaLoadAndWobbleController` + `FreePlaceSurface` to your *Thela*.
4. Press Play: tap `[E]` for instant fill, hold `LMB` to slow-pour chai into a *katori* (or chutney into chai for `"Radioactive Chutney-Chai!"`), and push the cart to see the realistic spring wobble!
