using System;
using UnityEngine;

namespace ChaiThela.Audio
{
    /// <summary>
    /// Lightweight procedural foley bank so the prototype sounds tactile and alive immediately
    /// (gas click, simmering boil, pour, spoon clink, brass bell, cash chime, broom sweep, water spray, horn).
    /// Later replaced or layered with baked Gemini voice lines and recorded audio.
    /// </summary>
    public class ProceduralAudioBank : MonoBehaviour
    {
        public static ProceduralAudioBank Instance { get; private set; }

        private const int SfxPoolSize = 6;
        private AudioSource[] _sfxPool;
        private int _sfxPoolIdx;
        private AudioSource _boilLoop;
        private AudioSource _ambienceLoop;

        private AudioClip _clickClip;
        private AudioClip _clinkClip;
        private AudioClip _pourClip;
        private AudioClip _bellClip;
        private AudioClip _coinClip;
        private AudioClip _perfectClip;
        private AudioClip _badClip;
        private AudioClip _sweepClip;
        private AudioClip _sprayClip;
        private AudioClip _hornClip;
        private AudioClip _boilClip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.volume = 0.65f;
                _sfxPool[i] = src;
            }

            _boilLoop = gameObject.AddComponent<AudioSource>();
            _boilLoop.loop = true;
            _boilLoop.playOnAwake = false;
            _boilLoop.volume = 0f;

            _ambienceLoop = gameObject.AddComponent<AudioSource>();
            _ambienceLoop.loop = true;
            _ambienceLoop.playOnAwake = false;
            _ambienceLoop.volume = 0.06f;

            BuildClips();

