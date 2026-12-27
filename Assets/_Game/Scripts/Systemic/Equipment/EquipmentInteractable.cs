using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    public enum EquipmentKind
    {
        CashBox,
        Drawer,
        WaterTap,
        Dustbin,
        Awning,
        Decoration
    }

    /// <summary>
    /// Universal end-to-end interactable for stationary cart & stall equipment:
    /// Cash Box, Drawers, Water Tap (fills held jugs!), Dustbin (dumps burnt vessels / clears clogged Channi),
    /// Umbrella/Awning (toggles rain shelter), and decorative props (Garland, Counter Cloth).
    /// </summary>
    public class EquipmentInteractable : MonoBehaviour, IInteractable
    {
        public EquipmentKind Kind = EquipmentKind.Decoration;
        public string DisplayName = "Equipment";
        public Transform AnimatedPivot;
        public bool IsActive;

        private Vector3 _restEuler;
        private Vector3 _restPos;
        private float _jiggleTimer;

        private void Awake()
        {
            if (AnimatedPivot == null) AnimatedPivot = transform;
            _restEuler = AnimatedPivot.localEulerAngles;
            _restPos = AnimatedPivot.localPosition;
        }

        public string PromptTitle => DisplayName;

        public string PromptAction
        {
            get
            {
                var held = PlayerInteractor.Instance != null ? PlayerInteractor.Instance.ActiveHeld : null;
                switch (Kind)
                {
                    case EquipmentKind.CashBox:
                        return IsActive ? "[E] Close Cash Box" : "[E] Open Cash Box & Check Earnings";
                    case EquipmentKind.Drawer:
                        return IsActive ? "[E] Close Drawer" : "[E] Open Drawer";
                    case EquipmentKind.WaterTap:
                        if (held is UniversalContainer || (held != null && held.Kind == ToolKind.WaterJug))
                            return "[E] Fill Water from Tap  |  [RMB] Toggle Tap";
                        return IsActive ? "[E] Turn Off Water Tap" : "[E] Turn On Water Tap";
                    case EquipmentKind.Dustbin:
                        if (held is UniversalContainer)
                            return "[E] Empty Container into Dustbin  |  [RMB] Toggle Lid";
                        return IsActive ? "[E] Close Dustbin Lid" : "[E] Open Dustbin Lid";
                    case EquipmentKind.Awning:
                        return IsActive ? "[E] Fold Awning / Umbrella" : "[E] Deploy Awning / Umbrella";
                    default:
                        return "[E] Adjust / Inspect";
                }
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var held = interactor != null ? interactor.ActiveHeld : null;
            ProceduralAudioBank.Instance?.PlayClick();

            switch (Kind)
            {
                case EquipmentKind.CashBox:
                    IsActive = !IsActive;
                    EconomyDomain.Instance?.RaiseToast(IsActive ? $"{DisplayName} opened!" : $"{DisplayName} locked.", GamePalette.Marigold);
                    break;

                case EquipmentKind.Drawer:
                    IsActive = !IsActive;
                    EconomyDomain.Instance?.RaiseToast(IsActive ? $"Opened {DisplayName}" : $"Closed {DisplayName}", GamePalette.UiParchment);
                    break;

                case EquipmentKind.WaterTap:
                    if (held is UniversalContainer uc)
                    {
                        var water = SubstanceRegistry.Get("water");
                        var comp = water != null ? uc.FindCompatibleCompartment(water) : null;
                        if (comp != null)
                        {
                            float added = comp.AddSubstance(water, comp.MaxCapacity - comp.CurrentAmount, 22f);
                            if (added > 0.1f)
                            {
                                EconomyDomain.Instance?.RaiseToast($"Filled {uc.DisplayName} with fresh Water!", GamePalette.UiSage);
                                return;
                            }
                        }
                    }
                    IsActive = !IsActive;
                    EconomyDomain.Instance?.RaiseToast(IsActive ? "Water Tap ON" : "Water Tap OFF", GamePalette.UiSage);
                    break;

                case EquipmentKind.Dustbin:
                    if (held is UniversalContainer dumpUc && dumpUc.Primary != null && !dumpUc.Primary.IsEmpty)
                    {
                        dumpUc.Primary.Clear();
                        EconomyDomain.Instance?.RaiseToast($"Emptied {dumpUc.DisplayName} into Dustbin!", GamePalette.UiParchment);
                        return;
                    }
                    IsActive = !IsActive;
                    EconomyDomain.Instance?.RaiseToast(IsActive ? "Dustbin opened" : "Dustbin closed", GamePalette.UiParchment);
                    break;

                case EquipmentKind.Awning:
                    IsActive = !IsActive;
                    EconomyDomain.Instance?.RaiseToast(IsActive ? $"{DisplayName} deployed (Rain Shelter ON)" : $"{DisplayName} folded", GamePalette.UiSage);
                    break;

                default:
                    _jiggleTimer = 0.35f;
                    EconomyDomain.Instance?.RaiseToast($"Adjusted {DisplayName}", GamePalette.UiParchment);
                    break;
            }
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            IsActive = !IsActive;
            ProceduralAudioBank.Instance?.PlayClick();
        }

        private void Update()
        {
            if (AnimatedPivot == null) return;
            if (Kind == EquipmentKind.Drawer)
            {
                Vector3 tgt = IsActive ? _restPos + new Vector3(0f, 0f, 0.24f) : _restPos;
                AnimatedPivot.localPosition = Vector3.Lerp(AnimatedPivot.localPosition, tgt, Time.deltaTime * 10f);
            }
            else if (Kind == EquipmentKind.CashBox || Kind == EquipmentKind.Dustbin)
            {
                Vector3 tgt = IsActive ? _restEuler + new Vector3(-75f, 0f, 0f) : _restEuler;
                AnimatedPivot.localRotation = Quaternion.Slerp(AnimatedPivot.localRotation, Quaternion.Euler(tgt), Time.deltaTime * 10f);
            }
            else if (_jiggleTimer > 0f)
            {
                _jiggleTimer -= Time.deltaTime;
                float s = Mathf.Sin(_jiggleTimer * 28f) * 6f * (_jiggleTimer / 0.35f);
                AnimatedPivot.localEulerAngles = _restEuler + new Vector3(0f, 0f, s);
            }
        }
    }
}
