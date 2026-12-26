using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Domain
{
    /// <summary>
    /// Loads Assets/_Game/Data/npc_dialogues.json (530+ unique original Hinglish lines)
    /// and serves random non-repeating lines per category for speech bubbles & reactions.
    /// </summary>
    public static class DialogueDatabase
    {
        [Serializable]
        private class RawDialogueData
        {
            public string[] male_to_male;
            public string[] female_to_female;
            public string[] male_to_female;
            public string[] gender_neutral;
            public string[] chowkidar_wisdom;
            public string[] bell_spam;
            public string[] chai_slip;
            public string[] price_shock;
            public string[] dog_reactions;
        }

        private static RawDialogueData _data;
        private static readonly Dictionary<string, int> _lastIdx = new Dictionary<string, int>();

        private static void EnsureLoaded()
        {
            if (_data != null) return;
            try
            {
                string path = System.IO.Path.Combine(Application.dataPath, "_Game/Data/npc_dialogues.json");
                if (System.IO.File.Exists(path))
                {
                    string json = System.IO.File.ReadAllText(path);
                    _data = JsonUtility.FromJson<RawDialogueData>(json);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DialogueDatabase] Load fallback: {e.Message}");
            }
            if (_data == null) _data = new RawDialogueData();
        }

        public static string GetRandom(string category, string fallback = "Arre waah, garam chai!")
        {
            EnsureLoaded();
            string[] pool = category switch
            {
                "male_to_male" => _data.male_to_male,
                "female_to_female" => _data.female_to_female,
                "male_to_female" => _data.male_to_female,
                "gender_neutral" => _data.gender_neutral,
                "chowkidar_wisdom" => _data.chowkidar_wisdom,
                "bell_spam" => _data.bell_spam,
                "chai_slip" => _data.chai_slip,
                "price_shock" => _data.price_shock,
                "dog_reactions" => _data.dog_reactions,
                _ => _data.gender_neutral
            };

            if (pool == null || pool.Length == 0) return fallback;
            if (pool.Length == 1) return pool[0];

            int last = _lastIdx.TryGetValue(category, out int v) ? v : -1;
            int idx = UnityEngine.Random.Range(0, pool.Length);
            if (idx == last) idx = (idx + 1) % pool.Length;
            _lastIdx[category] = idx;
            return pool[idx];
        }
    }
}
