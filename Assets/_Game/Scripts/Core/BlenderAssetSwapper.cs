using UnityEngine;

namespace ChaiThela.Core
{
    /// <summary>
    /// Drop-in bridge for Blender-generated FBX assets.
    /// Put matching FBX files into Assets/_Game/Resources/BlenderModels/<assetName>.fbx
    /// (or run the Blender swapper menu) to replace procedural meshes automatically with zero code changes.
    /// </summary>
    public class BlenderAssetSlot : MonoBehaviour
    {
        [Tooltip("Expected Blender asset name, e.g. Thela_Base, Cup_Kulhad, Dabba_Adrak")]
        public string AssetName;

        [Tooltip("If true, tries loading a drop-in prefab/model from Resources/BlenderModels/ on Awake")]
        public bool AutoLoadFromResources = true;

        private void Awake()
        {
            if (!AutoLoadFromResources || string.IsNullOrEmpty(AssetName)) return;
            var replacement = Resources.Load<GameObject>($"BlenderModels/{AssetName}");
            if (replacement == null) return;

            for (int i = transform.childCount - 1; i >= 0; i--)
                transform.GetChild(i).gameObject.SetActive(false);

            var inst = Instantiate(replacement, transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            inst.name = $"{AssetName}_Blender";
        }
    }
}
