using System;
using UnityEngine;
using ChaiThela.Domain;
using ChaiThela.Gameplay;
using ChaiThela.Sprint1;

namespace ChaiThela.Effects
{
    /// <summary>
    /// High-craft, zero-GC, URP-17-native tactile game juice director for "Aakhiri Chai".
    /// Auto-attaches at runtime after scene load so it works automatically in any scene.
    /// Drives color-matched spice crush bursts, flint spark showers, ignition flares,
    /// silky liquid splashes, cooling cup steam curls, channi tap-out clumps, gamcha
    /// spotless sparkles, payment/delight shimmers, critically damped camera micro-punches,
    /// and dynamic boiling patila micro-tremor + steam escalation.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChaiGameplayJuiceDirector : MonoBehaviour
    {
        public static ChaiGameplayJuiceDirector Instance { get; private set; }

        // === Authentic Indian Chai-Stall Palette (No neon/cyberpunk colors) ===
        private static readonly Color ColAdrakJuice = new Color(0.92f, 0.72f, 0.28f, 0.92f);
        private static readonly Color ColAdrakPulp = new Color(0.84f, 0.62f, 0.22f, 0.88f);
        private static readonly Color ColElaichiDust = new Color(0.36f, 0.58f, 0.30f, 0.88f);
        private static readonly Color ColElaichiSeed = new Color(0.18f, 0.13f, 0.09f, 0.95f);
        private static readonly Color ColKaliMirch = new Color(0.16f, 0.13f, 0.12f, 0.95f);
        private static readonly Color ColKaliMirchSpeck = new Color(0.38f, 0.32f, 0.26f, 0.85f);
        private static readonly Color ColGudCrumb = new Color(0.76f, 0.44f, 0.14f, 0.94f);
        private static readonly Color ColGudHighlight = new Color(0.92f, 0.64f, 0.24f, 0.86f);

        private static readonly Color ColFlintHot = new Color(1.00f, 0.86f, 0.48f, 1.00f);
        private static readonly Color ColFlintOrange = new Color(1.00f, 0.48f, 0.14f, 0.95f);
        private static readonly Color ColFlameBlue = new Color(0.38f, 0.66f, 0.98f, 0.78f);

        private static readonly Color ColMilkSplash = new Color(0.97f, 0.94f, 0.86f, 0.86f);
        private static readonly Color ColWaterMist = new Color(0.82f, 0.90f, 0.94f, 0.68f);
        private static readonly Color ColChaiAmber = new Color(0.68f, 0.38f, 0.16f, 0.88f);
        private static readonly Color ColKadakCaramel = new Color(0.56f, 0.26f, 0.10f, 0.92f);
        private static readonly Color ColIvorySteam = new Color(0.96f, 0.93f, 0.88f, 0.36f);

        private static readonly Color ColSpentTeaLeaf = new Color(0.22f, 0.14f, 0.08f, 0.95f);
        private static readonly Color ColSpentTeaMoist = new Color(0.31f, 0.20f, 0.11f, 0.90f);

        private static readonly Color ColCottonMote = new Color(0.94f, 0.90f, 0.82f, 0.52f);
        private static readonly Color ColBrassSparkle = new Color(1.00f, 0.90f, 0.60f, 0.98f);
        private static readonly Color ColBrassGold = new Color(0.88f, 0.66f, 0.22f, 0.92f);
        private static readonly Color ColEmeraldGold = new Color(0.28f, 0.74f, 0.48f, 0.92f);
        private static readonly Color ColVermilionMute = new Color(0.76f, 0.26f, 0.20f, 0.74f);

        // === Procedural Textures & Materials ===
        private Texture2D _texSteam;
        private Texture2D _texSparkle;
        private Texture2D _texSpark;
        private Texture2D _texDrop;
        private Texture2D _texRing;

        private Material _matSteamAlpha;
        private Material _matDropAlpha;
        private Material _matSparkleAdd;
        private Material _matSparkAdd;
        private Material _matRingAdd;

        // === Dedicated Pooled Particle Systems ===
        private ParticleSystem _psSpiceBurst;
        private ParticleSystem _psFlintSparks;
        private ParticleSystem _psFlareRing;
        private ParticleSystem _psLiquidSplash;
        private ParticleSystem _psChanniDrop;
        private ParticleSystem _psSparkleGlint;
        private ParticleSystem _psCottonMotes;
        private ParticleSystem _psAromaGold;
        private ParticleSystem _psAngryPuff;
        private ParticleSystem _psBoilSteam;

        private ParticleSystem.EmitParams _emitParams;

        // === Persistent Cooling Cup Steam Curls (Zero-GC fixed pool) ===
        private struct CupSteamSlot
        {
            public CupItem Cup;
            public float Age;
            public float MaxAge;
            public float EmitAccum;
        }

        private const int MaxCupSteams = 16;
        private const float CupCoolSeconds = 25f;
        private readonly CupSteamSlot[] _cupSteams = new CupSteamSlot[MaxCupSteams];

        // === Patila Boil Micro-Tremor Cache (Zero-GC) ===
        private struct PatilaBoilCache
        {
            public ChaiPatila Patila;
            public Transform TremorTarget;
            public Vector3 BaseLocalPos;
            public bool WasTremoring;
            public float SteamAccum;
        }

        private const int MaxCachedPatilas = 8;
        private readonly PatilaBoilCache[] _patilaCaches = new PatilaBoilCache[MaxCachedPatilas];
        private int _patilaCacheCount;
        private float _patilaScanTimer;

        // === Critically Damped Camera Micro-Punch ===
        private Transform _camTransform;
        private Vector3 _lastAppliedCamOffset;
        private Vector3 _punchOffset;
        private Vector3 _punchVelocity;
        private const float PunchStiffness = 520f;
        private const float PunchDamping = 45.6f; // ~ 2 * sqrt(520) critical damping

        // === Procedural Audio ===
        private AudioSource _audioSource;
        private AudioClip _clipCrushThud;
        private AudioClip _clipCrushPop;
        private AudioClip _clipFlintSpark;
        private AudioClip _clipGasWhoosh;
        private AudioClip _clipUpiChime;
        private AudioClip _clipCoinGlint;
        private AudioClip _clipCleanGlint;
        private AudioClip _clipCelebrate;

        // === Subscription Tracking & Deduplication ===
        private EconomyDomain _subscribedEconomy;
        private float _economyRetryTimer;
        private float _lastCelebrateTime = -10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
#if UNITY_6000_4_OR_NEWER
            var existing = FindAnyObjectByType<ChaiGameplayJuiceDirector>();
#else
            var existing = FindAnyObjectByType<ChaiGameplayJuiceDirector>();
#endif
            if (existing != null)
            {
                Instance = existing;
                return;
            }

            var go = new GameObject("ChaiGameplayJuiceDirector");
            go.AddComponent<ChaiGameplayJuiceDirector>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BuildProceduralTextures();
            BuildMaterials();
            BuildParticleEmitters();
            BuildProceduralAudio();
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            RestoreAllPatilaPoses();
            RevertCameraPunch();
            UnsubscribeEvents();
            DestroyOwnedAssets();

            if (Instance == this)
                Instance = null;
        }

