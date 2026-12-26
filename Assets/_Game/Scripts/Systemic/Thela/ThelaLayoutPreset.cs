using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Systemic
{
    /// <summary>
    /// Optional one-click layout template entry so players can auto-arrange OR arrange 100% manually.
    /// </summary>
    [Serializable]
    public struct ThelaLayoutSlotEntry
    {
        public string ItemId;
        public Vector3 LocalPosition;
        public Vector3 LocalEuler;
    }

    [CreateAssetMenu(fileName = "Preset_StarterChai", menuName = "AakhiriChaiwala/Systemic/Thela Layout Preset")]
    public class ThelaLayoutPreset : ScriptableObject
    {
        public string PresetName = "Starter Chai Setup";
        public List<ThelaLayoutSlotEntry> Entries = new List<ThelaLayoutSlotEntry>();
    }
}
