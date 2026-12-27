using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Domain
{
    /// <summary>
    /// Loads Assets/_Game/Data/npc_dialogues.json (530+ unique original Hinglish lines)
    /// and serves random non-repeating lines per category for speech bubbles & reactions.
    /// Includes built-in Phase 3 serving/payment Hinglish reaction pools.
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

        private static readonly Dictionary<string, string[]> BuiltInReactions = new Dictionary<string, string[]>
        {
            ["perfect_kadak"] = new[]
            {
                "Arre waah! Ekdum kadak chai!",
                "Uff, kya swaad hai bhai — maza aa gaya!",
                "Aisi chai toh Taj mein bhi nahi milti!",
                "Dil khush kar diya ustaad! Tip le lo.",
                "Subah ban gayi meri — 10/10 kadak!"
            },
            ["good_chai"] = new[]
            {
                "Badiya chai hai bhaiya!",
                "Garam aur tasty, thanks!",
                "Chai achhi bani hai, phir aunga!",
                "Sahi kadak hai, kaam chal jayega!"
            },
            ["unstrained_chai"] = new[]
            {
                "Arre bhai, patti muh mein aa gayi!",
                "Channi use karna bhool gaye kya?",
                "Chai badiya hai par patti chhaan dete!",
                "Oye hoye, patti ka tadka lag gaya muh mein!"
            },
            ["burnt_or_bad"] = new[]
            {
                "Thoda watery hai yaar...",
                "Arre, chai jal gayi hai kya?",
                "Kya bhai, doodh-paani lag raha hai.",
                "Isse achhi toh office ki machine deti hai..."
            },
            ["wrong_recipe"] = new[]
            {
                "Order kuch aur tha bhaiya, par chalo pee leta hoon.",
                "Arre, cheeni/cup thoda gadbad ho gaya!",
                "Agli baar order dhyaan se dekhna bhai!"
            },
            ["impatient_leave"] = new[]
            {
                "Bahut der ho gayi, office late ho raha hai!",
                "Itna wait kaun karta hai, main ja raha hoon!",
                "Bhaiya kal aunga, abhi jaldi hai!"
            },
            ["cash_pay"] = new[]
            {
                "Ye lo cash bhaiya!",
                "Chhutta rakh lo, badiya chai thi.",
                "Jar mein daal diya cash!"
            },
            ["upi_pay"] = new[]
            {
                "Scan kar diya bhaiya, check soundbox!",
                "UPI kar diya — aayi kya awaaz?",
                "GPay/PhonePe done boss!"
            }
        };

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
                _ => null
            };

            if (pool == null || pool.Length == 0)
            {
                if (BuiltInReactions.TryGetValue(category, out var builtIn) && builtIn.Length > 0)
                    pool = builtIn;
                else
                    pool = _data.gender_neutral;
            }

            if (pool == null || pool.Length == 0) return fallback;
            if (pool.Length == 1) return pool[0];

            int last = _lastIdx.TryGetValue(category, out int v) ? v : -1;
            int idx = UnityEngine.Random.Range(0, pool.Length);
            if (idx == last) idx = (idx + 1) % pool.Length;
            _lastIdx[category] = idx;
            return pool[idx];
        }

        public static string GetReaction(string category, string fallback = "Arre waah, garam chai!")
        {
            return GetRandom(category, fallback);
        }
    }
}