        // =========================================================================
        // EVENT SUBSCRIPTIONS
        // =========================================================================

        private void SubscribeEvents()
        {
            MortarPestle.OnIngredientCrushed += HandleIngredientCrushed;
            LighterItem.OnLighterSpark += HandleLighterSpark;
            LiquidJugVisual.OnLiquidPoured += HandleLiquidPoured;
            ChaiPatila.OnChaiPoured += HandleChaiPoured;
            ChanniStrainer.OnTeaStrained += HandleTeaStrained;
            ChanniStrainer.OnChanniEmptied += HandleChanniEmptied;
            GamchhaCloth.OnUtensilCleaned += HandleUtensilCleaned;
            CustomerAgent.OnCustomerServed += HandleCustomerServed;
            CustomerAgent.OnPaymentReceived += HandlePaymentReceived;
            CustomerAgent.OnCustomerAngry += HandleCustomerAngry;
            DeliveryRider.OnCrateUnpacked += HandleCrateUnpacked;

            TrySubscribeEconomy();
        }

        private void UnsubscribeEvents()
        {
            MortarPestle.OnIngredientCrushed -= HandleIngredientCrushed;
            LighterItem.OnLighterSpark -= HandleLighterSpark;
            LiquidJugVisual.OnLiquidPoured -= HandleLiquidPoured;
            ChaiPatila.OnChaiPoured -= HandleChaiPoured;
            ChanniStrainer.OnTeaStrained -= HandleTeaStrained;
            ChanniStrainer.OnChanniEmptied -= HandleChanniEmptied;
            GamchhaCloth.OnUtensilCleaned -= HandleUtensilCleaned;
            CustomerAgent.OnCustomerServed -= HandleCustomerServed;
            CustomerAgent.OnPaymentReceived -= HandlePaymentReceived;
            CustomerAgent.OnCustomerAngry -= HandleCustomerAngry;
            DeliveryRider.OnCrateUnpacked -= HandleCrateUnpacked;

            if (_subscribedEconomy != null)
            {
                _subscribedEconomy.OnUpgradeUnlocked -= HandleUpgradeUnlocked;
                _subscribedEconomy = null;
            }
        }

        private void TrySubscribeEconomy()
        {
            var eco = EconomyDomain.Instance;
            if (eco == _subscribedEconomy) return;
            if (_subscribedEconomy != null)
                _subscribedEconomy.OnUpgradeUnlocked -= HandleUpgradeUnlocked;
            _subscribedEconomy = eco;
            if (_subscribedEconomy != null)
                _subscribedEconomy.OnUpgradeUnlocked += HandleUpgradeUnlocked;
        }

        // =========================================================================
        // 1. AROMATIC SPICE CRUSH BURST
        // =========================================================================

        private void HandleIngredientCrushed(MortarPestle mortar, IngredientId ingredient, int hitCount, int requiredHits, bool isComplete)
        {
            if (mortar == null) return;
            Vector3 pos = mortar.transform.position + Vector3.up * 0.085f;

            Color primary;
            Color secondary;
            float speedMin;
            float speedMax;
            float gravity;
            int count;

            switch (ingredient)
            {
                case IngredientId.Adrak:
                    primary = ColAdrakJuice;
                    secondary = ColAdrakPulp;
                    speedMin = 0.55f;
                    speedMax = 1.25f;
                    gravity = 0.65f;
                    count = isComplete ? 18 : 11;
                    break;
                case IngredientId.Elaichi:
                    primary = ColElaichiDust;
                    secondary = ColElaichiSeed;
                    speedMin = 0.35f;
                    speedMax = 0.95f;
                    gravity = 0.28f;
                    count = isComplete ? 20 : 12;
                    break;
                case IngredientId.KaliMirch:
                    primary = ColKaliMirch;
                    secondary = ColKaliMirchSpeck;
                    speedMin = 0.50f;
                    speedMax = 1.15f;
                    gravity = 0.58f;
                    count = isComplete ? 18 : 11;
                    break;
                case IngredientId.Gud:
                default:
                    primary = ColGudCrumb;
                    secondary = ColGudHighlight;
                    speedMin = 0.45f;
                    speedMax = 1.05f;
                    gravity = 0.52f;
                    count = isComplete ? 19 : 12;
                    break;
            }

            var main = _psSpiceBurst.main;
            main.gravityModifier = gravity;

            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.28f, 0.28f);
                float horiz = UnityEngine.Random.Range(speedMin, speedMax) * (isComplete ? 1.18f : 0.90f);
                float up = UnityEngine.Random.Range(0.45f, isComplete ? 1.45f : 1.05f);

