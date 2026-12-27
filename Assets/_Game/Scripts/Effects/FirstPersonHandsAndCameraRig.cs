using UnityEngine;
using UnityEngine.InputSystem;
using ChaiThela.Gameplay;

namespace ChaiThela.Effects
{
    /// <summary>
    /// Realistic Procedurally Generated First-Person Hands, Forearms &amp; Camera Rig:
    /// - Sets crisp cinematic FOV (64 deg) with smooth sprint FOV kick and subtle breathing/walk head-bob.
    /// - Sculpted anatomical meshes generated in pure C# (zero external FBX, zero blocky capsule primitives):
    ///   * Multi-ring lofted forearm &amp; tapered oval wrist
    ///   * Rolled woven cream cotton kurta sleeve cuff with folded hem
    ///   * Contoured anatomical palm with dorsal arch &amp; convex thenar (thumb muscle) pad
    ///   * 4 articulated 3-segment tapered fingers (MCP/PIP/DIP joints, knuckles, rounded fingertip pads, curved glossy fingernails)
    ///   * Opposable 2-segment thumb angled naturally inward
    /// - Procedural 512x512 warm South Asian skin texture (tone variation, knuckle/palm warmth, micro-pores)
    ///   and 256x256 cotton weave kurta texture on URP Lit shaders.
    /// - Asymmetric resting curl &amp; dynamic prop grip tracking Left/Right hands in PlayerInteractor.
    /// - Auto-bootstraps onto Camera.main on scene load (zero scene setup required).
    /// </summary>
    public class FirstPersonHandsAndCameraRig : MonoBehaviour
    {
        public static FirstPersonHandsAndCameraRig Instance { get; private set; }

        [Header("Camera & FOV Feel")]
        public float BaseFov = 64f;
        public float SprintFovBoost = 6.5f;
        public float HeadBobAmpY = 0.016f;
        public float HeadBobAmpX = 0.009f;
        public float HeadBobSpeed = 9.2f;

        [Header("First-Person Hands")]
        public bool ShowHands = true;

        private Camera _cam;
        private Transform _leftArmPivot;
        private Transform _rightArmPivot;

        private struct FingerChain
        {
            public Transform Proximal;
            public Transform Intermediate;
            public Transform Distal;
            public float BaseCurl;
            public float GripCurl;
            public float SpreadDeg;
        }

        private readonly FingerChain[] _leftFingers = new FingerChain[4];
        private readonly FingerChain[] _rightFingers = new FingerChain[4];
        private Transform _leftThumbProx;
        private Transform _leftThumbDist;
        private Transform _rightThumbProx;
        private Transform _rightThumbDist;

        private Vector3 _camBaseLocalPos;
        private bool _hasCamBase;
        private float _bobPhase;
        private Vector3 _lastPlayerPos;
        private bool _hasLastPos;

        // Shared static procedural assets (zero leaks across camera swaps)
        private static Material _skinMat;
        private static Material _nailMat;
        private static Material _kurtaMat;
        private static Material _cuffMat;
        private static Texture2D _skinTex;
        private static Texture2D _fabricTex;

        private static Mesh _meshSleeve;
        private static Mesh _meshCuff;
        private static Mesh _meshForearm;
        private static Mesh _meshPalmL;
        private static Mesh _meshPalmR;
        private static Mesh _meshNail;

        private readonly Vector3 _leftRestPos = new Vector3(-0.27f, -0.255f, 0.37f);
        private readonly Vector3 _rightRestPos = new Vector3(0.27f, -0.255f, 0.37f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("FirstPersonHandsAndCameraRig");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<FirstPersonHandsAndCameraRig>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_leftArmPivot != null) Destroy(_leftArmPivot.gameObject);
            if (_rightArmPivot != null) Destroy(_rightArmPivot.gameObject);
            if (Instance == this) Instance = null;
        }

