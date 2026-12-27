using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Audio
{
    [Serializable]
    public class TrimmedAudioEntry
    {
        public string Id = "SoundName";
        [Tooltip("Drag and drop any AudioClip here.")]
        public AudioClip Clip;
        [Tooltip("Start offset in seconds inside the clip.")]
        [Min(0f)] public float StartTime = 0f;
        [Tooltip("End offset in seconds (0 = play until the end of the clip).")]
        [Min(0f)] public float EndTime = 0f;
        [Range(0f, 1.5f)] public float Volume = 0.85f;
        [Range(0.5f, 2f)] public float PitchMin = 0.96f;
        [Range(0.5f, 2f)] public float PitchMax = 1.04f;
        public bool Loop = false;

        public float EffectiveEndTime
        {
            get
            {
                if (Clip == null) return 0f;
                return (EndTime > StartTime + 0.01f && EndTime <= Clip.length) ? EndTime : Clip.length;
            }
        }

        public float TrimmedDuration => Clip == null ? 0f : Mathf.Max(0f, EffectiveEndTime - Mathf.Clamp(StartTime, 0f, Clip.length));
    }

    /// <summary>
    /// Drag-and-drop audio clip bank with per-clip Start/End trimming and live Edit-Mode preview buttons.
    /// Create via: Assets -> Create -> Chai Thela -> Audio Clip Bank (or menu: Chai Thela -> Tools).
    /// </summary>
    [CreateAssetMenu(menuName = "Chai Thela/Audio Clip Bank", fileName = "ChaiAudioClipBank")]
    public class ChaiAudioClipBankSO : ScriptableObject
    {
        public List<TrimmedAudioEntry> Entries = new List<TrimmedAudioEntry>
        {
            new TrimmedAudioEntry { Id = "PourChai", Volume = 0.80f },
            new TrimmedAudioEntry { Id = "PourWater", Volume = 0.72f },
            new TrimmedAudioEntry { Id = "PourMilk", Volume = 0.75f },
            new TrimmedAudioEntry { Id = "CupShatterGlass", Volume = 0.90f },
            new TrimmedAudioEntry { Id = "KulhadBreak", Volume = 0.88f },
            new TrimmedAudioEntry { Id = "MortarCrush", Volume = 0.82f, PitchMin = 0.90f, PitchMax = 1.12f },
            new TrimmedAudioEntry { Id = "ChanniTap", Volume = 0.75f, PitchMin = 0.95f, PitchMax = 1.10f },
            new TrimmedAudioEntry { Id = "GasIgnite", Volume = 0.80f },
            new TrimmedAudioEntry { Id = "BoilSimmerLoop", Volume = 0.45f, Loop = true },
            new TrimmedAudioEntry { Id = "CashCoin", Volume = 0.85f },
            new TrimmedAudioEntry { Id = "UpiDing", Volume = 0.85f },
            new TrimmedAudioEntry { Id = "CustomerSip", Volume = 0.65f },
            new TrimmedAudioEntry { Id = "ChaurahaAmbience", Volume = 0.35f, Loop = true },
            new TrimmedAudioEntry { Id = "BirdsAmbience", Volume = 0.40f, Loop = true },
            new TrimmedAudioEntry { Id = "AutoHorn", Volume = 0.48f, PitchMin = 0.92f, PitchMax = 1.08f },
            new TrimmedAudioEntry { Id = "BroomSweep", Volume = 0.60f },
            new TrimmedAudioEntry { Id = "CupPlace", Volume = 0.55f, PitchMin = 0.92f, PitchMax = 1.08f },
            new TrimmedAudioEntry { Id = "ItemPickup", Volume = 0.50f, PitchMin = 0.94f, PitchMax = 1.06f },
        };

        public TrimmedAudioEntry Find(string id)
        {
            if (Entries == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i] != null && string.Equals(Entries[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return Entries[i];
            }
            return null;
        }
    }
}
