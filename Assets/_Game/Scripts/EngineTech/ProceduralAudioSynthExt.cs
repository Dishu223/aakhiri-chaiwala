using UnityEngine;
using ChaiThela.Audio;

namespace ChaiThela.EngineTech
{
    /// <summary>
    /// Procedural Audio Synthesis extension for ProceduralAudioBank:
    /// Pre-bakes zero-asset 44.1 kHz synthesized foley clips in Awake():
    /// - Karplus-Strong clay Kulhad / glass ceramic ring
    /// - Band-limited FM kettle steam whistle
    /// - Envelope-shaped granular spice/sugar scoop crunch
    /// - Filtered pink-noise LPG gas hiss loop
    /// </summary>
    public class ProceduralAudioSynthExt : MonoBehaviour
    {
        public static ProceduralAudioSynthExt Instance { get; private set; }

        private AudioSource _oneShot;
        private AudioSource _hissLoop;
        private AudioClip _kulhadRingClip;
        private AudioClip _kettleWhistleClip;
        private AudioClip _granularScoopClip;
        private AudioClip _gasHissClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureAttached()
        {
            if (Instance != null) return;
            var existing = FindFirstObjectByType<ProceduralAudioSynthExt>();
            if (existing != null) { Instance = existing; return; }
            GameObject host = ProceduralAudioBank.Instance != null
                ? ProceduralAudioBank.Instance.gameObject
                : new GameObject("[ProceduralAudioSynthExt]");
            if (host.transform.parent == null) DontDestroyOnLoad(host);
            Instance = host.AddComponent<ProceduralAudioSynthExt>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            _oneShot = gameObject.AddComponent<AudioSource>();
            _oneShot.playOnAwake = false;
            _oneShot.spatialBlend = 0f;

            _hissLoop = gameObject.AddComponent<AudioSource>();
            _hissLoop.playOnAwake = false;
            _hissLoop.loop = true;
            _hissLoop.volume = 0f;

            _kulhadRingClip = BuildKarplusKulhadRing(44100, 0.35f, 920f);
            _kettleWhistleClip = BuildKettleWhistle(44100, 0.9f, 2150f);
            _granularScoopClip = BuildGranularScoop(44100, 0.28f);
            _gasHissClip = BuildPinkNoiseHiss(44100, 1.5f);
            _hissLoop.clip = _gasHissClip;
        }

        public void PlayKulhadRing(float fillRatio01)
        {
            if (_oneShot == null || _kulhadRingClip == null) return;
            _oneShot.pitch = Mathf.Lerp(1.18f, 0.82f, Mathf.Clamp01(fillRatio01));
            _oneShot.PlayOneShot(_kulhadRingClip, 0.42f);
        }

        public void PlayKettleWhistle(float pressure01)
        {
            if (_oneShot == null || _kettleWhistleClip == null) return;
            _oneShot.pitch = Mathf.Lerp(0.88f, 1.24f, Mathf.Clamp01(pressure01));
            _oneShot.PlayOneShot(_kettleWhistleClip, Mathf.Lerp(0.15f, 0.48f, Mathf.Clamp01(pressure01)));
        }

        public void PlayGranularScoop(float grit01 = 0.6f)
        {
            if (_oneShot == null || _granularScoopClip == null) return;
            _oneShot.pitch = Mathf.Lerp(0.85f, 1.25f, Mathf.Clamp01(grit01));
            _oneShot.PlayOneShot(_granularScoopClip, 0.38f);
        }

        public void SetGasHiss(bool active, float intensity01 = 0.5f)
        {
            if (_hissLoop == null) return;
            if (active)
            {
                if (!_hissLoop.isPlaying) _hissLoop.Play();
                _hissLoop.volume = Mathf.Clamp01(intensity01) * 0.28f;
            }
            else if (_hissLoop.isPlaying)
            {
                _hissLoop.Stop();
                _hissLoop.volume = 0f;
            }
        }

        private static AudioClip BuildKarplusKulhadRing(int sr, float dur, float freq)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
            int delay = Mathf.Max(8, Mathf.RoundToInt(sr / freq));
            float[] buf = new float[delay];
            var rng = new System.Random(42);
            for (int i = 0; i < delay; i++) buf[i] = (float)(rng.NextDouble() * 2.0 - 1.0);

            float[] data = new float[len];
            int idx = 0;
            for (int i = 0; i < len; i++)
            {
                int next = (idx + 1) % delay;
                float sample = 0.5f * (buf[idx] + buf[next]) * 0.992f;
                buf[idx] = sample;
                float env = Mathf.Exp(-i / (sr * 0.09f));
                data[i] = sample * env;
                idx = next;
            }
            var clip = AudioClip.Create("Synth_KulhadRing", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildKettleWhistle(int sr, float dur, float baseFreq)
        {
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(108);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                float vib = Mathf.Sin(2f * Mathf.PI * 6.5f * t) * 28f;
                float tone = Mathf.Sin(2f * Mathf.PI * (baseFreq + vib) * t);
                float breath = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.14f;
                data[i] = (tone * 0.55f + breath) * env * 0.5f;
            }
            var clip = AudioClip.Create("Synth_KettleWhistle", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildGranularScoop(int sr, float dur)
        {
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(777);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(t * Mathf.PI);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = white - prev * 0.65f;
                prev = white;
                float grainGate = (rng.NextDouble() > 0.35) ? 1f : 0.25f;
                data[i] = hp * env * grainGate * 0.45f;
            }
            var clip = AudioClip.Create("Synth_GranularScoop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildPinkNoiseHiss(int sr, float dur)
        {
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(999);
            float b0 = 0f, b1 = 0f, b2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                b0 = 0.997f * b0 + w * 0.029f;
                b1 = 0.985f * b1 + w * 0.032f;
                b2 = 0.950f * b2 + w * 0.048f;
                data[i] = Mathf.Clamp((b0 + b1 + b2 + w * 0.18f) * 0.35f, -1f, 1f);
            }
            var clip = AudioClip.Create("Synth_GasHiss", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