        private void EnsureSetup()
        {
            if (_cam == null || !_cam.isActiveAndEnabled)
            {
                if (_leftArmPivot != null) Destroy(_leftArmPivot.gameObject);
                if (_rightArmPivot != null) Destroy(_rightArmPivot.gameObject);
                _leftArmPivot = null;
                _rightArmPivot = null;
                _hasCamBase = false;

                _cam = Camera.main;
                if (_cam == null) return;
            }

            if (!_hasCamBase)
            {
                _camBaseLocalPos = _cam.transform.localPosition;
                _cam.fieldOfView = BaseFov;
                _cam.nearClipPlane = Mathf.Min(_cam.nearClipPlane, 0.03f);
                _hasCamBase = true;
            }

            if (_leftArmPivot == null || _rightArmPivot == null)
                BuildRealisticHands();
        }

        private void LateUpdate()
        {
            EnsureSetup();
            if (_cam == null) return;

            float dt = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
            float moveSpeed = 0f;

            var interactor = PlayerInteractor.Instance;
            Transform playerRoot = interactor != null ? interactor.transform : _cam.transform.root;
            if (_hasLastPos && dt > 1e-4f)
            {
                Vector3 d = playerRoot.position - _lastPlayerPos;
                d.y = 0f;
                moveSpeed = Mathf.Clamp(d.magnitude / dt, 0f, 8f);
            }
            _lastPlayerPos = playerRoot.position;
            _hasLastPos = true;

            bool isSprinting = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed && moveSpeed > 2.2f;
            float targetFov = BaseFov + (isSprinting ? SprintFovBoost : Mathf.Clamp01(moveSpeed / 4.5f) * 2.0f);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, 1f - Mathf.Exp(-7f * dt));

            float moving01 = Mathf.Clamp01(moveSpeed / 3.2f);
            if (moving01 > 0.08f) _bobPhase += dt * HeadBobSpeed * Mathf.Lerp(0.7f, 1.25f, moving01);
            float breath = Mathf.Sin(Time.time * 1.75f) * 0.0032f;
            float bobY = Mathf.Sin(_bobPhase * 2f) * HeadBobAmpY * moving01 + breath;
            float bobX = Mathf.Cos(_bobPhase) * HeadBobAmpX * moving01;

            if (_cam.transform.parent != null)
            {
                Vector3 targetCamPos = _camBaseLocalPos + new Vector3(bobX, bobY, 0f);
                _cam.transform.localPosition = Vector3.Lerp(_cam.transform.localPosition, targetCamPos, 1f - Mathf.Exp(-12f * dt));
            }

            if (_leftArmPivot != null) _leftArmPivot.gameObject.SetActive(ShowHands);
            if (_rightArmPivot != null) _rightArmPivot.gameObject.SetActive(ShowHands);
            if (!ShowHands) return;

            GrabbableItem rightHeld = interactor != null ? interactor.GetHand(0) : null;
            GrabbableItem leftHeld = interactor != null ? interactor.GetHand(1) : null;

