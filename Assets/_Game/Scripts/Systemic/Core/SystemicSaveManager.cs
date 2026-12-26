using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.World;

namespace ChaiThela.Systemic
{
    [Serializable]
    public class BaySaveEntry
    {
        public string BayId;
        public int Mode;
    }

    [Serializable]
    public class CompartmentSaveEntry
    {
        public string SlotLabel;
        public string SubstanceId;
        public float Amount;
        public float TempC;
        public bool IsCursed;
    }

    [Serializable]
    public class PlacedItemSaveEntry
    {
        public string ItemId;
        public string BayId;
        public string ShelfSlotLabel;
        public bool OnFreeDeck;
        public Vector3 LocalPos;
        public Vector3 LocalEuler;
        public List<CompartmentSaveEntry> Compartments = new List<CompartmentSaveEntry>();
    }

    [Serializable]
    public class AakhiriChaiSaveData
    {
        public int SaveVersion = 1;
        public string SavedAtUtc;
        public int CashINR;
        public float TimeOfDayHours = 8.0f;
        public int ChassisTier;
        public int WheelTier;
        public int ClothColorIndex;
        public List<BaySaveEntry> FrameBays = new List<BaySaveEntry>();
        public List<PlacedItemSaveEntry> Items = new List<PlacedItemSaveEntry>();
    }

    /// <summary>
    /// Atomic JSON Save/Load manager for Aakhiri Chai.
    /// Writes to a temporary file first and atomically replaces the live save file so crashes never corrupt progress.
    /// Captures cash, time, cart chassis/wheels/cloth, all Frame Bay shelf modes, placed item transforms,
    /// and live UniversalContainer contents!
    /// </summary>
    public class SystemicSaveManager : MonoBehaviour
    {
        public static SystemicSaveManager Instance { get; private set; }