            _boilLoop.clip = _boilClip;
            _ambienceLoop.clip = BuildStreetHum();
            _ambienceLoop.Play();
        }

        private void BuildClips()
        {
            _clickClip = MakeBurst("Click", 0.07f, 850f, 180f, 0.5f, 0.25f);
            _clinkClip = MakeTone("Clink", 0.22f, 2240f, 1800f, 12f, 0.35f);
            _pourClip = MakeFilteredNoise("Pour", 0.45f, 0.4f, 0.22f);
            _bellClip = MakeBell("Bell", 0.85f, 1080f, 2.8f, 0.42f);
            _coinClip = MakeDoubleTone("Coin", 0.34f, 1480f, 2090f, 0.35f);
            _perfectClip = MakeChord("Perfect", 0.65f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.30f);
            _badClip = MakeTone("Bad", 0.35f, 210f, 150f, 6f, 0.35f);
            _sweepClip = MakeFilteredNoise("Sweep", 0.28f, 0.15f, 0.30f);
            _sprayClip = MakeFilteredNoise("Spray", 0.30f, 0.85f, 0.22f);
            _hornClip = MakeDoubleTone("Horn", 0.42f, 440f, 554f, 0.26f);
            _boilClip = MakeBoilLoop(2.0f);
        }

        public void PlayClick() => Play(_clickClip, 0.9f, 1.0f);
        public void PlayClink() => Play(_clinkClip, 0.85f, UnityEngine.Random.Range(0.94f, 1.08f));
        public void PlayPour() => Play(_pourClip, 0.75f, UnityEngine.Random.Range(0.95f, 1.06f));
        public void PlayBell() => Play(_bellClip, 0.8f, 1.0f);
        public void PlayCoin() => Play(_coinClip, 0.8f, 1.0f);
        public void PlayPerfect() => Play(_perfectClip, 0.9f, 1.0f);
        public void PlayBad() => Play(_badClip, 0.7f, 1.0f);
        public void PlaySweep() => Play(_sweepClip, 0.65f, UnityEngine.Random.Range(0.9f, 1.12f));
        public void PlaySpray() => Play(_sprayClip, 0.5f, UnityEngine.Random.Range(0.92f, 1.08f));
        public void PlayHorn() => Play(_hornClip, 0.6f, UnityEngine.Random.Range(0.94f, 1.05f));
        public void PlayPop() => Play(_clickClip, 0.65f, UnityEngine.Random.Range(1.25f, 1.55f));
        public void PlayCrunch() => Play(_sweepClip, 0.72f, UnityEngine.Random.Range(1.35f, 1.65f));
        public void PlaySlapHit() => Play(_badClip, 0.9f, UnityEngine.Random.Range(1.6f, 2.0f));
        public void PlayCashCascade()
        {
            Play(_coinClip, 0.85f, 1.0f);
            Play(_bellClip, 0.45f, 1.45f);
        }
        private static readonly int[] PentatonicSemitones = { 0, 2, 4, 7, 9, 12, 14, 16 };

        public void PlaySnapPlace(bool snappedToSlot)
        {
            if (snappedToSlot)
            {
                Play(_clinkClip, 0.62f, 1.18f);
                Play(_clickClip, 0.50f, 1.32f);
            }
            else
            {
                Play(_clickClip, 0.85f, 0.96f);
            }
        }

        public void PlayComboChime(int comboCount)
        {
            int idx = Mathf.Clamp(comboCount - 1, 0, PentatonicSemitones.Length - 1);
            float pitch = Mathf.Pow(2f, PentatonicSemitones[idx] / 12f);
            Play(_coinClip, 0.72f, pitch);
            if (comboCount >= 3)
                Play(_bellClip, Mathf.Min(0.65f, 0.28f + comboCount * 0.06f), pitch * 0.75f);
            if (comboCount >= 5)
                Play(_perfectClip, 0.38f, Mathf.Clamp(0.95f + (comboCount - 5) * 0.04f, 0.95f, 1.25f));
        }

        public void PlayRotateTick() => Play(_clickClip, 0.28f, 1.4f);

        public void SetBoiling(bool active, float intensity)
        {
            if (_boilLoop == null) return;
            if (active && !_boilLoop.isPlaying) _boilLoop.Play();
            float target = active ? Mathf.Clamp01(intensity) * 0.24f : 0f;
            _boilLoop.volume = Mathf.MoveTowards(_boilLoop.volume, target, Time.deltaTime * 1.4f);
            if (!active && _boilLoop.volume <= 0.005f && _boilLoop.isPlaying) _boilLoop.Stop();
        }

        private void Play(AudioClip clip, float vol, float pitch)
        {
            if (clip == null || _sfxPool == null) return;
            var src = _sfxPool[_sfxPoolIdx];
            _sfxPoolIdx = (_sfxPoolIdx + 1) % SfxPoolSize;
            src.pitch = pitch;
            src.PlayOneShot(clip, vol);
        }

        private AudioClip MakeTone(string name, float dur, float f0, float f1, float decay, float amp)
        {
            int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / sr;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t * decay) * amp;
            }
            return CreateClip(name, data, sr);
        }

        private AudioClip MakeBurst(string name, float dur, float f0, float f1, float noiseMix, float amp)
        {
            int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                phase += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / sr;
                float noise = UnityEngine.Random.Range(-1f, 1f);
                data[i] = (Mathf.Sin(phase) * (1f - noiseMix) + noise * noiseMix) * Mathf.Exp(-t * 18f) * amp;
            }
            return CreateClip(name, data, sr);
        }

        private AudioClip MakeBell(string name, float dur, float freq, float decay, float amp)
        {
            int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * decay);
                float v = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f
                        + Mathf.Sin(2f * Mathf.PI * freq * 2.71f * t) * 0.25f
                        + Mathf.Sin(2f * Mathf.PI * freq * 4.13f * t) * 0.15f;
                data[i] = v * env * amp;
            }
            return CreateClip(name, data, sr);
        }

        private AudioClip MakeDoubleTone(string name, float dur, float fA, float fB, float amp)
        {
            int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / dur / sr;
                float sec = (float)i / sr;
                float freq = sec < dur * 0.42f ? fA : fB;
                float local = sec < dur * 0.42f ? sec : sec - dur * 0.42f;
                float env = Mathf.Exp(-local * 9f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * freq * sec) + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * sec)) * env * amp;
            }
            return CreateClip(name, data, sr);
        }

        private AudioClip MakeChord(string name, float dur, float[] freqs, float amp)
        {
            int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / sr;
                float env = Mathf.Exp(-sec * 4.5f) * Mathf.Clamp01(sec * 80f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * sec);
                data[i] = (sum / freqs.Length) * env * amp;
            }
            return CreateClip(name, data, sr);
        }

        private AudioClip MakeFilteredNoise(string name, float dur, float smooth, float amp)
        {
            int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float env = Mathf.Sin(t * Mathf.PI);
                float white = UnityEngine.Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, white, smooth);
                data[i] = prev * env * amp;
            }
            return CreateClip(name, data, sr);
        }

        private AudioClip MakeBoilLoop(float dur)
        {
            int sr = 44100;
            int n = Mathf.CeilToInt(sr * dur);
            float[] data = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float sec = (float)i / sr;
                float bubble = Mathf.Max(0f, Mathf.Sin(sec * 18f) * Mathf.Sin(sec * 31f));
                float white = UnityEngine.Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, white, 0.22f);
                data[i] = prev * (0.25f + bubble * 0.75f) * 0.3f;
            }
            return CreateClip("BoilLoop", data, sr);
        }

        private AudioClip BuildStreetHum()
        {
            int sr = 22050;
            int n = sr * 4;
            float[] data = new float[n];
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = UnityEngine.Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, white, 0.03f);
                data[i] = prev * 0.2f;
            }
            return CreateClip("StreetHum", data, sr);
        }

        private AudioClip CreateClip(string name, float[] samples, int sr)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
