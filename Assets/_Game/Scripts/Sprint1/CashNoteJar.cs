using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Audio;

namespace ChaiThela.Sprint1
{
    /// <summary>
    /// #78 Cash Note Jar: watches EconomyDomain.Instance.CashINR and spawns visual
    /// folded ₹ note layers dynamically (unlimited capacity, visually capped stack).
    /// Plays a celebratory *Bohani* toast on the first sale!
    /// Phase 3: Adds NotifyCashPayment for distinct tactile Cash vs UPI feedback.
    /// </summary>
    public class CashNoteJar : MonoBehaviour, IInteractable
    {
        [Header("Visual Note Stack")]
        public Transform NoteStackRoot;
        public int MaxVisibleNotes = 24;
        public int CashPerNoteINR = 20;
        public float NoteThickness = 0.008f;

        public bool HasBohaniTriggered { get; private set; }

        private readonly List<GameObject> _noteLayers = new List<GameObject>();
        private Material[] _noteMaterials;
        private int _lastCashINR = -1;
        private int _lastCupsServed = 0;
        private Vector3 _baseScale;
        private float _pulseTimer;

        public string PromptTitle
        {
            get
            {
                int cash = EconomyDomain.Instance != null ? EconomyDomain.Instance.CashINR : 0;
                return $"Cash Jar (₹{cash:N0})";
            }
        }

        public string PromptAction => "[E] Check Bohani & Today's Cash";

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (NoteStackRoot == null)
            {
                var root = new GameObject("NoteStackRoot");
                root.transform.SetParent(transform, false);
                root.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                NoteStackRoot = root.transform;
            }

            _noteMaterials = new[]
            {
                GamePalette.MakeToon("Mat_Note20", GamePalette.FoliageLight, 0.1f, 0.05f, 0.001f),
                GamePalette.MakeToon("Mat_Note50", GamePalette.ChaiWater, 0.1f, 0.05f, 0.001f),
                GamePalette.MakeToon("Mat_Note100", GamePalette.WallMint, 0.1f, 0.05f, 0.001f),
                GamePalette.MakeToon("Mat_Note200", GamePalette.Saffron, 0.1f, 0.05f, 0.001f),
                GamePalette.MakeToon("Mat_Note500", GamePalette.WallIndigo, 0.1f, 0.05f, 0.001f)
            };
        }

        private void Update()
        {
            if (_pulseTimer > 0f)
            {
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
                float u = 1f - (_pulseTimer / 0.25f);
                float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.12f;
                transform.localScale = _baseScale * s;
                if (_pulseTimer <= 0f) transform.localScale = _baseScale;
            }
        }

        private void OnEnable()
        {
            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.OnEconomyChanged += HandleEconomyChanged;
                SyncJar();
            }
        }

        private void OnDisable()
        {
            if (EconomyDomain.Instance != null)
                EconomyDomain.Instance.OnEconomyChanged -= HandleEconomyChanged;
        }

        private void Start()
        {
            if (EconomyDomain.Instance != null)
            {
                EconomyDomain.Instance.OnEconomyChanged -= HandleEconomyChanged;
                EconomyDomain.Instance.OnEconomyChanged += HandleEconomyChanged;
                SyncJar();
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void OnPrimaryInteract(PlayerInteractor interactor)
        {
            var econ = EconomyDomain.Instance;
            if (econ == null) return;
            ProceduralAudioBank.Instance?.PlayCoin();
            econ.RaiseToast($"Jar: ₹{econ.CashINR:N0} · Today: ₹{econ.TodayRevenueINR:N0} (+₹{econ.TodayTipsINR} tips) · {econ.CupsServedToday} cups", GamePalette.UiBrass);
        }

        public void OnSecondaryInteract(PlayerInteractor interactor) { }

        /// <summary>
        /// Tactile feedback when a customer drops cash directly into the jar.
        /// </summary>
        public void NotifyCashPayment(int amountINR)
        {
            _pulseTimer = 0.25f;
            ProceduralAudioBank.Instance?.PlayCashCascade();
            SyncJar();
            EconomyDomain.Instance?.RaiseToast($"Cash Jar: +₹{amountINR} note dropped!", GamePalette.UiBrass);
        }

        private void HandleEconomyChanged() => SyncJar();

        private void SyncJar()
        {
            var econ = EconomyDomain.Instance;
            if (econ == null) return;

            int cash = econ.CashINR;
            int cups = econ.TotalCupsServed;

            // Trigger Bohani toast on very first sale
            if (!HasBohaniTriggered && cups > 0 && _lastCupsServed == 0)
            {
                HasBohaniTriggered = true;
                ProceduralAudioBank.Instance?.PlayCashCascade();
                econ.RaiseToast("Bohani! First sale in the jar — Shubh Laabh!", GamePalette.Marigold);
            }
            _lastCupsServed = cups;

            if (cash == _lastCashINR) return;
            _lastCashINR = cash;

            int desiredLayers = cash <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt((float)cash / Mathf.Max(1, CashPerNoteINR)), 1, MaxVisibleNotes);
            while (_noteLayers.Count < desiredLayers)
            {
                SpawnNoteLayer(_noteLayers.Count);
            }
            while (_noteLayers.Count > desiredLayers)
            {
                int last = _noteLayers.Count - 1;
                if (_noteLayers[last] != null) Destroy(_noteLayers[last]);
                _noteLayers.RemoveAt(last);
            }
        }

        private void SpawnNoteLayer(int index)
        {
            var note = GameObject.CreatePrimitive(PrimitiveType.Cube);
            note.name = $"FoldedNote_{index}";
            var col = note.GetComponent<Collider>();
            if (col != null) Destroy(col);

            note.transform.SetParent(NoteStackRoot, false);
            note.transform.localScale = new Vector3(0.085f, NoteThickness, 0.048f);
            float yaw = ((index * 37) % 30) - 15f;
            note.transform.localPosition = new Vector3(0f, index * (NoteThickness + 0.001f), 0f);
            note.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var r = note.GetComponent<Renderer>();
            if (r != null && _noteMaterials != null && _noteMaterials.Length > 0)
                r.sharedMaterial = _noteMaterials[index % _noteMaterials.Length];

            _noteLayers.Add(note);
        }
    }
}
