using System.Collections.Generic;
using UnityEngine;
using ChaiThela.Core;

namespace ChaiThela.Gameplay
{
    /// <summary>
    /// Boosts and warms the ChaiDusk/Toon outline on whichever interactable the player aims at
    /// so selection feedback is crisp, instant, and diegetic (no ugly glowing boxes!).
    /// </summary>
    public class AimHighlighter : MonoBehaviour
    {
        public static AimHighlighter Instance { get; private set; }

        private struct SavedState
        {
            public Renderer Rend;
            public Material Mat;
            public bool IsToonOutline;
            public Color OutlineCol;
            public float OutlineWidth;
            public Color EmissionCol;
            public bool HadEmissionKeyword;
        }

        private GameObject _currentRoot;
        private readonly List<SavedState> _saved = new List<SavedState>();

        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void SetHighlighted(GameObject targetRoot)
        {
            if (targetRoot == _currentRoot) return;
            Clear();
            if (targetRoot == null) return;

            _currentRoot = targetRoot;
            var renderers = targetRoot.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
                var m = r.material;
                if (m == null) continue;

                if (m.HasProperty(OutlineColorId) && m.HasProperty(OutlineWidthId))
                {
                    _saved.Add(new SavedState
                    {
                        Rend = r,
                        Mat = m,
                        IsToonOutline = true,
                        OutlineCol = m.GetColor(OutlineColorId),
                        OutlineWidth = m.GetFloat(OutlineWidthId)
                    });
                    m.SetColor(OutlineColorId, GamePalette.Marigold);
                    m.SetFloat(OutlineWidthId, Mathf.Max(0.0085f, m.GetFloat(OutlineWidthId) * 2.4f));
                }
                else if (m.HasProperty(EmissionColorId))
                {
                    // Warm subtle marigold rim glow for Blender FBX URP Lit materials!
                    bool hadKw = m.IsKeywordEnabled("_EMISSION");
                    _saved.Add(new SavedState
                    {
                        Rend = r,
                        Mat = m,
                        IsToonOutline = false,
                        EmissionCol = m.GetColor(EmissionColorId),
                        HadEmissionKeyword = hadKw
                    });
                    m.EnableKeyword("_EMISSION");
                    m.SetColor(EmissionColorId, GamePalette.Marigold * 0.24f);
                }
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _saved.Count; i++)
            {
                var s = _saved[i];
                if (s.Mat == null) continue;
                if (s.IsToonOutline)
                {
                    s.Mat.SetColor(OutlineColorId, s.OutlineCol);
                    s.Mat.SetFloat(OutlineWidthId, s.OutlineWidth);
                }
                else
                {
                    s.Mat.SetColor(EmissionColorId, s.EmissionCol);
                    if (!s.HadEmissionKeyword) s.Mat.DisableKeyword("_EMISSION");
                }
            }
            _saved.Clear();
            _currentRoot = null;
        }

        private void OnDisable() => Clear();
    }
}