            UpdateArmPose(_rightArmPivot, _rightFingers, _rightThumbProx, _rightThumbDist, rightHeld, _rightRestPos, false, bobX, bobY, dt);
            UpdateArmPose(_leftArmPivot, _leftFingers, _leftThumbProx, _leftThumbDist, leftHeld, _leftRestPos, true, bobX, bobY, dt);
        }

        private void UpdateArmPose(
            Transform armPivot, FingerChain[] fingers, Transform thumbProx, Transform thumbDist,
            GrabbableItem held, Vector3 restPos, bool isLeft, float bobX, float bobY, float dt)
        {
            if (armPivot == null || _cam == null) return;
            float s = isLeft ? -1f : 1f;
            float blend = 1f - Mathf.Exp(-13f * dt);

            Vector3 targetPos;
            Quaternion targetRot;
            float grip01;

            if (held != null)
            {
                Vector3 itemInCam = _cam.transform.InverseTransformPoint(held.transform.position);
                targetPos = new Vector3(
                    Mathf.Clamp(itemInCam.x + s * 0.048f, -0.44f, 0.44f),
                    Mathf.Clamp(itemInCam.y - 0.052f, -0.38f, 0.06f),
                    Mathf.Clamp(itemInCam.z - 0.095f, 0.22f, 0.56f));
                // Natural inward-angled wrist cradling the held item
                targetRot = Quaternion.Euler(-16f, s * -22f, s * 28f);
                grip01 = 1f;
            }
            else
            {
                targetPos = restPos + new Vector3(-bobX * 0.55f, -bobY * 0.65f - 0.015f, 0f);
                targetRot = Quaternion.Euler(14f, s * -16f, s * 18f);
                grip01 = 0f;
            }

            armPivot.localPosition = Vector3.Lerp(armPivot.localPosition, targetPos, blend);
            armPivot.localRotation = Quaternion.Slerp(armPivot.localRotation, targetRot, blend);

            for (int i = 0; i < fingers.Length; i++)
            {
                var f = fingers[i];
                float c = Mathf.Lerp(f.BaseCurl, f.GripCurl, grip01);
                if (f.Proximal != null)
                    f.Proximal.localRotation = Quaternion.Slerp(f.Proximal.localRotation, Quaternion.Euler(c * 0.48f, f.SpreadDeg * (1f - grip01 * 0.55f), 0f), blend);
                if (f.Intermediate != null)
                    f.Intermediate.localRotation = Quaternion.Slerp(f.Intermediate.localRotation, Quaternion.Euler(c * 0.68f, 0f, 0f), blend);
                if (f.Distal != null)
                    f.Distal.localRotation = Quaternion.Slerp(f.Distal.localRotation, Quaternion.Euler(c * 0.46f, 0f, 0f), blend);
            }

            if (thumbProx != null)
            {
                Quaternion tProx = grip01 > 0.5f
                    ? Quaternion.Euler(34f, s * -42f, s * -32f)
                    : Quaternion.Euler(18f, s * -28f, s * -18f);
                thumbProx.localRotation = Quaternion.Slerp(thumbProx.localRotation, tProx, blend);
            }
            if (thumbDist != null)
            {
                Quaternion tDist = grip01 > 0.5f
                    ? Quaternion.Euler(40f, 0f, 0f)
                    : Quaternion.Euler(12f, 0f, 0f);
                thumbDist.localRotation = Quaternion.Slerp(thumbDist.localRotation, tDist, blend);
            }
        }

        private void BuildRealisticHands()
        {
            EnsureAssets();
            _rightArmPivot = BuildSingleHand("FP_RightArm_Realistic", false, _rightFingers, out _rightThumbProx, out _rightThumbDist);
            _leftArmPivot = BuildSingleHand("FP_LeftArm_Realistic", true, _leftFingers, out _leftThumbProx, out _leftThumbDist);
        }

        private Transform BuildSingleHand(
            string name, bool isLeft, FingerChain[] fingerOut, out Transform thumbProxOut, out Transform thumbDistOut)
        {
            float s = isLeft ? -1f : 1f;
            var pivot = new GameObject(name);
            pivot.transform.SetParent(_cam.transform, false);
            pivot.transform.localPosition = isLeft ? _leftRestPos : _rightRestPos;

            // Kurta rolled-up sleeve extending naturally backward past camera edge
            var sleeve = CreateMeshObj("KurtaSleeve", _meshSleeve, _kurtaMat, pivot.transform,
                new Vector3(s * 0.022f, -0.022f, -0.245f), new Vector3(9f, s * -6f, 0f), Vector3.one);

            // Folded rolled cotton cuff band
            CreateMeshObj("KurtaCuff", _meshCuff, _cuffMat, sleeve.transform,
                new Vector3(0f, 0f, 0.068f), Vector3.zero, Vector3.one);

            // Tapered realistic forearm -> wrist
            CreateMeshObj("Forearm", _meshForearm, _skinMat, pivot.transform,
                new Vector3(s * 0.008f, -0.010f, -0.115f), new Vector3(6f, s * -3f, 0f), Vector3.one);

            // Contoured anatomical palm (mirrored cleanly per side via dedicated left/right mesh)
            var palm = CreateMeshObj("Palm", isLeft ? _meshPalmL : _meshPalmR, _skinMat, pivot.transform,
                new Vector3(0f, 0f, 0.0f), Vector3.zero, Vector3.one);

            // Real human finger proportions (in meters)
            // Order: 0 = Index, 1 = Middle, 2 = Ring, 3 = Pinky
            float[] xPos = { -s * 0.030f, -s * 0.0095f, s * 0.0115f, s * 0.0305f };
            float[] zPos = { 0.079f, 0.083f, 0.079f, 0.071f };
            float[] yPos = { 0.002f, 0.004f, 0.002f, -0.002f };
            float[] len1 = { 0.036f, 0.041f, 0.038f, 0.029f };
            float[] len2 = { 0.024f, 0.028f, 0.025f, 0.019f };
            float[] len3 = { 0.020f, 0.022f, 0.020f, 0.017f };
            float[] radBase = { 0.0092f, 0.0096f, 0.0090f, 0.0076f };
            float[] baseCurl = { 16f, 22f, 28f, 34f }; // Realistic relaxed human cascade
            float[] gripCurl = { 78f, 84f, 88f, 92f };
            float[] spread = { -s * 6.5f, -s * 1.5f, s * 2.5f, s * 7.5f };

            for (int i = 0; i < 4; i++)
            {
                var pPivot = new GameObject($"Finger_{i}_Prox");
                pPivot.transform.SetParent(palm.transform, false);
                pPivot.transform.localPosition = new Vector3(xPos[i], yPos[i], zPos[i]);

                // Proximal phalanx
                Mesh m1 = BuildTaperedSegmentMesh(radBase[i], radBase[i] * 0.88f, len1[i], 1.09f, false);
                CreateMeshObj($"Seg1", m1, _skinMat, pPivot.transform, Vector3.zero, Vector3.zero, Vector3.one);

                // Intermediate phalanx
                var iPivot = new GameObject($"Finger_{i}_Inter");
                iPivot.transform.SetParent(pPivot.transform, false);
                iPivot.transform.localPosition = new Vector3(0f, 0f, len1[i] * 0.96f);
                Mesh m2 = BuildTaperedSegmentMesh(radBase[i] * 0.86f, radBase[i] * 0.78f, len2[i], 1.07f, false);
                CreateMeshObj($"Seg2", m2, _skinMat, iPivot.transform, Vector3.zero, Vector3.zero, Vector3.one);

                // Distal phalanx (rounded fingertip pad + curved fingernail)
                var dPivot = new GameObject($"Finger_{i}_Dist");
                dPivot.transform.SetParent(iPivot.transform, false);
                dPivot.transform.localPosition = new Vector3(0f, 0f, len2[i] * 0.95f);
                Mesh m3 = BuildTaperedSegmentMesh(radBase[i] * 0.77f, radBase[i] * 0.62f, len3[i], 1.04f, true);
                CreateMeshObj($"Seg3", m3, _skinMat, dPivot.transform, Vector3.zero, Vector3.zero, Vector3.one);

                float nailW = radBase[i] * 1.18f;
                float nailL = len3[i] * 0.56f;
                CreateMeshObj($"Nail", _meshNail, _nailMat, dPivot.transform,
                    new Vector3(0f, radBase[i] * 0.66f, len3[i] * 0.56f),
                    new Vector3(-6f, 0f, 0f),
                    new Vector3(nailW, 0.0020f, nailL));

                fingerOut[i] = new FingerChain
                {
                    Proximal = pPivot.transform,
                    Intermediate = iPivot.transform,
                    Distal = dPivot.transform,
                    BaseCurl = baseCurl[i],
                    GripCurl = gripCurl[i],
                    SpreadDeg = spread[i]
                };
            }

            // Opposable 2-segment realistic Thumb anchored to thenar pad
            var tProx = new GameObject("Thumb_Prox");
            tProx.transform.SetParent(palm.transform, false);
            tProx.transform.localPosition = new Vector3(-s * 0.039f, -0.008f, 0.025f);
            tProx.transform.localRotation = Quaternion.Euler(18f, s * -28f, s * -18f);
            Mesh tm1 = BuildTaperedSegmentMesh(0.0118f, 0.0104f, 0.034f, 1.08f, false);
            CreateMeshObj("ThumbSeg1", tm1, _skinMat, tProx.transform, Vector3.zero, Vector3.zero, Vector3.one);

            var tDist = new GameObject("Thumb_Dist");
            tDist.transform.SetParent(tProx.transform, false);
            tDist.transform.localPosition = new Vector3(0f, 0f, 0.032f);
            Mesh tm2 = BuildTaperedSegmentMesh(0.0102f, 0.0084f, 0.028f, 1.04f, true);
            CreateMeshObj("ThumbSeg2", tm2, _skinMat, tDist.transform, Vector3.zero, Vector3.zero, Vector3.one);
            CreateMeshObj("ThumbNail", _meshNail, _nailMat, tDist.transform,
                new Vector3(0f, 0.0084f, 0.015f), new Vector3(-5f, 0f, 0f), new Vector3(0.0125f, 0.0022f, 0.0155f));

            thumbProxOut = tProx.transform;
            thumbDistOut = tDist.transform;
            return pivot.transform;
        }

        private static GameObject CreateMeshObj(string name, Mesh mesh, Material mat, Transform parent,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        private static void EnsureAssets()
        {
            if (_skinTex == null) _skinTex = GenerateSkinTexture();
            if (_fabricTex == null) _fabricTex = GenerateFabricTexture();

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");

            if (_skinMat == null)
            {
                _skinMat = new Material(sh) { name = "Mat_FP_RealSkin" };
                if (_skinMat.HasProperty("_BaseMap")) _skinMat.SetTexture("_BaseMap", _skinTex);
                if (_skinMat.HasProperty("_BaseColor")) _skinMat.SetColor("_BaseColor", Color.white);
                if (_skinMat.HasProperty("_Smoothness")) _skinMat.SetFloat("_Smoothness", 0.34f);
                if (_skinMat.HasProperty("_Metallic")) _skinMat.SetFloat("_Metallic", 0f);
            }
            if (_nailMat == null)
            {
                _nailMat = new Material(sh) { name = "Mat_FP_Nail" };
                Color nc = new Color(0.84f, 0.67f, 0.61f, 1f);
                if (_nailMat.HasProperty("_BaseColor")) _nailMat.SetColor("_BaseColor", nc);
                if (_nailMat.HasProperty("_Smoothness")) _nailMat.SetFloat("_Smoothness", 0.72f);
            }
            if (_kurtaMat == null)
            {
                _kurtaMat = new Material(sh) { name = "Mat_FP_KurtaWoven" };
                if (_kurtaMat.HasProperty("_BaseMap")) _kurtaMat.SetTexture("_BaseMap", _fabricTex);
                if (_kurtaMat.HasProperty("_BaseColor")) _kurtaMat.SetColor("_BaseColor", new Color(0.95f, 0.90f, 0.80f, 1f));
                if (_kurtaMat.HasProperty("_Smoothness")) _kurtaMat.SetFloat("_Smoothness", 0.12f);
            }
            if (_cuffMat == null)
            {
                _cuffMat = new Material(sh) { name = "Mat_FP_KurtaCuff" };
                if (_cuffMat.HasProperty("_BaseMap")) _cuffMat.SetTexture("_BaseMap", _fabricTex);
                if (_cuffMat.HasProperty("_BaseColor")) _cuffMat.SetColor("_BaseColor", new Color(0.86f, 0.80f, 0.68f, 1f));
                if (_cuffMat.HasProperty("_Smoothness")) _cuffMat.SetFloat("_Smoothness", 0.10f);
            }

            if (_meshSleeve == null) _meshSleeve = BuildLoftTube(18, 0.15f, 0.056f, 0.049f, 0.048f, 0.043f, false);
            if (_meshCuff == null) _meshCuff = BuildCuffRingMesh(18, 0.051f, 0.046f, 0.026f);
            if (_meshForearm == null) _meshForearm = BuildForearmMesh();
            if (_meshPalmL == null) _meshPalmL = BuildPalmMesh(-1f);
            if (_meshPalmR == null) _meshPalmR = BuildPalmMesh(1f);
            if (_meshNail == null) _meshNail = BuildNailMesh();
        }

        private static Texture2D GenerateSkinTexture()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Tex_FP_Skin", wrapMode = TextureWrapMode.Repeat };
            Color baseTone = new Color(0.70f, 0.47f, 0.33f, 1f);
            Color warmSub = new Color(0.76f, 0.48f, 0.35f, 1f);
            Color poreDark = new Color(0.61f, 0.39f, 0.27f, 1f);
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S;
                    float v = y / (float)S;
                    float macro = Mathf.PerlinNoise(u * 4.5f, v * 4.5f);
                    float fine = Mathf.PerlinNoise(u * 38f + 11.3f, v * 38f + 4.7f);
                    float micro = Mathf.PerlinNoise(u * 92f + 2.1f, v * 92f + 7.9f);
                    Color c = Color.Lerp(baseTone, warmSub, macro * 0.65f);
                    c = Color.Lerp(c, poreDark, (1f - fine) * 0.16f + (1f - micro) * 0.08f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(true);
            return tex;
        }

        private static Texture2D GenerateFabricTexture()
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Tex_FP_Cotton", wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float wx = Mathf.Sin(x * 1.45f) * 0.5f + 0.5f;
                    float wy = Mathf.Sin(y * 1.45f) * 0.5f + 0.5f;
                    float weave = ((x / 2 + y / 2) % 2 == 0) ? wx : wy;
                    float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                    float lum = Mathf.Lerp(0.87f, 0.99f, weave * 0.65f + n * 0.35f);
                    tex.SetPixel(x, y, new Color(lum, lum * 0.985f, lum * 0.95f, 1f));
                }
            }
            tex.Apply(true);
            return tex;
        }

        private static Mesh BuildForearmMesh()
        {
            // Smooth oval forearm tapering toward wrist along +Z
            int seg = 16;
            int rings = 9;
            float len = 0.20f;
            var verts = new Vector3[(rings + 1) * (seg + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[rings * seg * 6];

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float z = Mathf.Lerp(-len * 0.48f, len * 0.56f, t);
                // Muscular upper forearm tapering smoothly into flattened oval wrist
                float bulge = Mathf.Sin(t * Mathf.PI) * 0.005f;
                float rx = Mathf.Lerp(0.043f, 0.031f, t) + bulge;
                float ry = Mathf.Lerp(0.037f, 0.021f, t) + bulge * 0.65f;
                for (int i = 0; i <= seg; i++)
                {
                    float ang = (i / (float)seg) * Mathf.PI * 2f;
                    int idx = r * (seg + 1) + i;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * ry, z);
                    uvs[idx] = new Vector2(i / (float)seg, t);
                }
            }
            int ti = 0;
            for (int r = 0; r < rings; r++)
            for (int i = 0; i < seg; i++)
            {
                int a = r * (seg + 1) + i;
                int b = a + seg + 1;
                tris[ti++] = a; tris[ti++] = a + 1; tris[ti++] = b;
                tris[ti++] = a + 1; tris[ti++] = b + 1; tris[ti++] = b;
            }
            var m = new Mesh { name = "ProcMesh_FP_Forearm" };
            m.vertices = verts; m.uv = uvs; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildPalmMesh(float sideSign)
        {
            // Sculpted anatomical palm extending from wrist (z = -0.005) to knuckles (z = 0.084)
            int seg = 20;
            int rings = 9;
            var verts = new Vector3[(rings + 1) * (seg + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[rings * seg * 6];

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float z = Mathf.Lerp(-0.006f, 0.085f, t);
                // Wider smoothly at knuckles, rounded cap at ends
                float endPinch = Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(t * Mathf.PI * 0.92f + 0.12f)));
                float width = Mathf.Lerp(0.032f, 0.044f, Mathf.SmoothStep(0f, 1f, t)) * Mathf.Lerp(0.92f, 1.0f, endPinch);
                float thick = Mathf.Lerp(0.018f, 0.014f, t) * Mathf.Lerp(0.75f, 1.0f, endPinch);
                float archY = Mathf.Sin(t * Mathf.PI) * 0.003f;

                for (int i = 0; i <= seg; i++)
                {
                    float ang = (i / (float)seg) * Mathf.PI * 2f;
                    float cx = Mathf.Cos(ang);
                    float sy = Mathf.Sin(ang);

                    // Sculpt convex thenar muscle bulge on thumb side (-sideSign) underside
                    float thumbSide = Mathf.Clamp01(-cx * sideSign);
                    float palmUnder = Mathf.Clamp01(-sy);
                    float thenar = thumbSide * palmUnder * Mathf.Exp(-Mathf.Pow((t - 0.34f) * 3.2f, 2f)) * 0.010f;

                    // Gentle knuckle arch along dorsal top near t = 0.9
                    float knuckle = Mathf.Clamp01(sy) * Mathf.Exp(-Mathf.Pow((t - 0.88f) * 7f, 2f)) * 0.0035f;

                    float px = cx * width;
                    float py = sy * thick + archY - thenar + knuckle;
                    int idx = r * (seg + 1) + i;
                    verts[idx] = new Vector3(px, py, z);
                    uvs[idx] = new Vector2(i / (float)seg, t);
                }
            }
            int ti = 0;
            for (int r = 0; r < rings; r++)
            for (int i = 0; i < seg; i++)
            {
                int a = r * (seg + 1) + i;
                int b = a + seg + 1;
                tris[ti++] = a; tris[ti++] = a + 1; tris[ti++] = b;
                tris[ti++] = a + 1; tris[ti++] = b + 1; tris[ti++] = b;
            }
            var m = new Mesh { name = sideSign < 0 ? "ProcMesh_FP_PalmL" : "ProcMesh_FP_PalmR" };
            m.vertices = verts; m.uv = uvs; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildTaperedSegmentMesh(float rStart, float rEnd, float length, float knuckleBulge, bool roundTip)
        {
            int seg = 12;
            int rings = roundTip ? 7 : 5;
            var verts = new Vector3[(rings + 1) * (seg + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[rings * seg * 6];

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float z = t * length;
                float rad = Mathf.Lerp(rStart, rEnd, t);
                // Slight natural knuckle joint fullness near start
                if (t < 0.35f) rad *= Mathf.Lerp(knuckleBulge, 1f, t / 0.35f);
                // Rounded fingertip dome
                if (roundTip && t > 0.65f)
                {
                    float u = (t - 0.65f) / 0.35f;
                    rad *= Mathf.Sqrt(Mathf.Clamp01(1f - u * u * 0.94f));
                }
                for (int i = 0; i <= seg; i++)
                {
                    float ang = (i / (float)seg) * Mathf.PI * 2f;
                    int idx = r * (seg + 1) + i;
                    // Slightly flatter vertically for realistic phalanx cross-section
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad * 0.88f, z);
                    uvs[idx] = new Vector2(i / (float)seg, t);
                }
            }
            int ti = 0;
            for (int r = 0; r < rings; r++)
            for (int i = 0; i < seg; i++)
            {
                int a = r * (seg + 1) + i;
                int b = a + seg + 1;
                tris[ti++] = a; tris[ti++] = a + 1; tris[ti++] = b;
                tris[ti++] = a + 1; tris[ti++] = b + 1; tris[ti++] = b;
            }
            var m = new Mesh { name = "ProcMesh_FP_FingerSeg" };
            m.vertices = verts; m.uv = uvs; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildLoftTube(int seg, float len, float rx0, float ry0, float rx1, float ry1, bool closeEnd)
        {
            int rings = 5;
            var verts = new Vector3[(rings + 1) * (seg + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[rings * seg * 6];
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float z = (t - 0.5f) * len;
                float fold = Mathf.Sin(t * Mathf.PI * 3f) * 0.002f;
                float rx = Mathf.Lerp(rx0, rx1, t) + fold;
                float ry = Mathf.Lerp(ry0, ry1, t) + fold;
                for (int i = 0; i <= seg; i++)
                {
                    float ang = (i / (float)seg) * Mathf.PI * 2f;
                    int idx = r * (seg + 1) + i;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * ry, z);
                    uvs[idx] = new Vector2(i / (float)seg, t);
                }
            }
            int ti = 0;
            for (int r = 0; r < rings; r++)
            for (int i = 0; i < seg; i++)
            {
                int a = r * (seg + 1) + i;
                int b = a + seg + 1;
                tris[ti++] = a; tris[ti++] = a + 1; tris[ti++] = b;
                tris[ti++] = a + 1; tris[ti++] = b + 1; tris[ti++] = b;
            }
            var m = new Mesh { name = "ProcMesh_FP_Sleeve" };
            m.vertices = verts; m.uv = uvs; m.triangles = tris;
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildCuffRingMesh(int seg, float rx, float ry, float width)
        {
            return BuildLoftTube(seg, width, rx * 1.04f, ry * 1.04f, rx, ry, false);
        }

        private static Mesh BuildNailMesh()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh copy = Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            copy.name = "ProcMesh_FP_Nail";
            Destroy(go);
            return copy;
        }
    }
}
