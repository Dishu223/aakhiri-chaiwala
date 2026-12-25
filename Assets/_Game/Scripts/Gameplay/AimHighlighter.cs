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
            public Color OutlineCol;
            public float OutlineWidth;
        }

        private GameObject _currentRoot;
        private readonly List<SavedState> _saved = new List<SavedState>();

        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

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
                if (r == null || r is ParticleSystemRenderer) continue;
                var m = r.material;
                if (m == null || !m.HasProperty(OutlineColorId) || !m.HasProperty(OutlineWidthId)) continue;

                _saved.Add(new SavedState
                {
                    Rend = r,
                    Mat = m,
                    OutlineCol = m.GetColor(OutlineColorId),
                    OutlineWidth = m.GetFloat(OutlineWidthId)
                });
                m.SetColor(OutlineColorId, GamePalette.Marigold);
                m.SetFloat(OutlineWidthId, Mathf.Max(0.0085f, m.GetFloat(OutlineWidthId) * 2.4f));
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _saved.Count; i++)
            {
                var s = _saved[i];
                if (s.Mat != null)
                {
                    s.Mat.SetColor(OutlineColorId, s.OutlineCol);
                    s.Mat.SetFloat(OutlineWidthId, s.OutlineWidth);
                }
            }
            _saved.Clear();
            _currentRoot = null;
        }

        private void OnDisable() => Clear();
    }
}