                _emitParams.ResetPosition();
                _emitParams.position = pos + new Vector3(Mathf.Cos(angle) * 0.018f, 0f, Mathf.Sin(angle) * 0.018f);
                _emitParams.velocity = new Vector3(Mathf.Cos(angle) * horiz, up, Mathf.Sin(angle) * horiz);
                _emitParams.startSize = (i % 3 == 0)
                    ? UnityEngine.Random.Range(0.016f, 0.026f)
                    : UnityEngine.Random.Range(0.024f, 0.040f);
                _emitParams.startLifetime = UnityEngine.Random.Range(0.32f, isComplete ? 0.68f : 0.48f);
                _emitParams.startColor = (i % 3 == 0) ? secondary : primary;
                _emitParams.rotation = UnityEngine.Random.Range(0f, 360f);
                _psSpiceBurst.Emit(_emitParams, 1);
            }

            if (isComplete)
                EmitRingPulse(pos, ColBrassGold, 0.26f, 0.34f);

            // Tactile critically damped micro-camera punch (0.008f - 0.015f)
            float punchAmp = isComplete ? 0.015f : Mathf.Lerp(0.008f, 0.012f, Mathf.Clamp01((float)hitCount / Mathf.Max(1, requiredHits)));
            AddCameraPunch(Vector3.down * punchAmp + new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), 0f, -0.35f).normalized * (punchAmp * 0.35f));

            // Escalating pitch on hits 1 -> 2 -> 3 (final crush pop!)
            float norm = Mathf.Clamp01((float)(hitCount - 1) / Mathf.Max(1, requiredHits - 1));
            float pitch = Mathf.Lerp(0.95f, 1.38f, norm);
            PlayClip(_clipCrushThud, isComplete ? 0.52f : 0.38f, pitch);
            if (isComplete)
                PlayClip(_clipCrushPop, 0.46f, 1.05f);
        }

        // =========================================================================
        // 2. GAS LIGHTER FLINT SPARK & IGNITION FLARE
        // =========================================================================

        private void HandleLighterSpark(LighterItem lighter, bool didIgnite, Vector3 sparkWorldPos)
        {
            int sparkCount = didIgnite ? UnityEngine.Random.Range(16, 25) : 6;
            for (int i = 0; i < sparkCount; i++)
            {
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.7f + 0.15f;
                float spd = UnityEngine.Random.Range(didIgnite ? 1.8f : 0.7f, didIgnite ? 4.2f : 1.6f);

                _emitParams.ResetPosition();
                _emitParams.position = sparkWorldPos;
                _emitParams.velocity = dir.normalized * spd;
                _emitParams.startSize = UnityEngine.Random.Range(0.014f, 0.032f);
                _emitParams.startLifetime = UnityEngine.Random.Range(0.16f, didIgnite ? 0.38f : 0.20f);
                _emitParams.startColor = (i % 3 == 0) ? ColFlintHot : ColFlintOrange;
                _psFlintSparks.Emit(_emitParams, 1);
            }

            PlayClip(_clipFlintSpark, didIgnite ? 0.45f : 0.32f, didIgnite ? UnityEngine.Random.Range(0.98f, 1.08f) : 0.78f);

            if (didIgnite)
            {
                EmitRingPulse(sparkWorldPos, ColFlameBlue, 0.28f, 0.26f);
                PlayClip(_clipGasWhoosh, 0.40f, UnityEngine.Random.Range(0.96f, 1.04f));
                AddCameraPunch(new Vector3(0f, -0.009f, -0.004f));
            }
        }

        // =========================================================================
        // 3. SILKY LIQUID POUR & HOT CHAI STEAM CURLS
        // =========================================================================

        private void HandleLiquidPoured(LiquidJugVisual jug, IngredientId ingredient, float pouredMl, Vector3 originPos)
        {
            Color col = ingredient == IngredientId.Milk ? ColMilkSplash : ColWaterMist;
            Vector3 landing = originPos + Vector3.down * 0.24f;
            if (ChaiPatila.Instance != null)
            {
                float d = Vector3.Distance(originPos, ChaiPatila.Instance.transform.position);
                if (d < 1.2f)
                    landing = ChaiPatila.Instance.transform.position + Vector3.up * 0.095f;
            }
            EmitLiquidSplashRing(landing, col, 12, 0.38f);
        }

        private void HandleChaiPoured(ChaiPatila patila, CupItem cup, bool wasStrained)
        {
            if (cup == null) return;
            Vector3 rimPos = cup.transform.position + Vector3.up * 0.08f;
            Color splashCol = (patila != null && patila.FinalQuality == BrewQuality.Perfect) ? ColKadakCaramel : ColChaiAmber;
            EmitLiquidSplashRing(rimPos, splashCol, wasStrained ? 14 : 11, 0.34f);

            if (wasStrained)
                EmitCleanSparkles(rimPos + Vector3.up * 0.02f, 5, 0.08f);

            RegisterCupSteam(cup);
        }

        private void HandleTeaStrained(ChanniStrainer channi, CupItem cup, float accumulatedResidue)
        {
            if (channi == null) return;
            Vector3 pos = cup != null ? cup.transform.position + Vector3.up * 0.09f : channi.transform.position + Vector3.down * 0.04f;
            EmitLiquidSplashRing(pos, ColChaiAmber, 8, 0.26f);
        }

        private void EmitLiquidSplashRing(Vector3 center, Color color, int count, float radialSpeed)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.18f, 0.18f);
                Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));

                _emitParams.ResetPosition();
                _emitParams.position = center + radial * 0.016f;
                _emitParams.velocity = radial * UnityEngine.Random.Range(radialSpeed * 0.55f, radialSpeed) + Vector3.up * UnityEngine.Random.Range(0.24f, 0.48f);
                _emitParams.startSize = UnityEngine.Random.Range(0.015f, 0.028f);
                _emitParams.startLifetime = UnityEngine.Random.Range(0.22f, 0.42f);
                _emitParams.startColor = color;
                _psLiquidSplash.Emit(_emitParams, 1);
            }
        }

        private void RegisterCupSteam(CupItem cup)
        {
            if (cup == null) return;
            int freeIdx = 0;
            float oldestAge = -1f;
            for (int i = 0; i < MaxCupSteams; i++)
            {
                if (_cupSteams[i].Cup == cup)
                {
                    _cupSteams[i].Age = 0f;
                    _cupSteams[i].MaxAge = CupCoolSeconds;
                    return;
                }
                if (_cupSteams[i].Cup == null)
                {
                    freeIdx = i;
                    break;
                }
                if (_cupSteams[i].Age > oldestAge)
                {
                    oldestAge = _cupSteams[i].Age;
                    freeIdx = i;
                }
            }

            _cupSteams[freeIdx].Cup = cup;
            _cupSteams[freeIdx].Age = 0f;
            _cupSteams[freeIdx].MaxAge = CupCoolSeconds;
            _cupSteams[freeIdx].EmitAccum = 0.25f;
        }

        // =========================================================================
        // 4. CHANNI TAP-OUT PUFF
        // =========================================================================

        private void HandleChanniEmptied(ChanniStrainer channi)
        {
            if (channi == null) return;
            Vector3 pos = channi.transform.position + Vector3.down * 0.02f;

            for (int i = 0; i < 16; i++)
            {
                Vector3 drift = new Vector3(
                    UnityEngine.Random.Range(-0.28f, 0.28f),
                    UnityEngine.Random.Range(-0.18f, 0.12f),
                    UnityEngine.Random.Range(-0.28f, 0.28f));

                _emitParams.ResetPosition();
                _emitParams.position = pos + new Vector3(UnityEngine.Random.Range(-0.02f, 0.02f), 0f, UnityEngine.Random.Range(-0.02f, 0.02f));
                _emitParams.velocity = drift;
                _emitParams.startSize = UnityEngine.Random.Range(0.018f, 0.036f);
                _emitParams.startLifetime = UnityEngine.Random.Range(0.42f, 0.85f);
                _emitParams.startColor = (i % 2 == 0) ? ColSpentTeaLeaf : ColSpentTeaMoist;
                _emitParams.rotation = UnityEngine.Random.Range(0f, 360f);
                _psChanniDrop.Emit(_emitParams, 1);
            }

            AddCameraPunch(Vector3.down * 0.008f);
        }

        // =========================================================================
        // 5. GAMCHA SPOTLESS SPARKLE & SWISH
        // =========================================================================

        private void HandleUtensilCleaned(GamchhaCloth cloth, GameObject target, float newCleanliness01)
        {
            Vector3 pos = target != null
                ? target.transform.position + Vector3.up * 0.07f
                : (cloth != null ? cloth.transform.position : transform.position);

            // Soft cotton dust-sweep motes
            for (int i = 0; i < 10; i++)
            {
                Vector3 dir = UnityEngine.Random.insideUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.5f + 0.1f;
                _emitParams.ResetPosition();
                _emitParams.position = pos + UnityEngine.Random.insideUnitSphere * 0.06f;
                _emitParams.velocity = dir * UnityEngine.Random.Range(0.18f, 0.45f);
                _emitParams.startSize = UnityEngine.Random.Range(0.028f, 0.052f);
                _emitParams.startLifetime = UnityEngine.Random.Range(0.35f, 0.65f);
                _emitParams.startColor = ColCottonMote;
                _psCottonMotes.Emit(_emitParams, 1);
            }

            // Crisp 4-point brass-white specular glint sparkles when hitting 100% spotless
            if (newCleanliness01 >= 0.99f)
            {
                EmitCleanSparkles(pos, 7, 0.11f);
                PlayClip(_clipCleanGlint, 0.34f, UnityEngine.Random.Range(0.98f, 1.06f));
            }
        }

        private void EmitCleanSparkles(Vector3 center, int count, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(radius * 0.4f, radius);
                offset.y = Mathf.Abs(offset.y) * 0.7f + 0.02f;

                _emitParams.ResetPosition();
                _emitParams.position = center + offset;
                _emitParams.velocity = Vector3.up * UnityEngine.Random.Range(0.08f, 0.24f);
                _emitParams.startSize = UnityEngine.Random.Range(0.045f, 0.085f);
                _emitParams.startLifetime = UnityEngine.Random.Range(0.32f, 0.56f);
                _emitParams.startColor = (i % 2 == 0) ? ColBrassSparkle : Color.white;
                _emitParams.rotation = (i % 2 == 0) ? 0f : 45f;
                _psSparkleGlint.Emit(_emitParams, 1);
            }
        }

        // =========================================================================
        // 6. CUSTOMER DELIGHT, UPI/CASH PAY & UPGRADE CELEBRATION
        // =========================================================================

        private void HandleCustomerServed(CustomerAgent customer, ChaiScoreResult result)
        {
            if (customer == null) return;
            Vector3 headPos = customer.transform.position + Vector3.up * 1.72f;

            if (result.IsNegative)
            {
                EmitAngryPuff(headPos);
                return;
            }

            if (result.Quality == BrewQuality.Perfect)
            {
                // Warm rising golden aroma shimmer above happy customer
                for (int i = 0; i < 14; i++)
                {
                    Vector2 disc = UnityEngine.Random.insideUnitCircle * 0.28f;
                    _emitParams.ResetPosition();
                    _emitParams.position = headPos + new Vector3(disc.x, UnityEngine.Random.Range(-0.15f, 0.1f), disc.y);
                    _emitParams.velocity = new Vector3(disc.x * 0.2f, UnityEngine.Random.Range(0.45f, 0.95f), disc.y * 0.2f);
                    _emitParams.startSize = UnityEngine.Random.Range(0.055f, 0.105f);
                    _emitParams.startLifetime = UnityEngine.Random.Range(0.75f, 1.35f);
                    _emitParams.startColor = (i % 3 == 0) ? ColBrassSparkle : ColBrassGold;
                    _psAromaGold.Emit(_emitParams, 1);
                }
                EmitCleanSparkles(headPos + Vector3.up * 0.18f, 6, 0.24f);
            }
        }

        private void HandlePaymentReceived(CustomerAgent customer, int totalINR, PaymentMethod method)
        {
            Vector3 pos = customer != null
                ? customer.transform.position + Vector3.up * 1.55f
                : transform.position + Vector3.up * 1.2f;

            if (method == PaymentMethod.UPI)
            {
                EmitRingPulse(pos, ColEmeraldGold, 0.55f, 0.50f);
                for (int i = 0; i < 10; i++)
                {
                    float ang = (i / 10f) * Mathf.PI * 2f;
                    _emitParams.ResetPosition();
                    _emitParams.position = pos + new Vector3(Mathf.Cos(ang) * 0.14f, 0f, Mathf.Sin(ang) * 0.14f);
                    _emitParams.velocity = new Vector3(Mathf.Cos(ang) * 0.25f, UnityEngine.Random.Range(0.45f, 0.85f), Mathf.Sin(ang) * 0.25f);
                    _emitParams.startSize = UnityEngine.Random.Range(0.045f, 0.080f);
                    _emitParams.startLifetime = UnityEngine.Random.Range(0.45f, 0.78f);
                    _emitParams.startColor = (i % 2 == 0) ? ColEmeraldGold : ColBrassSparkle;
                    _psSparkleGlint.Emit(_emitParams, 1);
                }
                PlayClip(_clipUpiChime, 0.44f, 1.0f);
            }
            else
            {
                for (int i = 0; i < 8; i++)
                {
                    Vector3 vel = UnityEngine.Random.onUnitSphere;
                    vel.y = Mathf.Abs(vel.y) * 0.8f + 0.35f;
                    _emitParams.ResetPosition();
                    _emitParams.position = pos;
                    _emitParams.velocity = vel * UnityEngine.Random.Range(0.45f, 0.90f);
                    _emitParams.startSize = UnityEngine.Random.Range(0.045f, 0.075f);
                    _emitParams.startLifetime = UnityEngine.Random.Range(0.38f, 0.65f);
                    _emitParams.startColor = ColBrassGold;
                    _psSparkleGlint.Emit(_emitParams, 1);
                }
                PlayClip(_clipCoinGlint, 0.40f, UnityEngine.Random.Range(0.98f, 1.06f));
            }
        }

        private void HandleCustomerAngry(CustomerAgent customer, string reason)
        {
            if (customer == null) return;
            EmitAngryPuff(customer.transform.position + Vector3.up * 1.72f);
        }

        private void EmitAngryPuff(Vector3 pos)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 drift = UnityEngine.Random.insideUnitSphere * 0.35f;
                drift.y = UnityEngine.Random.Range(0.22f, 0.55f);
                _emitParams.ResetPosition();
                _emitParams.position = pos + UnityEngine.Random.insideUnitSphere * 0.12f;
                _emitParams.velocity = drift;
                _emitParams.startSize = UnityEngine.Random.Range(0.11f, 0.20f);
                _emitParams.startLifetime = UnityEngine.Random.Range(0.45f, 0.78f);
                _emitParams.startColor = ColVermilionMute;
                _psAngryPuff.Emit(_emitParams, 1);
            }
        }

        private void HandleCrateUnpacked(SupplyDeliveryCrate crate, int unpackedCount)
        {
            Vector3 pos = crate != null
                ? crate.transform.position + Vector3.up * 0.28f
                : (ChaiPatila.Instance != null ? ChaiPatila.Instance.transform.position + Vector3.up * 0.45f : transform.position);
            EmitCelebrationRing(pos);
        }

        private void HandleUpgradeUnlocked(StallUpgradeId upgradeId)
        {
            Vector3 pos = ChaiPatila.Instance != null
                ? ChaiPatila.Instance.transform.position + Vector3.up * 0.45f
                : transform.position + Vector3.up * 1.0f;
            EmitCelebrationRing(pos);
        }

        private void EmitCelebrationRing(Vector3 pos)
        {
            if (Time.unscaledTime - _lastCelebrateTime < 0.22f) return;
            _lastCelebrateTime = Time.unscaledTime;

            EmitRingPulse(pos, ColBrassGold, 0.78f, 0.58f);
            EmitCleanSparkles(pos + Vector3.up * 0.08f, 10, 0.32f);
            PlayClip(_clipCelebrate, 0.42f, 1.0f);
        }

        private void EmitRingPulse(Vector3 pos, Color color, float size, float lifetime)
        {
            _emitParams.ResetPosition();
            _emitParams.position = pos;
            _emitParams.velocity = Vector3.zero;
            _emitParams.startSize = size;
            _emitParams.startLifetime = lifetime;
            _emitParams.startColor = color;
            _psFlareRing.Emit(_emitParams, 1);
        }

        // =========================================================================
        // UPDATE / LATEUPDATE (ZERO GC ALLOCATIONS)
        // =========================================================================

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_subscribedEconomy == null)
            {
                _economyRetryTimer -= dt;
                if (_economyRetryTimer <= 0f)
                {
                    _economyRetryTimer = 1.5f;
                    TrySubscribeEconomy();
                }
            }

            UpdateCupSteamCurls(dt);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            UpdatePatilaBoilMicroTremor(dt);
            UpdateCameraPunch(dt);
        }

        private void UpdateCupSteamCurls(float dt)
        {
            for (int i = 0; i < MaxCupSteams; i++)
            {
                CupItem cup = _cupSteams[i].Cup;
                if (cup == null) continue;

                _cupSteams[i].Age += dt;
                if (_cupSteams[i].Age >= _cupSteams[i].MaxAge || !cup.IsFilled)
                {
                    _cupSteams[i].Cup = null;
                    continue;
                }

                float coolRatio = 1f - (_cupSteams[i].Age / _cupSteams[i].MaxAge);
                float rate = Mathf.Lerp(0.8f, 3.6f, coolRatio);
                _cupSteams[i].EmitAccum += dt * rate;

                if (_cupSteams[i].EmitAccum >= 1f)
                {
                    _cupSteams[i].EmitAccum -= 1f;
                    Vector3 pos = cup.transform.position + Vector3.up * 0.088f;
                    _emitParams.ResetPosition();
                    _emitParams.position = pos + new Vector3(UnityEngine.Random.Range(-0.015f, 0.015f), 0f, UnityEngine.Random.Range(-0.015f, 0.015f));
                    _emitParams.velocity = new Vector3(
                        UnityEngine.Random.Range(-0.03f, 0.03f),
                        UnityEngine.Random.Range(0.14f, 0.28f),
                        UnityEngine.Random.Range(-0.03f, 0.03f));
                    _emitParams.startSize = UnityEngine.Random.Range(0.065f, 0.115f);
                    _emitParams.startLifetime = UnityEngine.Random.Range(0.95f, 1.55f);
                    Color c = ColIvorySteam;
                    c.a = ColIvorySteam.a * coolRatio;
                    _emitParams.startColor = c;
                    _emitParams.rotation = UnityEngine.Random.Range(0f, 360f);
                    _psBoilSteam.Emit(_emitParams, 1);
                }
            }
        }

        // =========================================================================
        // 7. DYNAMIC PATILA BOIL MICRO-RATTLE & STEAM ESCALATION
        // =========================================================================

        private void UpdatePatilaBoilMicroTremor(float dt)
        {
            _patilaScanTimer -= dt;
            if (_patilaScanTimer <= 0f)
            {
                _patilaScanTimer = 2.5f;
                RefreshPatilaCache();
            }

            float t = Time.time;
            for (int i = 0; i < _patilaCacheCount; i++)
            {
                ChaiPatila patila = _patilaCaches[i].Patila;
                if (patila == null) continue;

                Transform target = _patilaCaches[i].TremorTarget;
                bool boiling = patila.IsHeating && !patila.IsBrewComplete && patila.BrewProgress > 0.12f;

                if (boiling)
                {
                    float intensity = Mathf.Clamp01((patila.BrewProgress - 0.12f) / 0.88f);
                    if (patila.IsReadyForNeedle) intensity = 1f;

                    if (target != null)
                    {
                        if (!_patilaCaches[i].WasTremoring)
                        {
                            _patilaCaches[i].BaseLocalPos = target.localPosition;
                            _patilaCaches[i].WasTremoring = true;
                        }
                        float amp = Mathf.Lerp(0.0005f, 0.0020f, intensity);
                        float ry = Mathf.Sin(t * 48f + i * 1.7f) * amp;
                        float rx = Mathf.Cos(t * 37f + i * 2.3f) * (amp * 0.45f);
                        target.localPosition = _patilaCaches[i].BaseLocalPos + new Vector3(rx, ry, 0f);
                    }

                    // Escalating aromatic boil steam
                    float steamRate = Mathf.Lerp(1.8f, 9.5f, intensity);
                    _patilaCaches[i].SteamAccum += dt * steamRate;
                    if (_patilaCaches[i].SteamAccum >= 1f)
                    {
                        _patilaCaches[i].SteamAccum -= 1f;
                        Vector2 disc = UnityEngine.Random.insideUnitCircle * 0.068f;
                        _emitParams.ResetPosition();
                        _emitParams.position = patila.transform.position + new Vector3(disc.x, 0.12f, disc.y);
                        _emitParams.velocity = new Vector3(
                            UnityEngine.Random.Range(-0.04f, 0.04f),
                            Mathf.Lerp(0.24f, 0.56f, intensity),
                            UnityEngine.Random.Range(-0.04f, 0.04f));
                        _emitParams.startSize = UnityEngine.Random.Range(0.09f, 0.16f) * Mathf.Lerp(0.8f, 1.25f, intensity);
                        _emitParams.startLifetime = UnityEngine.Random.Range(0.95f, 1.65f);
                        Color c = ColIvorySteam;
                        c.a = Mathf.Lerp(0.18f, 0.42f, intensity);
                        _emitParams.startColor = c;
                        _emitParams.rotation = UnityEngine.Random.Range(0f, 360f);
                        _psBoilSteam.Emit(_emitParams, 1);
                    }
                }
                else if (_patilaCaches[i].WasTremoring)
                {
                    if (target != null)
                        target.localPosition = _patilaCaches[i].BaseLocalPos;
                    _patilaCaches[i].WasTremoring = false;
                }
            }
        }

        private void RefreshPatilaCache()
        {
            RestoreAllPatilaPoses();
#if UNITY_6000_4_OR_NEWER
            var patilas = FindObjectsByType<ChaiPatila>();
#else
            var patilas = FindObjectsByType<ChaiPatila>(FindObjectsSortMode.None);
#endif
            _patilaCacheCount = Mathf.Min(patilas.Length, MaxCachedPatilas);
            for (int i = 0; i < _patilaCacheCount; i++)
            {
                ChaiPatila p = patilas[i];
                _patilaCaches[i].Patila = p;
                _patilaCaches[i].TremorTarget = p.LiquidDisc != null ? p.LiquidDisc : null;
                _patilaCaches[i].BaseLocalPos = _patilaCaches[i].TremorTarget != null
                    ? _patilaCaches[i].TremorTarget.localPosition
                    : Vector3.zero;
                _patilaCaches[i].WasTremoring = false;
            }
        }

        private void RestoreAllPatilaPoses()
        {
            for (int i = 0; i < _patilaCacheCount; i++)
            {
                if (_patilaCaches[i].WasTremoring && _patilaCaches[i].TremorTarget != null)
                {
                    _patilaCaches[i].TremorTarget.localPosition = _patilaCaches[i].BaseLocalPos;
                    _patilaCaches[i].WasTremoring = false;
                }
            }
        }

        // =========================================================================
        // CRITICALLY DAMPED CAMERA MICRO-PUNCH
        // =========================================================================

        private void AddCameraPunch(Vector3 impulsePos)
        {
            if (impulsePos.sqrMagnitude <= 1e-8f) return;
            _punchOffset += impulsePos;
            float maxMag = 0.022f;
            if (_punchOffset.magnitude > maxMag)
                _punchOffset = _punchOffset.normalized * maxMag;
        }

        private void UpdateCameraPunch(float dt)
        {
            if (_camTransform == null)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null) _camTransform = mainCam.transform;
                _lastAppliedCamOffset = Vector3.zero;
            }

            if (_camTransform == null) return;

            if (_lastAppliedCamOffset.sqrMagnitude > 1e-9f)
            {
                _camTransform.localPosition -= _lastAppliedCamOffset;
                _lastAppliedCamOffset = Vector3.zero;
            }

            if (_punchOffset.sqrMagnitude < 1e-9f && _punchVelocity.sqrMagnitude < 1e-8f)
            {
                _punchOffset = Vector3.zero;
                _punchVelocity = Vector3.zero;
                return;
            }

            float step = Mathf.Min(dt, 0.04f);
            Vector3 accel = -PunchStiffness * _punchOffset - PunchDamping * _punchVelocity;
            _punchVelocity += accel * step;
            _punchOffset += _punchVelocity * step;

            _camTransform.localPosition += _punchOffset;
            _lastAppliedCamOffset = _punchOffset;
        }

        private void RevertCameraPunch()
        {
            if (_camTransform != null && _lastAppliedCamOffset.sqrMagnitude > 1e-9f)
            {
                _camTransform.localPosition -= _lastAppliedCamOffset;
            }
            _lastAppliedCamOffset = Vector3.zero;
            _punchOffset = Vector3.zero;
            _punchVelocity = Vector3.zero;
        }

        // =========================================================================
        // PROCEDURAL 64x64 TEXTURES & URP-17-SAFE MATERIALS
        // =========================================================================

        private void BuildProceduralTextures()
        {
            _texSteam = MakeSteamPuffTex(64);
            _texSparkle = MakeSparkleStarTex(64);
            _texSpark = MakeSparkStreakTex(64);
            _texDrop = MakeRoundDropTex(64);
            _texRing = MakeSoftRingTex(64);
        }

        private static Texture2D CreateTex(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            return tex;
        }

        private static Texture2D MakeSteamPuffTex(int size)
        {
            var tex = CreateTex("Proc_JuiceSteam", size);
            var px = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv * 2f - 1f;
                    float v = y * inv * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float soft = Mathf.Exp(-d * d * 3.8f);
                    float wisp = 0.85f + 0.15f * Mathf.Sin(u * 4.5f + v * 3.2f);
                    float edge = Mathf.Clamp01(1f - d);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(soft * wisp * edge * 255f), 0, 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D MakeSparkleStarTex(int size)
        {
            var tex = CreateTex("Proc_JuiceSparkle", size);
            var px = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ax = Mathf.Abs(x * inv * 2f - 1f);
                    float ay = Mathf.Abs(y * inv * 2f - 1f);
                    float d = Mathf.Sqrt(ax * ax + ay * ay);
                    float hRay = Mathf.Exp(-ay * 14f) * Mathf.Clamp01(1f - ax);
                    float vRay = Mathf.Exp(-ax * 14f) * Mathf.Clamp01(1f - ay);
                    float core = Mathf.Exp(-d * d * 18f);
                    float aF = Mathf.Clamp01(Mathf.Max(core, (hRay + vRay) * 0.92f));
                    byte a = (byte)Mathf.RoundToInt(aF * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D MakeSparkStreakTex(int size)
        {
            var tex = CreateTex("Proc_JuiceSparkStreak", size);
            var px = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv * 2f - 1f;
                    float v = y * inv * 2f - 1f;
                    float streak = Mathf.Exp(-(v * v * 28f + u * u * 3.4f));
                    float edge = Mathf.Clamp01(1f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(streak * edge * 1.4f) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D MakeRoundDropTex(int size)
        {
            var tex = CreateTex("Proc_JuiceDrop", size);
            var px = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv * 2f - 1f;
                    float v = y * inv * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float aF = Mathf.SmoothStep(1f, 0.35f, d);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(aF * 255f), 0, 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D MakeSoftRingTex(int size)
        {
            var tex = CreateTex("Proc_JuiceRing", size);
            var px = new Color32[size * size];
            float inv = 1f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv * 2f - 1f;
                    float v = y * inv * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.62f) / 0.16f, 2f));
                    float inner = Mathf.Exp(-d * d * 8f) * 0.32f;
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt((ring + inner) * 255f), 0, 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private void BuildMaterials()
        {
            _matSteamAlpha = MakeParticleMat("Mat_JuiceSteamAlpha", _texSteam, additive: false);
            _matDropAlpha = MakeParticleMat("Mat_JuiceDropAlpha", _texDrop, additive: false);
            _matSparkleAdd = MakeParticleMat("Mat_JuiceSparkleAdd", _texSparkle, additive: true);
            _matSparkAdd = MakeParticleMat("Mat_JuiceSparkAdd", _texSpark, additive: true);
            _matRingAdd = MakeParticleMat("Mat_JuiceRingAdd", _texRing, additive: true);
        }

        private static Material MakeParticleMat(string name, Texture2D tex, bool additive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var mat = new Material(shader)
            {
                name = name,
                hideFlags = HideFlags.DontSave
            };

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 1f : 0f); // 0=Alpha, 1=Additive
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            return mat;
        }

        // =========================================================================
        // POOLED PARTICLE EMITTERS
        // =========================================================================

        private void BuildParticleEmitters()
        {
            _psSpiceBurst = CreateEmitter("PS_SpiceBurst", _matDropAlpha, 160, 0.5f, stretch: false);
            _psFlintSparks = CreateEmitter("PS_FlintSparks", _matSparkAdd, 120, 1.35f, stretch: true);
            _psFlareRing = CreateEmitter("PS_FlareRing", _matRingAdd, 24, 0f, stretch: false, growOverLife: true);
            _psLiquidSplash = CreateEmitter("PS_LiquidSplash", _matDropAlpha, 120, 0.85f, stretch: false);
            _psChanniDrop = CreateEmitter("PS_ChanniDrop", _matDropAlpha, 80, 1.05f, stretch: false);
            _psSparkleGlint = CreateEmitter("PS_SparkleGlint", _matSparkleAdd, 100, 0f, stretch: false, pulseOverLife: true);
            _psCottonMotes = CreateEmitter("PS_CottonMotes", _matSteamAlpha, 80, -0.05f, stretch: false, growOverLife: true);
            _psAromaGold = CreateEmitter("PS_AromaGold", _matSteamAlpha, 80, -0.06f, stretch: false, growOverLife: true);
            _psAngryPuff = CreateEmitter("PS_AngryPuff", _matSteamAlpha, 48, -0.08f, stretch: false, growOverLife: true);
            _psBoilSteam = CreateEmitter("PS_BoilSteam", _matSteamAlpha, 180, -0.04f, stretch: false, growOverLife: true);
        }

        private ParticleSystem CreateEmitter(string name, Material mat, int maxParticles, float gravity, bool stretch, bool growOverLife = false, bool pulseOverLife = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = gravity;
            main.startSpeed = 0f;
            main.startLifetime = 0.5f;
            main.startSize = 0.05f;

            var em = ps.emission;
            em.enabled = false;

            var shape = ps.shape;
            shape.enabled = false;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.14f),
                    new GradientAlphaKey(0.7f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = grad;

            if (growOverLife || pulseOverLife)
            {
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                var curve = new AnimationCurve();
                if (pulseOverLife)
                {
                    curve.AddKey(0f, 0.15f);
                    curve.AddKey(0.28f, 1.0f);
                    curve.AddKey(1f, 0.0f);
                }
                else
                {
                    curve.AddKey(0f, 0.45f);
                    curve.AddKey(0.35f, 1.0f);
                    curve.AddKey(1f, 1.75f);
                }
                sol.size = new ParticleSystem.MinMaxCurve(1f, curve);
            }

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.08f;
                r.lengthScale = 2.6f;
            }
            else
            {
                r.renderMode = ParticleSystemRenderMode.Billboard;
            }

            return ps;
        }

        // =========================================================================
        // PROCEDURAL AUDIO (Tactile Complement — Zero External Assets Required)
        // =========================================================================

        private void BuildProceduralAudio()
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.volume = 0.65f;

            _clipCrushThud = MakeCrushClip("Juice_CrushThud", 0.095f, 220f, 110f, 0.55f);
            _clipCrushPop = MakeToneClip("Juice_CrushPop", 0.12f, 640f, 920f, 16f, 0.35f);
            _clipFlintSpark = MakeBurstClip("Juice_FlintSpark", 0.06f, 3400f, 1800f, 0.85f, 0.38f);
            _clipGasWhoosh = MakeFilteredNoiseClip("Juice_GasWhoosh", 0.24f, 0.32f, 0.36f);
            _clipUpiChime = MakeDoubleChime("Juice_UpiChime", 0.46f, 1046.5f, 1396.9f, 0.32f);
            _clipCoinGlint = MakeDoubleChime("Juice_CoinGlint", 0.28f, 1680f, 2240f, 0.28f);
            _clipCleanGlint = MakeDoubleChime("Juice_CleanGlint", 0.30f, 1320f, 1975f, 0.24f);
            _clipCelebrate = MakeDoubleChime("Juice_Celebrate", 0.48f, 784f, 1174.6f, 0.28f);
        }

        private void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _audioSource == null) return;
            _audioSource.pitch = pitch;
            _audioSource.PlayOneShot(clip, volume);
        }

        private static AudioClip MakeCrushClip(string name, float dur, float f0, float f1, float amp)
        {
            const int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            var data = new float[n];
            float phase = 0f;
            float prevNoise = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / sr;
                float white = UnityEngine.Random.Range(-1f, 1f);
                prevNoise = Mathf.Lerp(prevNoise, white, 0.38f);
                float env = Mathf.Exp(-t * 14f);
                data[i] = (Mathf.Sin(phase) * 0.58f + prevNoise * 0.42f) * env * amp;
            }
            return BakeClip(name, data, sr);
        }

        private static AudioClip MakeToneClip(string name, float dur, float f0, float f1, float decay, float amp)
        {
            const int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / sr;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t * decay) * amp;
            }
            return BakeClip(name, data, sr);
        }

        private static AudioClip MakeBurstClip(string name, float dur, float f0, float f1, float noiseMix, float amp)
        {
            const int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / sr;
                float noise = UnityEngine.Random.Range(-1f, 1f);
                data[i] = (Mathf.Sin(phase) * (1f - noiseMix) + noise * noiseMix) * Mathf.Exp(-t * 24f) * amp;
            }
            return BakeClip(name, data, sr);
        }

        private static AudioClip MakeFilteredNoiseClip(string name, float dur, float smooth, float amp)
        {
            const int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            var data = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Sin(t * Mathf.PI);
                prev = Mathf.Lerp(prev, UnityEngine.Random.Range(-1f, 1f), smooth);
                data[i] = prev * env * amp;
            }
            return BakeClip(name, data, sr);
        }

        private static AudioClip MakeDoubleChime(string name, float dur, float fA, float fB, float amp)
        {
            const int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / sr;
                bool first = sec < dur * 0.36f;
                float freq = first ? fA : fB;
                float local = first ? sec : sec - dur * 0.36f;
                float env = Mathf.Exp(-local * 8.5f) * Mathf.Clamp01(local * 120f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * freq * sec) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq * sec)) * env * amp;
            }
            return BakeClip(name, data, sr);
        }

        private static AudioClip BakeClip(string name, float[] samples, int sr)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, sr, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        private void DestroyOwnedAssets()
        {
            DestroySafe(_texSteam);
            DestroySafe(_texSparkle);
            DestroySafe(_texSpark);
            DestroySafe(_texDrop);
            DestroySafe(_texRing);

            DestroySafe(_matSteamAlpha);
            DestroySafe(_matDropAlpha);
            DestroySafe(_matSparkleAdd);
            DestroySafe(_matSparkAdd);
            DestroySafe(_matRingAdd);

            DestroySafe(_clipCrushThud);
            DestroySafe(_clipCrushPop);
            DestroySafe(_clipFlintSpark);
            DestroySafe(_clipGasWhoosh);
            DestroySafe(_clipUpiChime);
            DestroySafe(_clipCoinGlint);
            DestroySafe(_clipCleanGlint);
            DestroySafe(_clipCelebrate);
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj != null) Destroy(obj);
        }
    }
}
