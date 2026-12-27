using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Sprint1;
using ChaiThela.UI;

namespace ChaiThela.Systemic
{
    public enum InteractionInputMode
    {
        Primary,
        Secondary,
        ContinuousHold
    }

    public enum SystemicToolRole
    {
        None,
        Lighter,
        Channi,
        Spoon,
        Jhaara,
        Cloth,
        Broom,
        WaterPipe
    }

    /// <summary>
    /// Rule-driven N×N cross-asset interaction engine for Aakhiri Chai.
    /// Resolves 65+ logical emergent interactions across all containers, tools, stoves,
    /// appliances, off-hand Channi straining, realistic chiller shelving, and legacy ToolKind items.
    /// </summary>
    public static class SystemicInteractionResolver
    {
        public static SystemicToolRole GetToolRole(GrabbableItem item)
        {
            if (item == null) return SystemicToolRole.None;
            if (item is ChanniStrainer) return SystemicToolRole.Channi;
            if (item is LighterItem) return SystemicToolRole.Lighter;
            if (item is GamchhaCloth) return SystemicToolRole.Cloth;

            switch (item.Kind)
            {
                case ToolKind.Spoon: return SystemicToolRole.Spoon;
                case ToolKind.Broom: return SystemicToolRole.Broom;
                case ToolKind.WaterPipe: return SystemicToolRole.WaterPipe;
            }

            string n = (item.DisplayName ?? "").ToLowerInvariant();
            if (n.Contains("channi") || n.Contains("strainer")) return SystemicToolRole.Channi;
            if (n.Contains("lighter") || n.Contains("match")) return SystemicToolRole.Lighter;
            if (n.Contains("jhaara") || n.Contains("ladle")) return SystemicToolRole.Jhaara;
            if (n.Contains("spoon")) return SystemicToolRole.Spoon;
            if (n.Contains("gamchha") || n.Contains("cloth")) return SystemicToolRole.Cloth;
            return SystemicToolRole.None;
        }

        public static string FormatAmount(SubstanceData sub, float amount)
        {
            if (sub == null) return $"{Mathf.RoundToInt(amount)}";
            switch (sub.State)
            {
                case SubstanceState.DiscretePiece:
                    return $"{Mathf.Max(1, Mathf.RoundToInt(amount))} pcs";
                case SubstanceState.Liquid:
                    return $"{Mathf.Max(1, Mathf.RoundToInt(amount))}ml";
                default:
                    return $"{Mathf.Max(1, Mathf.RoundToInt(amount))}g";
            }
        }

        /// <summary>Returns a clear rejection message if held liquid/item cannot be poured into target.</summary>
        public static string GetPourRejectionReason(GrabbableItem held, UniversalContainer target)
        {
            if (held == null || target == null || held == (IInteractable)target) return null;
            if (target.HasLid && !target.IsLidOpen) return $"[RMB] Open {target.DisplayName} lid first";

            SubstanceData srcSub = null;
            if (held.Kind == ToolKind.MilkJug) srcSub = SubstanceRegistry.Get("milk");
            else if (held.Kind == ToolKind.WaterJug) srcSub = SubstanceRegistry.Get("water");
            else if (held is UniversalContainer heldUc) srcSub = heldUc.GetFirstNonEmptyCompartment()?.CurrentSubstance;

            if (srcSub == null) return null;
            if (target.FindCompatibleCompartment(srcSub) == null)
                return $"Can't pour {srcSub.DisplayName} into {target.DisplayName}";

            return null;
        }

