using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// Reusable Mumbai tapri crate where customers drop dirty Cutting Glasses after sipping.
    /// Press [E] to pick up dirty glasses and carry them to the DishwasherUnit!
    /// </summary>
    public class UsedGlassCrate : MonoBehaviour, IInteractable
    {
        public static UsedGlassCrate Instance { get; private set; }

        public int MaxCapacity = 6;
        public int DirtyGlassCount { get; private set; }

        private readonly List<GameObject> _visualGlasses = new List<GameObject>();

        public string PromptTitle => $"Used Glass Crate ({DirtyGlassCount}/{MaxCapacity})";
        public string PromptAction => DirtyGlassCount > 0 ? "[E] Pick Up Dirty Glass (for Dishwasher)" : "Empty Crate (Customers Return Glasses Here)";

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void DepositDirtyGlass()
        {
            if (DirtyGlassCount >= MaxCapacity) return;
            DirtyGlassCount++;
            ProceduralAudioBank.Instance?.PlayClink();
            RefreshVisuals();
        }

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            if (DirtyGlassCount <= 0)
            {
                EconomyDomain.Instance?.RaiseToast("No dirty glasses in crate yet.", GamePalette.UiBrass);
                return;
            }
            if (interactor == null || interactor.FindFreeHand() == -1)
            {
                EconomyDomain.Instance?.RaiseToast("Free a hand first to pick up dirty glasses!", GamePalette.UiVermilion);
                return;
            }

            DirtyGlassCount--;
            RefreshVisuals();

            var go = new GameObject("Dirty_CuttingGlass");
            go.transform.position = transform.position + Vector3.up * 0.25f;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.08f, 0.10f, 0.08f);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var cup = go.AddComponent<CupItem>();
            cup.Type = CupType.CuttingGlass;
            cup.DisplayName = "Dirty Cutting Glass";
            BlenderAssetIntegrator.TryAttachByKey(go, "Cup_CuttingGlass", Vector3.zero, Vector3.zero, 0.09f, true, false);
            interactor.Grab(cup);
            ProceduralAudioBank.Instance?.PlayClink();
            EconomyDomain.Instance?.RaiseToast("Carry dirty glass to Dishwasher!", GamePalette.UiBrass);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        private void RefreshVisuals()
        {
            for (int i = _visualGlasses.Count - 1; i >= 0; i--)
                if (_visualGlasses[i] != null) Destroy(_visualGlasses[i]);
            _visualGlasses.Clear();

            for (int i = 0; i < DirtyGlassCount; i++)
            {
                int col = i % 3;
                int row = i / 3;
                var slot = new GameObject($"DirtyGlass_{i}");
                slot.transform.SetParent(transform, false);
                slot.transform.localPosition = new Vector3(-0.10f + col * 0.10f, 0.03f, -0.05f + row * 0.10f);
                BlenderAssetIntegrator.TryAttachByKey(slot, "Cup_CuttingGlass", Vector3.zero, Vector3.zero, 0.09f, true, false);
                _visualGlasses.Add(slot);
            }
        }
    }
}
