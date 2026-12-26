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

        private GameObject _currentRoot;
        private readonly List<GameObject> _outlineShells = new List<GameObject>();
        private Material _outlineMat;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private Material GetOutlineMaterial()
        {
            if (_outlineMat != null) return _outlineMat;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Standard");
            _outlineMat = new Material(sh) { name = "Mat_AimOutlineShell" };
            _outlineMat.color = new Color(1.0f, 0.72f, 0.14f, 1.0f);
            if (_outlineMat.HasProperty("_BaseColor"))
                _outlineMat.SetColor("_BaseColor", new Color(1.0f, 0.72f, 0.14f, 1.0f));
            // Cull Front renders ONLY the expanded outer backface hull -> true crisp 3D silhouette outline!
            if (_outlineMat.HasProperty("_Cull"))
                _outlineMat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Front);
            _outlineMat.renderQueue = 2450;
            return _outlineMat;
        }

        public void SetHighlighted(GameObject targetRoot)
        {
            if (targetRoot == _currentRoot) return;
            Clear();
            if (targetRoot == null) return;

            _currentRoot = targetRoot;
            var mat = GetOutlineMaterial();
            var mfs = targetRoot.GetComponentsInChildren<MeshFilter>(false);
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf == null || mf.sharedMesh == null) continue;
                var srcMr = mf.GetComponent<MeshRenderer>();
                if (srcMr == null || !srcMr.enabled) continue;

                var shell = new GameObject("_AimOutlineShell");
                shell.transform.SetParent(mf.transform, false);
                shell.transform.localPosition = Vector3.zero;
                shell.transform.localRotation = Quaternion.identity;
                shell.transform.localScale = Vector3.one * 1.045f;
                var smf = shell.AddComponent<MeshFilter>();
                smf.sharedMesh = mf.sharedMesh;
                var smr = shell.AddComponent<MeshRenderer>();
                smr.sharedMaterial = mat;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = false;
                _outlineShells.Add(shell);
            }
        }

        public void Clear()
        {
            for (int i = _outlineShells.Count - 1; i >= 0; i--)
                if (_outlineShells[i] != null) Destroy(_outlineShells[i]);
            _outlineShells.Clear();
            _currentRoot = null;
        }

        private void OnDisable() => Clear();
    }
}