        public static string GetPromptAction(GrabbableItem held, UniversalContainer target, PlayerInteractor interactor)
        {
            if (target == null || held == null || held == target) return null;

            if (target.HasLid && !target.IsLidOpen)
                return $"[RMB] Open {target.DisplayName} Lid First";

            var role = GetToolRole(held);
            var targetComp = target.Primary;
            string overboilTag = (targetComp != null && !targetComp.IsBurnt && targetComp.OverboilSeconds > 0.25f)
                ? " [OVERBOILING!]"
                : "";

            // P2: Channi straining
            if (role == SystemicToolRole.Channi && targetComp != null && !targetComp.IsEmpty &&
                targetComp.CurrentSubstance != null && targetComp.CurrentSubstance.State == SubstanceState.Liquid)
            {
                if (targetComp.IsStrained)
                    return $"{targetComp.DisplayLabel} Already Strained{overboilTag}";
                return $"[E] Strain {targetComp.DisplayLabel} (+Quality){overboilTag}";
            }

            // P5: Spoon / Jhaara scoop & drop
            if (role == SystemicToolRole.Spoon || role == SystemicToolRole.Jhaara)
            {
                if (held.HasLoadedScoop)
                {
                    var loadedSub = MapIngredientIdToSubstance(held.LoadedSpice);
                    string amt = loadedSub != null ? FormatAmount(loadedSub, loadedSub.StandardPortionUnits) + " " : "";
                    string name = loadedSub != null ? loadedSub.DisplayName : held.LoadedSpice.ToString();
                    return $"[E] Add {amt}{name} into {target.DisplayName}{overboilTag}";
                }
                if (targetComp != null && !targetComp.IsEmpty && targetComp.CurrentSubstance != null)
                {
                    string amt = FormatAmount(targetComp.CurrentSubstance, Mathf.Min(targetComp.CurrentAmount, targetComp.CurrentSubstance.StandardPortionUnits));
                    return $"[E] Scoop {amt} {targetComp.DisplayLabel} with {held.DisplayName}{overboilTag}";
                }
            }

            // P6: Legacy Jug -> UniversalContainer (e.g. Water Jug -> Cup/Patila/Dabba!)
            if (held.Kind == ToolKind.WaterJug)
            {
                if (targetComp != null && (targetComp.Quality.IsCursedMix || targetComp.IsBurnt))
                    return $"[E] Rinse {target.DisplayName} Clean";
                return $"[Hold LMB] Pour 120ml Water into {target.DisplayName}{overboilTag}";
            }
            if (held.Kind == ToolKind.MilkJug)
                return $"[Hold LMB] Pour 120ml Milk into {target.DisplayName}{overboilTag}";

            // P6: UniversalContainer <-> UniversalContainer
            if (held is UniversalContainer heldUc)
            {
                var src = heldUc.GetFirstNonEmptyCompartment();
                if (src != null && !src.IsEmpty && src.CurrentSubstance != null)
                {
                    var dst = target.FindCompatibleCompartment(src.CurrentSubstance);
                    if (dst != null)
                    {
                        float portion = Mathf.Min(src.CurrentAmount, src.CurrentSubstance.StandardPortionUnits);
                        string verb = src.CurrentSubstance.State == SubstanceState.Liquid ? "Pour" : "Add";
                        string amt = FormatAmount(src.CurrentSubstance, portion);
                        string channiTag = HasOffhandChanni(interactor) ? " (+Channi Strain)" : "";
                        string fillAllHint = src.CurrentAmount > portion + 1f ? "  ·  [Shift+E] Fill All" : "";
                        return $"[E] {verb} {amt} {src.DisplayLabel} into {target.DisplayName}{channiTag}{fillAllHint}{overboilTag}";
                    }
                }
                else if (targetComp != null && !targetComp.IsEmpty &&
                         heldUc.FindCompatibleCompartment(targetComp.CurrentSubstance) != null)
                {
                    float portion = Mathf.Min(targetComp.CurrentAmount, targetComp.CurrentSubstance.StandardPortionUnits);
                    string verb = targetComp.CurrentSubstance.State == SubstanceState.Liquid ? "Pour" : "Scoop";
                    string amt = FormatAmount(targetComp.CurrentSubstance, portion);
                    return $"[E] {verb} {amt} {targetComp.DisplayLabel} into {heldUc.DisplayName}{overboilTag}";
                }
            }

            // P8: Putting vessel inside Fridge / Cooler
            if (target.Archetype == VesselArchetype.MiniFridge || target.Archetype == VesselArchetype.ColdDrinkCooler)
                return $"[E] Place {held.DisplayName} on {target.DisplayName} Shelf (Cools to 4°C)";

            return null;
        }

