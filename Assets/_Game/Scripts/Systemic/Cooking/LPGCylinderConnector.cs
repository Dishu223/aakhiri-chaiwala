using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Audio;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Interactive LPG Cylinder fuel-line connector.
    /// Supports interactive hose pickup ([E] when disconnected or [RMB] anytime) with a live sagging
    /// orange rubber LineRenderer from cylinder valve to player hand, multi-burner manifold attach
    /// to ANY stove (1-burner, 2-burner, 4-burner) on [E], and auto-disconnect past 2.8m.
    /// </summary>
    public class LPGCylinderConnector : MonoBehaviour, IInteractable
    {
        public static LPGCylinderConnector ActiveCarriedHose { get; private set; }

        [Header("LPG State")]
        [Range(0f, 1f)]
        public float FuelRemaining01 = 1f;

        [Header("Regulator Valve (v3)")]
        public bool IsValveOpen = true;
        public Transform ValveWheelTransform;
        public Renderer PressureGaugeRenderer;
        private float _valveAngle;
        private MaterialPropertyBlock _gaugeMpb;
        public bool HasLiveGasPressure => IsValveOpen && FuelRemaining01 > 0.001f;
        public bool IsConnected;
        public float MaxHoseDistance = 2.8f;
        public Vector3 NozzleLocalOffset = new Vector3(0f, 0.52f, 0f);

        [Header("Connected Burners")]
        public List<ModularGasBurner> ConnectedBurners = new List<ModularGasBurner>();

        public bool IsHoseCarried => ActiveCarriedHose == this;

        private LineRenderer _hose;
        private readonly Vector3[] _curvePoints = new Vector3[11];
        private PlayerInteractor _carryingInteractor;
        private Transform _connectedStoveRoot;

        public string PromptTitle => $"LPG Cylinder ({Mathf.RoundToInt(FuelRemaining01 * 100f)}% · Valve {(IsValveOpen ? "OPEN" : "CLOSED")})";

        public string PromptAction
        {
            get
            {
                if (IsHoseCarried)
                    return "[RMB] Aim at Stove to Connect Pipe  |  [RMB] Drop Hose";
                if (IsConnected)
                    return $"[E] {(IsValveOpen ? "Close" : "Open")} Regulator Valve  |  [RMB] Grab Gas Pipe";
                if (FuelRemaining01 < 0.99f)
                    return $"[E] {(IsValveOpen ? "Close" : "Open")} Valve  |  [RMB] Grab Gas Pipe  |  [Shift+RMB] Swap Full";
                return $"[E] {(IsValveOpen ? "Close" : "Open")} Regulator Valve  |  [RMB] Grab Gas Pipe";
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            IsValveOpen = !IsValveOpen;
            ProceduralAudioBank.Instance?.PlayClick();
            for (int i = 0; i < ConnectedBurners.Count; i++)
            {
                if (ConnectedBurners[i] == null) continue;
                ConnectedBurners[i].IsConnectedToCylinder = HasLiveGasPressure;
                if (!HasLiveGasPressure && ConnectedBurners[i].GasState != BurnerGasState.Off)
                    ConnectedBurners[i].TurnOff();
            }
            EconomyDomain.Instance?.RaiseToast(
                IsValveOpen ? "LPG Regulator Valve OPENED (Gas Flowing)" : "LPG Regulator Valve CLOSED (Gas Cut Off)",
                IsValveOpen ? GamePalette.UiSage : GamePalette.UiParchment);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor)
        {
            if (IsHoseCarried)
            {
                DropCarriedHose(false);
                return;
            }
            bool shiftHeld = UnityEngine.InputSystem.Keyboard.current != null &&
                             (UnityEngine.InputSystem.Keyboard.current.leftShiftKey.isPressed ||
                              UnityEngine.InputSystem.Keyboard.current.rightShiftKey.isPressed);
            if (shiftHeld && !IsConnected && FuelRemaining01 < 0.99f)
            {
                FuelRemaining01 = 1f;
                ProceduralAudioBank.Instance?.PlayClink();
                EconomyDomain.Instance?.RaiseToast("Swapped in a fresh 100% LPG Cylinder!", GamePalette.UiSage);
                return;
            }
            PickupHose(interactor);
        }


        private void Update()
        {
            if (ValveWheelTransform != null)
            {
                float targetAngle = IsValveOpen ? 90f : 0f;
                _valveAngle = Mathf.Lerp(_valveAngle, targetAngle, Time.deltaTime * 10f);
                ValveWheelTransform.localEulerAngles = new Vector3(0f, _valveAngle, 0f);
            }

            if (IsHoseCarried)
            {
                EnsureHoseRenderer();
                UpdateHoseVisual(GetCarriedHandWorldPos());
                return;
            }

            if (!IsConnected || _connectedStoveRoot == null)
            {
                if (_hose != null) _hose.enabled = false;
                return;
            }

            float dist = Vector3.Distance(transform.position, _connectedStoveRoot.position);
            if (dist > MaxHoseDistance)
            {
                DisconnectAll(false);
                return;
            }

            for (int i = 0; i < ConnectedBurners.Count; i++)
            {
                var b = ConnectedBurners[i];
                if (b == null) continue;
                b.IsConnectedToCylinder = HasLiveGasPressure;
                if (b.GasState == BurnerGasState.Lit || b.GasState == BurnerGasState.HissingUnlit)
                {
                    FuelRemaining01 = Mathf.Max(0f, FuelRemaining01 - b.GasBurnRatePerSec * 0.004f * Time.deltaTime);
                    if (!HasLiveGasPressure)
                    {
                        b.TurnOff();
                        b.IsConnectedToCylinder = false;
                    }
                }
            }

            EnsureHoseRenderer();
            UpdateHoseVisual(_connectedStoveRoot.position + new Vector3(0f, 0.04f, 0.14f));
        }

        public void PickupHose(PlayerInteractor interactor)
        {
            if (ActiveCarriedHose != null && ActiveCarriedHose != this)
                ActiveCarriedHose.DropCarriedHose(true);

            if (IsConnected)
                DisconnectAll(silent: true);

            ActiveCarriedHose = this;
            _carryingInteractor = interactor != null ? interactor : PlayerInteractor.Instance;
            EnsureHoseRenderer();
            ProceduralAudioBank.Instance?.PlayClick();
            EconomyDomain.Instance?.RaiseToast("Picked up LPG hose! Aim at any stove & press [RMB] to attach ([RMB] elsewhere to drop).", GamePalette.Marigold);
        }

        public void DropCarriedHose(bool silent = false)
        {
            if (ActiveCarriedHose == this)
                ActiveCarriedHose = null;
            _carryingInteractor = null;
            if (!IsConnected && _hose != null)
                _hose.enabled = false;
            if (!silent)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast("Dropped LPG gas hose.", GamePalette.UiParchmentDark);
            }
        }

        public bool TryAttachToStove(Transform stoveTarget, bool silent = false)
        {
            if (stoveTarget == null) return false;

            Transform stoveRoot = ResolveStoveRoot(stoveTarget);
            var stoveBurners = CollectStoveBurners(stoveRoot);
            if (stoveBurners.Count == 0)
            {
                if (!silent)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast("Aim at a gas stove or burner to attach the LPG hose!", GamePalette.UiVermilion);
                }
                return false;
            }

            float minDist = float.MaxValue;
            for (int i = 0; i < stoveBurners.Count; i++)
            {
                float d = Vector3.Distance(transform.position, stoveBurners[i].transform.position);
                if (d < minDist) minDist = d;
            }

            if (minDist > MaxHoseDistance)
            {
                if (!silent)
                {
                    ProceduralAudioBank.Instance?.PlayBad();
                    EconomyDomain.Instance?.RaiseToast($"Stove is too far ({minDist:0.1}m)! Move LPG Cylinder within {MaxHoseDistance:0.0}m.", GamePalette.UiVermilion);
                }
                return false;
            }

            DisconnectAll(silent: true);
            if (ActiveCarriedHose == this) ActiveCarriedHose = null;
            _carryingInteractor = null;
            _connectedStoveRoot = stoveRoot;

            for (int i = 0; i < stoveBurners.Count; i++)
            {
                var b = stoveBurners[i];
                if (b == null) continue;
                b.IsConnectedToCylinder = HasLiveGasPressure;
                ConnectedBurners.Add(b);
            }

            IsConnected = ConnectedBurners.Count > 0;
            if (IsConnected && !silent)
            {
                ProceduralAudioBank.Instance?.PlayPop();
                EconomyDomain.Instance?.RaiseToast($"Connected LPG hose to {ConnectedBurners.Count} burner(s)!", GamePalette.UiSage);
            }
            return IsConnected;
        }

        public bool TryConnectNearestStove(bool silent)
        {
            ConnectedBurners.Clear();
            _connectedStoveRoot = null;
            var allBurners = Object.FindObjectsByType<ModularGasBurner>(FindObjectsSortMode.None);
            ModularGasBurner nearest = null;
            float bestDist = MaxHoseDistance;

            for (int i = 0; i < allBurners.Length; i++)
            {
                var b = allBurners[i];
                if (b == null) continue;
                float d = Vector3.Distance(transform.position, b.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    nearest = b;
                }
            }

            if (nearest != null)
                return TryAttachToStove(nearest.transform, silent);

            IsConnected = false;
            if (!silent)
            {
                ProceduralAudioBank.Instance?.PlayBad();
                EconomyDomain.Instance?.RaiseToast("Move LPG Cylinder closer to a gas stove to connect!", GamePalette.UiVermilion);
            }
            return false;
        }

        public void DisconnectAll()
        {
            DisconnectAll(false);
        }

        public void DisconnectAll(bool silent)
        {
            for (int i = 0; i < ConnectedBurners.Count; i++)
            {
                if (ConnectedBurners[i] != null)
                {
                    ConnectedBurners[i].TurnOff();
                    ConnectedBurners[i].IsConnectedToCylinder = false;
                }
            }
            ConnectedBurners.Clear();
            _connectedStoveRoot = null;
            IsConnected = false;
            if (!IsHoseCarried && _hose != null) _hose.enabled = false;
            if (!silent)
            {
                ProceduralAudioBank.Instance?.PlayClick();
                EconomyDomain.Instance?.RaiseToast("Disconnected LPG gas hose.", GamePalette.UiParchmentDark);
            }
        }

        private static Transform ResolveStoveRoot(Transform target)
        {
            if (target == null) return null;

            var placeable = target.GetComponentInParent<PlaceableItem>();
            if (placeable != null && placeable.GetComponentsInChildren<ModularGasBurner>(true).Length > 0)
                return placeable.transform;

            var multi = target.GetComponentInParent<ChaiThela.Advanced.MultiBurnerStove>();
            if (multi != null)
                return multi.transform;

            Transform cur = target;
            Transform bestRoot = target;
            int bestCount = target.GetComponentsInChildren<ModularGasBurner>(true).Length;
            while (cur != null && cur.parent != null)
            {
                // Stop climbing before reaching a Thela cart or scene root
                if (cur.parent.GetComponent<ThelaController>() != null ||
                    cur.parent.GetComponent<ThelaLoadAndWobbleController>() != null ||
                    cur.parent.GetComponent<ChaiThela.Advanced.AdvancedThelaController>() != null)
                    break;

                int parentCount = cur.parent.GetComponentsInChildren<ModularGasBurner>(true).Length;
                if (parentCount > bestCount && parentCount <= 6)
                {
                    bestCount = parentCount;
                    bestRoot = cur.parent;
                }
                else if (bestCount > 0 && parentCount == bestCount)
                {
                    // Keep climbing one level only if it's still a stove container
                    if (cur.parent.name.ToLowerInvariant().Contains("stove") || cur.parent.name.ToLowerInvariant().Contains("burner"))
                        bestRoot = cur.parent;
                    else
                        break;
                }
                cur = cur.parent;
            }
            return bestRoot;
        }

        private static List<ModularGasBurner> CollectStoveBurners(Transform stoveRoot)
        {
            var list = new List<ModularGasBurner>();
            if (stoveRoot == null) return list;

            var found = stoveRoot.GetComponentsInChildren<ModularGasBurner>(true);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && !list.Contains(found[i]))
                    list.Add(found[i]);
            }

            if (list.Count == 0)
            {
                var parentBurner = stoveRoot.GetComponentInParent<ModularGasBurner>();
                if (parentBurner != null) list.Add(parentBurner);
            }
            return list;
        }

        private Vector3 GetCarriedHandWorldPos()
        {
            var interactor = _carryingInteractor != null ? _carryingInteractor : PlayerInteractor.Instance;
            if (interactor != null)
            {
                if (interactor.HoldPoint != null)
                    return interactor.HoldPoint.position + interactor.HoldPoint.right * 0.14f + Vector3.down * 0.08f;
                if (interactor.RayOrigin != null)
                    return interactor.RayOrigin.position + interactor.RayOrigin.forward * 0.65f + Vector3.down * 0.18f;
            }
            return transform.TransformPoint(NozzleLocalOffset) + Vector3.up * 0.25f;
        }

        private void EnsureHoseRenderer()
        {
            if (_hose != null) return;
            _hose = gameObject.GetComponent<LineRenderer>();
            if (_hose == null) _hose = gameObject.AddComponent<LineRenderer>();
            _hose.positionCount = _curvePoints.Length;
            _hose.startWidth = 0.017f;
            _hose.endWidth = 0.017f;
            _hose.useWorldSpace = true;
            _hose.sharedMaterial = GamePalette.MakeToon("Mat_LPGHose", new Color(0.92f, 0.36f, 0.08f));
            _hose.enabled = false;
        }

        private void UpdateHoseVisual(Vector3 stoveInletWorld)
        {
            if (_hose == null) return;
            Vector3 p0 = transform.TransformPoint(NozzleLocalOffset);
            Vector3 p2 = stoveInletWorld;
            float dist = Vector3.Distance(p0, p2);
            float sag = Mathf.Clamp(0.28f - dist * 0.06f, 0.06f, 0.24f);
            Vector3 mid = (p0 + p2) * 0.5f + Vector3.down * sag;

            for (int i = 0; i < _curvePoints.Length; i++)
            {
                float t = i / (float)(_curvePoints.Length - 1);
                float u = 1f - t;
                _curvePoints[i] = u * u * p0 + 2f * u * t * mid + t * t * p2;
            }

            _hose.enabled = true;
            _hose.SetPositions(_curvePoints);
        }
    }
}
