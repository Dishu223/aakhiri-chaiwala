using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ChaiThela.Audio
{
    /// <summary>
    /// Lightweight runtime player for ChaiAudioClipBankSO.
    /// Plays any clip strictly between its configured StartTime and EndTime!
    /// Drop on a GameObject in your main scene and drag your ChaiAudioClipBank asset into the Bank field.
    /// </summary>
    public class ChaiAudioPlayer : MonoBehaviour
    {
        public static ChaiAudioPlayer Instance { get; private set; }

        [Tooltip("Drag your ChaiAudioClipBank asset here.")]
        public ChaiAudioClipBankSO Bank;

        [Header("Auto-Start Ambience Loops (e.g. BGM + Birds)")]
        public bool AutoPlayAmbience = true;
        public string AmbienceId = "ChaurahaAmbience";
        public bool AutoPlayAmbience2 = true;
        public string Ambience2Id = "BirdsAmbience";

        private readonly Dictionary<string, AudioSource> _activeLoops = new Dictionary<string, AudioSource>(StringComparer.OrdinalIgnoreCase);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            if (AutoPlayAmbience && !string.IsNullOrEmpty(AmbienceId))
                PlayLoop(AmbienceId);
            if (AutoPlayAmbience2 && !string.IsNullOrEmpty(Ambience2Id))
                PlayLoop(Ambience2Id);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Plays a trimmed one-shot clip by Id at an optional world position.</summary>
        public static bool Play(string id, Vector3? worldPos = null, float volumeScale = 1f)
        {
            if (Instance == null || Instance.Bank == null) return false;
            TrimmedAudioEntry entry = Instance.Bank.Find(id);
            if (entry == null || entry.Clip == null) return false;

            float start = Mathf.Clamp(entry.StartTime, 0f, entry.Clip.length);
            float end = entry.EffectiveEndTime;
            float dur = end - start;
            if (dur <= 0.01f) return false;

            float pitch = UnityEngine.Random.Range(Mathf.Min(entry.PitchMin, entry.PitchMax), Mathf.Max(entry.PitchMin, entry.PitchMax));
            GameObject go = new GameObject($"SFX_{id}");
            go.transform.position = worldPos ?? (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = entry.Clip;
            src.volume = Mathf.Clamp01(entry.Volume * volumeScale);
            src.pitch = Mathf.Max(0.1f, pitch);
            src.spatialBlend = worldPos.HasValue ? 0.65f : 0f;
            src.minDistance = 1.2f;
            src.maxDistance = 16f;
            src.time = start;

            double now = AudioSettings.dspTime + 0.015;
            src.PlayScheduled(now);
            src.SetScheduledEndTime(now + dur / src.pitch);

            Destroy(go, dur / src.pitch + 0.15f);
            return true;
        }

        /// <summary>Starts or reuses a trimmed looping clip (e.g. ChaurahaAmbience, BoilSimmerLoop).</summary>
        public static bool PlayLoop(string id, float volumeScale = 1f)
        {
            if (Instance == null || Instance.Bank == null) return false;
            if (Instance._activeLoops.TryGetValue(id, out var existing) && existing != null)
            {
                if (!existing.isPlaying) existing.Play();
                return true;
            }

            TrimmedAudioEntry entry = Instance.Bank.Find(id);
            if (entry == null || entry.Clip == null) return false;

            GameObject go = new GameObject($"LOOP_{id}");
            go.transform.SetParent(Instance.transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = entry.Clip;
            src.volume = Mathf.Clamp01(entry.Volume * volumeScale);
            src.pitch = 1f;
            src.spatialBlend = 0f;
            src.loop = false; // Manual trimmed segment loop in coroutine
            Instance._activeLoops[id] = src;
            Instance.StartCoroutine(Instance.TrimmedLoopRoutine(id, src, entry));
            return true;
        }

        public static void StopLoop(string id)
        {
            if (Instance == null) return;
            if (Instance._activeLoops.TryGetValue(id, out var src) && src != null)
            {
                src.Stop();
                Destroy(src.gameObject);
            }
            Instance._activeLoops.Remove(id);
        }

        private bool IsLoopActive(string id, AudioSource src)
        {
            return _activeLoops.TryGetValue(id, out var cur) && cur == src;
        }

        private IEnumerator TrimmedLoopRoutine(string id, AudioSource src, TrimmedAudioEntry entry)
        {
            while (src != null && entry != null && entry.Clip != null && IsLoopActive(id, src))
            {
                float start = Mathf.Clamp(entry.StartTime, 0f, entry.Clip.length);
                float end = entry.EffectiveEndTime;
                float dur = Mathf.Max(0.05f, end - start);
                src.time = start;
                src.Play();
                float elapsed = 0f;
                while (elapsed < dur && src != null && IsLoopActive(id, src))
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
        }
    }
}