        /// <summary>
        /// Evaluates held-to-target interaction through ordered rule layers.
        /// Returns true if an interaction was handled.
        /// </summary>
        public static bool TryInteract(GrabbableItem held, UniversalContainer target, PlayerInteractor interactor, InteractionInputMode mode)
        {
            if (target == null || interactor == null) return false;
            SubstanceCatalogBootstrap.EnsureCatalogLoaded();

            // Secondary mode on container: toggle lid
            if (mode == InteractionInputMode.Secondary)
            {
                if (target.HasLid)
                {
                    target.ToggleLid();
                    return true;
                }
                return false;
            }

            if (held == null || held == target) return false;

            // Gate: cannot interact with contents of a closed lid/door container!
            if (target.HasLid && !target.IsLidOpen)
            {
                target.CheckLidAccessible(true);
                return true; // Consumed to inform player instead of accidentally picking up the closed dabba
            }

            var role = GetToolRole(held);
            var targetComp = target.Primary;

            // ─── P2: Channi Straining ─────────────────────────────────────────
            if (role == SystemicToolRole.Channi && targetComp != null && !targetComp.IsEmpty &&
                targetComp.CurrentSubstance != null && targetComp.CurrentSubstance.State == SubstanceState.Liquid)
            {
                if (targetComp.IsStrained)
                {
                    EconomyDomain.Instance?.RaiseToast($"{targetComp.DisplayLabel} is already strained cleanly!", GamePalette.UiParchmentDark);
                    return true;
                }

                if (held is ChanniStrainer channi)
                {
                    if (channi.IsClogged)
                    {
                        ProceduralAudioBank.Instance?.PlayBad();
                        EconomyDomain.Instance?.RaiseToast("Channi clogged! Smack on Dustbin first!", GamePalette.UiVermilion);
                        return true;
                    }
                    channi.SludgeLevel = Mathf.Min(ChanniStrainer.MaxSludge, channi.SludgeLevel + 1);
                }

                targetComp.IsStrained = true;
                targetComp.Quality.CraftScore01 = Mathf.Min(1f, targetComp.Quality.CraftScore01 + 0.18f);
                ProceduralAudioBank.Instance?.PlayPour();
                GameJuiceFX.Instance?.BurstGoldAt(target.transform.position + Vector3.up * 0.1f);
                EconomyDomain.Instance?.RaiseToast($"Strained {targetComp.DisplayLabel} cleanly! (+Quality)", GamePalette.UiSage);
                return true;
            }

            // ─── P5: Spoon / Jhaara Scooping & Dropping ───────────────────────
            if (role == SystemicToolRole.Spoon || role == SystemicToolRole.Jhaara)
            {
                // Drop loaded spice from Spoon into target container (Patila / Cup / Dabba!)
                if (held.HasLoadedScoop)
                {
                    var sub = MapIngredientIdToSubstance(held.LoadedSpice);
                    if (sub != null)
                    {
                        var dst = target.FindCompatibleCompartment(sub);
                        if (dst != null)
                        {
                            float added = dst.AddSubstance(sub, sub.StandardPortionUnits, 24f);
                            if (added > 0f)
                            {
                                held.HasLoadedScoop = false;
                                held.LoadedSpice = IngredientId.ChaiPatti;
                                if (held.ScoopVisual != null) held.ScoopVisual.SetActive(false);
                                ProceduralAudioBank.Instance?.PlayClink();
                                EconomyDomain.Instance?.RaiseToast($"Added {FormatAmount(sub, added)} {sub.DisplayName} into {target.DisplayName}!", GamePalette.Marigold);
                                return true;
                            }
                        }
                    }
                }
                // Scoop dry/paste/bulk substance FROM open container onto Spoon/Jhaara
                else if (targetComp != null && !targetComp.IsEmpty && targetComp.CurrentSubstance != null)
                {
                    var st = targetComp.CurrentSubstance.State;
                    bool validForTool = (role == SystemicToolRole.Spoon && (st == SubstanceState.DryGranular || st == SubstanceState.Paste)) ||
                                        (role == SystemicToolRole.Jhaara && (st == SubstanceState.BulkFood || st == SubstanceState.DiscretePiece || st == SubstanceState.DryGranular));
                    if (validForTool)
                    {
                        if (TryMapSubstanceIdToIngredientId(targetComp.CurrentSubstance.Id, out var mapped))
                        {
                            string scoopedName = targetComp.CurrentSubstance.DisplayName;
                            targetComp.RemoveAmount(targetComp.CurrentSubstance.StandardPortionUnits);
                            held.LoadedSpice = mapped;
                            held.HasLoadedScoop = true;
                            if (held.ScoopVisual != null) held.ScoopVisual.SetActive(true);
                            ProceduralAudioBank.Instance?.PlayClink();
                            EconomyDomain.Instance?.RaiseToast($"Scooped {scoopedName}!", GamePalette.UiBrass);
                            return true;
                        }
                    }
                }
            }

            // ─── P6a: Legacy WaterJug / MilkJug -> ANY Open UniversalContainer ─
            if (held.Kind == ToolKind.WaterJug || held.Kind == ToolKind.MilkJug)
            {
                string subId = held.Kind == ToolKind.WaterJug ? "water" : "milk";
                var sub = SubstanceRegistry.Get(subId);
                if (sub != null)
                {
                    var dst = target.FindCompatibleCompartment(sub);
                    if (dst != null)
                    {
                        // Water Jug pouring into dirty/cursed/burnt cup rinses it clean first!
                        if (held.Kind == ToolKind.WaterJug && (dst.Quality.IsCursedMix || dst.IsBurnt))
                        {
                            dst.Clear();
                            ProceduralAudioBank.Instance?.PlayPour();
                            EconomyDomain.Instance?.RaiseToast($"Rinsed {target.DisplayName} sparkling clean!", GamePalette.UiSage);
                            return true;
                        }

                        float added = dst.AddSubstance(sub, sub.StandardPortionUnits, held.Kind == ToolKind.MilkJug ? 18f : 22f);
                        if (added > 0f)
                        {
                            ProceduralAudioBank.Instance?.PlayPour();
                            EconomyDomain.Instance?.RaiseToast($"Poured {FormatAmount(sub, added)} {sub.DisplayName} into {target.DisplayName}!", GamePalette.UiSage);
                            return true;
                        }
                    }
                }
            }

            // ─── P6b: UniversalContainer -> UniversalContainer (Two-Way Smart Transfer) ─
            if (held is UniversalContainer heldUc)
            {
                bool fillAll = Keyboard.current != null &&
                               (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

                var heldSrc = heldUc.GetFirstNonEmptyCompartment();
                if (heldSrc != null && !heldSrc.IsEmpty)
                {
                    int offIdx = 1 - interactor.ActiveHand;
                    var offItem = interactor.GetHand(offIdx);
                    bool hasOffChanni = GetToolRole(offItem) == SystemicToolRole.Channi;

                    if (heldUc.TryInstantTransferTo(target, fillAll))
                    {
                        if (hasOffChanni && target.Primary != null &&
                            target.Primary.CurrentSubstance != null &&
                            target.Primary.CurrentSubstance.State == SubstanceState.Liquid)
                        {
                            ApplyOffhandChanniStrain(offItem, target);
                        }
                        return true;
                    }
                }
                // Reverse pull: holding an EMPTY cup/jug and clicking a FILLED patila/ketli/cooler pulls into held vessel!
                else if (targetComp != null && !targetComp.IsEmpty)
                {
                    int offIdx = 1 - interactor.ActiveHand;
                    var offItem = interactor.GetHand(offIdx);
                    bool hasOffChanni = GetToolRole(offItem) == SystemicToolRole.Channi;

                    if (target.TryInstantTransferTo(heldUc, fillAll))
                    {
                        if (hasOffChanni && heldUc.Primary != null &&
                            heldUc.Primary.CurrentSubstance != null &&
                            heldUc.Primary.CurrentSubstance.State == SubstanceState.Liquid)
                        {
                            ApplyOffhandChanniStrain(offItem, heldUc);
                        }
                        return true;
                    }
                }
            }

            // ─── P8: Shelving inside MiniFridge / ColdDrinkCooler (Active Cooling toward 4°C) ─
            if (target.Archetype == VesselArchetype.MiniFridge || target.Archetype == VesselArchetype.ColdDrinkCooler)
            {
                var placeable = held.GetComponent<PlaceableItem>();
                if (placeable != null)
                {
                    var slots = target.GetComponentsInChildren<SnapShelfSlot>(true);
                    for (int i = 0; i < slots.Length; i++)
                    {
                        if (slots[i] != null && slots[i].CanSnap(placeable))
                        {
                            interactor.DetachActiveForPlacement();
                            held.PlaceAt(slots[i].transform.position, slots[i].transform.rotation, slots[i].transform, true);
                            slots[i].SnapItem(placeable);
                            ProceduralAudioBank.Instance?.PlayPop();
                            EconomyDomain.Instance?.RaiseToast($"Placed {held.DisplayName} inside {target.DisplayName} (Cooling toward 4°C).", GamePalette.UiSage);
                            return true;
                        }
                    }
                }

                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast($"{target.DisplayName} shelves are full! Take an item out first.", GamePalette.UiVermilion);
                return true;
            }

            return false;
        }

        private static bool HasOffhandChanni(PlayerInteractor interactor)
        {
            if (interactor == null) return false;
            var offItem = interactor.GetHand(1 - interactor.ActiveHand);
            return GetToolRole(offItem) == SystemicToolRole.Channi;
        }

        private static void ApplyOffhandChanniStrain(GrabbableItem offItem, UniversalContainer receivingVessel)
        {
            if (receivingVessel == null || receivingVessel.Primary == null) return;
            var comp = receivingVessel.Primary;
            if (comp.IsStrained) return;

            if (offItem is ChanniStrainer channi)
            {
                if (channi.IsClogged)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast("Off-hand Channi clogged — poured unstrained! Smack Channi on Dustbin.", GamePalette.UiVermilion);
                    return;
                }
                channi.SludgeLevel = Mathf.Min(ChanniStrainer.MaxSludge, channi.SludgeLevel + 1);
            }

            comp.IsStrained = true;
            comp.Quality.CraftScore01 = Mathf.Min(1f, comp.Quality.CraftScore01 + 0.15f);
            GameJuiceFX.Instance?.BurstGoldAt(receivingVessel.transform.position + Vector3.up * 0.08f);
            EconomyDomain.Instance?.RaiseToast($"Strained through off-hand Channi (+Quality)!", GamePalette.UiSage);
        }

