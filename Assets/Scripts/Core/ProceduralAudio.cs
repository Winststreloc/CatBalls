using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SatisfyRings.Core
{
    /// <summary>
    /// Soft, cozy procedural soundscape:
    /// Warm wooden drop thump, gentle music-box chimes, mellow fail phrase and a calm lullaby.
    /// </summary>
#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        public static void ResetStatic() => Instance = null;

        public bool Muted { get; set; }
        public bool MusicEnabled
        {
            get => _musicEnabled;
            set
            {
                _musicEnabled = value;
                if (_ambientSource != null)
                {
                    _ambientSource.mute = !_musicEnabled;
                    if (_musicEnabled && !_ambientSource.isPlaying)
                        _ambientSource.Play();
                }
            }
        }

        private const int SampleRate = 44100;
        private const float BaseNoteHz = 261.63f; // Warm C4
        private AudioSource _source;
        private AudioSource _ambientSource;
        private bool _musicEnabled = true;
        private readonly Dictionary<int, AudioClip> _noteCache = new();
        private AudioClip _dropClip;
        private AudioClip _failClip;
        private AudioClip _explosionClip;

        private static readonly int[] ScaleOffsets =
        {
            0, 2, 4, 7, 9,          // C major pentatonic: C D E G A
            12, 14, 16, 19, 21,     // C5 D5 E5 G5 A5
            24, 26, 28, 31, 33      // C6 D6 E6 G6 A6
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.volume = 0.11f;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.clip = CreateCozyAmbientLoop();
            _ambientSource.mute = !_musicEnabled;
            if (_musicEnabled) _ambientSource.Play();

            PrewarmClips();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void PrewarmClips()
        {
            for (int i = 0; i < ScaleOffsets.Length; i++)
            {
                float freq = BaseNoteHz * Mathf.Pow(2f, ScaleOffsets[i] / 12f);
                _noteCache[i] = CreateSoftNoteClip($"Note_{i}", freq, 0.42f);
            }

            _dropClip = CreateDropClip();
            _failClip = CreateFailClip();
            _explosionClip = CreateExplosionClip();
        }

        /// <summary>Soft wooden thump when an animal is dropped.</summary>
        public void PlayBounce(float intensity = 0.7f)
        {
            if (Muted || _source == null || _dropClip == null) return;
            _source.PlayOneShot(_dropClip, Mathf.Clamp(intensity, 0.2f, 1f) * 0.42f);
        }

        /// <summary>Two-note happy music-box chime; pitch rises with tier/combo.</summary>
        public void PlayMergeChime(int step)
        {
            if (Muted || _source == null) return;
            int root = Mathf.Clamp(step / 2 + 3, 0, ScaleOffsets.Length - 3);
            if (_noteCache.TryGetValue(root, out var n1)) _source.PlayOneShot(n1, 0.48f);
            if (_noteCache.TryGetValue(root + 1, out var n2)) _source.PlayOneShot(n2, 0.34f);
            if (step >= 7 && _noteCache.TryGetValue(root + 2, out var n3)) _source.PlayOneShot(n3, 0.22f);
        }

        public void PlayAnimalChime()
        {
            if (Muted || _source == null) return;
            if (_noteCache.TryGetValue(8, out var chime)) _source.PlayOneShot(chime, 0.34f);
        }

        public void PlayFail()
        {
            if (Muted || _source == null || _failClip == null) return;
            _source.PlayOneShot(_failClip, 0.46f);
        }

        public void PlayExplosion()
        {
            if (Muted || _source == null || _explosionClip == null) return;
            _source.PlayOneShot(_explosionClip, 0.72f);
        }

        public void PlayVictory()
        {
            if (Muted || _source == null) return;
            StartCoroutine(PlayVictoryArpeggio());
        }

        private IEnumerator PlayVictoryArpeggio()
        {
            int[] arp = { 5, 7, 9, 10 };
            foreach (int idx in arp)
            {
                if (!Muted && _noteCache.TryGetValue(idx, out var clip))
                    _source.PlayOneShot(clip, 0.44f);
                yield return new WaitForSecondsRealtime(0.09f);
            }
            if (!Muted && _noteCache.TryGetValue(12, out var top))
                _source.PlayOneShot(top, 0.34f);
        }

        private static AudioClip CreateSoftNoteClip(string clipName, float frequency, float duration)
        {
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float twoPi = 2f * Mathf.PI;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float attack = Mathf.Clamp01(t / 0.006f);
                float decay = Mathf.Exp(-t * 6.0f);
                float release = Mathf.Clamp01((duration - t) / 0.05f);
                float env = attack * decay * release;
                float sample =
                    Mathf.Sin(twoPi * frequency * t) * 0.68f +
                    Mathf.Sin(twoPi * frequency * 2f * t) * 0.18f * Mathf.Exp(-t * 12f) +
                    Mathf.Sin(twoPi * frequency * 3f * t) * 0.05f * Mathf.Exp(-t * 20f);
                data[i] = sample * env * 0.62f;
            }
            var clip = AudioClip.Create(clipName, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateDropClip()
        {
            const float duration = 0.14f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float phase = 0f;
            float twoPi = 2f * Mathf.PI;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float p = t / duration;
                float freq = Mathf.Lerp(190f, 130f, p);
                phase += twoPi * freq / SampleRate;
                float attack = Mathf.Clamp01(t / 0.004f);
                float env = attack * Mathf.Exp(-t * 22f) * Mathf.Clamp01((duration - t) / 0.02f);
                float sample = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.16f * Mathf.Exp(-t * 30f);
                data[i] = sample * env * 0.65f;
            }
            var clip = AudioClip.Create("DropThud", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFailClip()
        {
            const float duration = 0.55f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float[] freqs = { 329.63f, 261.63f }; // Soft descending G4 -> C4
            float twoPi = 2f * Mathf.PI;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float p = t / duration;
                int idx = p < 0.5f ? 0 : 1;
                float localT = p < 0.5f ? t : t - duration * 0.5f;
                float freq = freqs[idx];
                float attack = Mathf.Clamp01(localT / 0.015f);
                float env = attack * Mathf.Exp(-localT * 5.5f) * Mathf.Clamp01((duration - t) / 0.06f);
                float sample = Mathf.Sin(twoPi * freq * t) * 0.70f
                    + Mathf.Sin(twoPi * freq * 0.5f * t) * 0.24f
                    + Mathf.Sin(twoPi * freq * 2f * t) * 0.08f * Mathf.Exp(-localT * 14f);
                data[i] = sample * env * 0.55f;
            }
            var clip = AudioClip.Create("SoftFail", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateExplosionClip()
        {
            const float duration = 0.85f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float phase = 0f;
            float twoPi = 2f * Mathf.PI;
            uint rng = 0x9E3779B9u;
            float lpNoise = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float p = t / duration;

                // Deep descending boom
                float freq = Mathf.Lerp(145f, 32f, Mathf.Pow(p, 0.42f));
                phase += twoPi * freq / SampleRate;
                float boomEnv = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 4.8f);
                float boom = Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 0.5f) * 0.35f;

                // Deterministic low-pass filtered burst noise
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                float white = ((rng & 0xFFFFu) / 32767.5f) - 1f;
                lpNoise = Mathf.Lerp(lpNoise, white, 0.16f);
                float noiseEnv = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 7.2f);

                float fadeOut = Mathf.Clamp01((duration - t) / 0.08f);
                data[i] = Mathf.Clamp((boom * boomEnv + lpNoise * noiseEnv * 0.65f) * fadeOut, -1f, 1f);
            }

            var clip = AudioClip.Create("GameOverExplosion", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCozyAmbientLoop()
        {
            // Gentle 12.8-second music-box lullaby over a warm pad loop (C major).
            const float duration = 12.8f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float twoPi = 2f * Mathf.PI;

            // Melody in C major pentatonic, one note every 0.8s.
            float[] melody =
            {
                523.25f, 659.25f, 783.99f, 659.25f,
                440.00f, 523.25f, 659.25f, 523.25f,
                349.23f, 440.00f, 523.25f, 440.00f,
                392.00f, 493.88f, 587.33f, 493.88f
            };
            float noteStep = duration / melody.Length;

            // Soft pad chord roots (C, Am, F, G)
            float[] padRoots = { 130.81f, 110.00f, 87.31f, 98.00f };
            float padStep = duration / padRoots.Length;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float sample = 0f;

                // Melody notes
                for (int n = 0; n < melody.Length; n++)
                {
                    float start = n * noteStep;
                    float local = t - start;
                    if (local < 0f || local > 1.4f) continue;
                    float env = Mathf.Clamp01(local / 0.03f) * Mathf.Exp(-local * 3.2f);
                    float freq = melody[n];
                    sample += (Mathf.Sin(twoPi * freq * local) * 0.55f
                        + Mathf.Sin(twoPi * freq * 2f * local) * 0.12f * Mathf.Exp(-local * 6f)) * env * 0.16f;
                }

                // Warm soft pad
                int padIdx = Mathf.Min(padRoots.Length - 1, Mathf.FloorToInt(t / padStep));
                float padT = t - padIdx * padStep;
                float padEnv = Mathf.Clamp01(padT / 0.5f) * Mathf.Clamp01((padStep - padT) / 0.5f);
                float root = padRoots[padIdx];
                sample += (Mathf.Sin(twoPi * root * padT) * 0.45f
                    + Mathf.Sin(twoPi * root * 1.5f * padT) * 0.22f
                    + Mathf.Sin(twoPi * root * 2f * padT) * 0.12f) * padEnv * 0.10f;

                // Fade edges so the loop has no click
                float edgeFade = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((duration - t) / 0.25f);
                data[i] = sample * edgeFade;
            }

            var clip = AudioClip.Create("CozyLullaby", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