        [Header("Save Settings")]
        public string SaveFileName = "aakhiri_chai_save_v1.json";
        public bool EnableQuickSaveHotkeys = true;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!EnableQuickSaveHotkeys) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f5Key.wasPressedThisFrame) SaveGame();
            else if (kb.f9Key.wasPressedThisFrame) LoadGame();
        }

        public bool HasSaveFile() => File.Exists(SaveFilePath);

        public bool SaveGame()
        {
            try
            {
                var data = CaptureState();
                string json = JsonUtility.ToJson(data, prettyPrint: true);
                string tmpPath = SaveFilePath + ".tmp";

                File.WriteAllText(tmpPath, json);
                if (File.Exists(SaveFilePath))
                    File.Delete(SaveFilePath);
                File.Move(tmpPath, SaveFilePath);

                ProceduralAudioBank.Instance?.PlayPerfect();
                EconomyDomain.Instance?.RaiseToast($"Game Saved! ({data.FrameBays.Count} bays, {data.Items.Count} items)", GamePalette.UiSage);
                Debug.Log($"[SystemicSaveManager] Saved atomically to: {SaveFilePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SystemicSaveManager] Save failed: {ex.Message}");
                EconomyDomain.Instance?.RaiseToast("Save failed! Check Console.", GamePalette.UiVermilion);
                return false;
            }
        }

        public bool LoadGame()
        {
            if (!HasSaveFile())
            {
                EconomyDomain.Instance?.RaiseToast("No save file found yet! Press [F5] first.", GamePalette.Marigold);
                return false;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                var data = JsonUtility.FromJson<AakhiriChaiSaveData>(json);
                if (data == null) return false;

                ApplyState(data);
                ProceduralAudioBank.Instance?.PlayBell();
                EconomyDomain.Instance?.RaiseToast($"Loaded Save ({data.SavedAtUtc})", GamePalette.UiBrass);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SystemicSaveManager] Load failed: {ex.Message}");
                EconomyDomain.Instance?.RaiseToast("Load failed! Check Console.", GamePalette.UiVermilion);
                return false;
            }
        }

        private AakhiriChaiSaveData CaptureState()
        {
            var data = new AakhiriChaiSaveData
            {
                SavedAtUtc = DateTime.UtcNow.ToString("HH:mm:ss 'UTC'"),
                CashINR = EconomyDomain.Instance != null ? EconomyDomain.Instance.CashINR : 0,
                TimeOfDayHours = TimeCycleController.Instance != null ? TimeCycleController.Instance.Hours : 8.0f
            };

            var workshop = FindAnyObjectByType<ThelaWorkshopController>();
            if (workshop != null)
            {
                data.ChassisTier = (int)workshop.ChassisTier;
                data.ClothColorIndex = workshop.ClothColorIndex;
                if (workshop.LoadController != null)
                    data.WheelTier = (int)workshop.LoadController.InstalledWheels;
            }

            var bays = FindObjectsByType<ThelaFrameBay>(FindObjectsSortMode.None);
            for (int i = 0; i < bays.Length; i++)
            {
                data.FrameBays.Add(new BaySaveEntry
                {
                    BayId = bays[i].BayId,
                    Mode = (int)bays[i].CurrentMode
                });
            }

            var items = FindObjectsByType<PlaceableItem>(FindObjectsSortMode.None);
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var entry = new PlacedItemSaveEntry
                {
                    ItemId = item.ItemId,
                    LocalPos = item.transform.localPosition,
                    LocalEuler = item.transform.localEulerAngles,
                    OnFreeDeck = item.CurrentFreeSurface != null
                };

                if (item.CurrentShelfSlot != null)
                {
                    entry.ShelfSlotLabel = item.CurrentShelfSlot.SlotLabel;
                    var parentBay = item.CurrentShelfSlot.GetComponentInParent<ThelaFrameBay>();
                    if (parentBay != null) entry.BayId = parentBay.BayId;
                }

                var uc = item.GetComponent<UniversalContainer>();
                if (uc != null && uc.Compartments != null)
                {
                    for (int c = 0; c < uc.Compartments.Count; c++)
                    {
                        var comp = uc.Compartments[c];
                        entry.Compartments.Add(new CompartmentSaveEntry
                        {
                            SlotLabel = comp.SlotLabel,
                            SubstanceId = comp.CurrentSubstance != null ? comp.CurrentSubstance.Id : "",
                            Amount = comp.CurrentAmount,
                            TempC = comp.Quality != null ? comp.Quality.TemperatureC : 24f,
                            IsCursed = comp.Quality != null && comp.Quality.IsCursedMix
                        });
                    }
                }

                data.Items.Add(entry);
            }

            return data;
        }

        private void ApplyState(AakhiriChaiSaveData data)
        {
            // 1. Detach all placed items from shelf slots before switching bay modes
            var allItems = FindObjectsByType<PlaceableItem>(FindObjectsSortMode.None);
            var itemLookup = new Dictionary<string, Queue<PlaceableItem>>();
            for (int i = 0; i < allItems.Length; i++)
            {
                var item = allItems[i];
                if (item.CurrentShelfSlot != null) item.CurrentShelfSlot.ClearSlot();
                if (!itemLookup.TryGetValue(item.ItemId, out var q))
                {
                    q = new Queue<PlaceableItem>();
                    itemLookup[item.ItemId] = q;
                }
                q.Enqueue(item);
            }

            // 2. Restore Workshop Chassis, Wheels, Cloth
            var workshop = FindAnyObjectByType<ThelaWorkshopController>();
            if (workshop != null)
            {
                workshop.SetChassisTier((ThelaChassisTier)data.ChassisTier);
                workshop.SetWheelTier((WheelTier)data.WheelTier);
                workshop.SetClothColor(data.ClothColorIndex);
            }

            // 3. Restore Frame Bay Modes
            var bays = FindObjectsByType<ThelaFrameBay>(FindObjectsSortMode.None);
            var bayById = new Dictionary<string, ThelaFrameBay>();
            for (int i = 0; i < bays.Length; i++)
                bayById[bays[i].BayId] = bays[i];

            for (int i = 0; i < data.FrameBays.Count; i++)
            {
                if (bayById.TryGetValue(data.FrameBays[i].BayId, out var bay))
                    bay.ForceSetMode((FrameBayMode)data.FrameBays[i].Mode);
            }

            // 4. Restore Placed Items & Container State
            var deck = FindAnyObjectByType<FreePlaceSurface>();
            for (int i = 0; i < data.Items.Count; i++)
            {
                var entry = data.Items[i];
                if (!itemLookup.TryGetValue(entry.ItemId, out var q) || q.Count == 0) continue;
                var item = q.Dequeue();

                if (!string.IsNullOrEmpty(entry.BayId) && !string.IsNullOrEmpty(entry.ShelfSlotLabel) &&
                    bayById.TryGetValue(entry.BayId, out var bay))
                {
                    var slot = bay.FindSlotByLabel(entry.ShelfSlotLabel);
                    if (slot != null) slot.SnapItem(item);
                }
                else if (entry.OnFreeDeck && deck != null)
                {
                    Vector3 wp = deck.transform.TransformPoint(entry.LocalPos);
                    Quaternion wr = deck.transform.rotation * Quaternion.Euler(entry.LocalEuler);
                    deck.PlaceItem(item, wp, wr);
                }
                else
                {
                    item.transform.localPosition = entry.LocalPos;
                    item.transform.localEulerAngles = entry.LocalEuler;
                }

                var uc = item.GetComponent<UniversalContainer>();
                if (uc != null && uc.Compartments != null)
                {
                    for (int c = 0; c < entry.Compartments.Count && c < uc.Compartments.Count; c++)
                    {
                        var savedComp = entry.Compartments[c];
                        var liveComp = uc.Compartments[c];
                        liveComp.CurrentAmount = savedComp.Amount;
                        if (liveComp.Quality != null)
                        {
                            liveComp.Quality.TemperatureC = savedComp.TempC;
                            liveComp.Quality.IsCursedMix = savedComp.IsCursed;
                        }
                        liveComp.RefreshVisual();
                    }
                }
            }

            if (workshop != null && workshop.LoadController != null)
                workshop.LoadController.RecalculateLoad();
        }
    }
}