        public static SubstanceData MapIngredientIdToSubstance(IngredientId id)
        {
            SubstanceCatalogBootstrap.EnsureCatalogLoaded();
            switch (id)
            {
                case IngredientId.Water: return SubstanceRegistry.Get("water");
                case IngredientId.Milk: return SubstanceRegistry.Get("milk");
                case IngredientId.ChaiPatti: return SubstanceRegistry.Get("chai_patti");
                case IngredientId.Sugar: return SubstanceRegistry.Get("sugar");
                case IngredientId.Adrak: return SubstanceRegistry.Get("adrak");
                case IngredientId.Elaichi: return SubstanceRegistry.Get("elaichi");
                case IngredientId.KaliMirch: return SubstanceRegistry.Get("kali_mirch");
                case IngredientId.Gud: return SubstanceRegistry.Get("gud");
                default: return null;
            }
        }

        public static SubstanceData MapSubstanceKeyToSubstance(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            SubstanceCatalogBootstrap.EnsureCatalogLoaded();
            switch (key.ToLowerInvariant())
            {
                case "water": return SubstanceRegistry.Get("water");
                case "milk": return SubstanceRegistry.Get("milk");
                case "chai_patti": return SubstanceRegistry.Get("chai_patti");
                case "sugar": return SubstanceRegistry.Get("sugar");
                case "adrak": return SubstanceRegistry.Get("adrak");
                case "elaichi": return SubstanceRegistry.Get("elaichi");
                case "kali_mirch": return SubstanceRegistry.Get("kali_mirch");
                case "gud": return SubstanceRegistry.Get("gud");
                case "lemon": return SubstanceRegistry.Get("lemon");
                case "salt": return SubstanceRegistry.Get("salt");
                case "coffee": return SubstanceRegistry.Get("coffee");
                case "maggi": return SubstanceRegistry.Get("maggi");
                default: return SubstanceRegistry.Get(key.ToLowerInvariant());
            }
        }

        public static bool TryMapSubstanceIdToIngredientId(string subId, out IngredientId id)
        {
            id = IngredientId.ChaiPatti;
            if (string.IsNullOrEmpty(subId)) return false;
            switch (subId.ToLowerInvariant())
            {
                case "water": id = IngredientId.Water; return true;
                case "milk": id = IngredientId.Milk; return true;
                case "chai_patti": id = IngredientId.ChaiPatti; return true;
                case "sugar": id = IngredientId.Sugar; return true;
                case "adrak": id = IngredientId.Adrak; return true;
                case "elaichi": id = IngredientId.Elaichi; return true;
                case "kali_mirch": id = IngredientId.KaliMirch; return true;
                case "gud": id = IngredientId.Gud; return true;
                default: return false;
            }
        }
    }
}
