using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SatisfyRings.Core
{
    /// <summary>
    /// Authentic Meme Cat Audio Engine:
    /// Loads real mastered meme clips for all 11 cat tiers (Beluga ping, Wi-Wi-Wi, HUH?!, OIIA OIIA,
    /// McDonald's beep, Happy Happy Happy, Cat Scream, Vine Boom, Sad Meow, Monday Left Me Broken, GigaChad),
    /// Pop Cat mouth pop on drop, Doge BONK on remove, Cartoon Boing on shake, Bass-Boosted Vine Boom explosion,
    /// and Maxwell the Cat Theme background loop with smart BGM ducking.
    /// </summary>
#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        public static void ResetStatic() => Instance = null;

        public bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                if (_muted)
                {
                    if (_memeVoiceSource != null) _memeVoiceSource.Stop();
                    if (_sfxSource != null) _sfxSource.Stop();
                    if (_popSource != null) _popSource.Stop();
                }
            }
        }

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
        private const float BaseAmbientVol = 0.12f;
        private const float BaseNoteHz = 261.63f;

        private AudioSource _sfxSource;
        private AudioSource _popSource;
        private AudioSource _memeVoiceSource;
        private AudioSource _ambientSource;

        private bool _muted;
        private bool _musicEnabled = true;
        private int _currentMemeTier = -1;
        private float _memeStartedAt;
        private float _duckUntilTime;

        private AudioClip[] _memeTierClips;
        private AudioClip _dropPopClip;
        private AudioClip _bonkClip;
        private AudioClip _boingClip;
        private AudioClip _failClip;
        private AudioClip _victoryClip;
        private AudioClip _explosionClip;
        private readonly Dictionary<int, AudioClip> _noteCache = new();

        private static readonly int[] ScaleOffsets =
        {
            0, 2, 4, 7, 9,
            12, 14, 16, 19, 21,
            24, 26, 28, 31, 33
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _popSource = gameObject.AddComponent<AudioSource>();
            _popSource.playOnAwake = false;
            _popSource.spatialBlend = 0f;

            _memeVoiceSource = gameObject.AddComponent<AudioSource>();
            _memeVoiceSource.playOnAwake = false;
            _memeVoiceSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.volume = BaseAmbientVol;
            _ambientSource.spatialBlend = 0f;

            PrewarmClips();

            var bgm = Resources.Load<AudioClip>("Audio/Memes/bgm_maxwell");
            _ambientSource.clip = bgm != null ? bgm : CreateCozyAmbientLoop();
            _ambientSource.mute = !_musicEnabled;
            if (_musicEnabled) _ambientSource.Play();
        }

        private void Update()
        {
            if (_ambientSource == null) return;
            float targetVol = Time.unscaledTime < _duckUntilTime ? 0.032f : BaseAmbientVol;
            _ambientSource.volume = Mathf.MoveTowards(_ambientSource.volume, targetVol, Time.unscaledDeltaTime * 0.35f);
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
                _noteCache[i] = CreateSoftNoteClip($"Note_{i}", freq, 0.30f);
            }

            _memeTierClips = new AudioClip[11];
            for (int t = 0; t < _memeTierClips.Length; t++)
                _memeTierClips[t] = Resources.Load<AudioClip>($"Audio/Memes/tier_{t}");

            _dropPopClip = Resources.Load<AudioClip>("Audio/Memes/sfx_pop") ?? CreateDropClip();
            _bonkClip = Resources.Load<AudioClip>("Audio/Memes/sfx_bonk") ?? _dropPopClip;
            _boingClip = Resources.Load<AudioClip>("Audio/Memes/sfx_boing") ?? _dropPopClip;
            _failClip = Resources.Load<AudioClip>("Audio/Memes/sfx_fail") ?? CreateFailClip();
            _victoryClip = Resources.Load<AudioClip>("Audio/Memes/sfx_victory");
            _explosionClip = Resources.Load<AudioClip>("Audio/Memes/sfx_explosion") ?? CreateExplosionClip();
        }

        /// <summary>Pop Cat mouth pop when a meme cat ball is dropped.</summary>
        public void PlayBounce(float intensity = 0.8f)
        {
            if (Muted || _popSource == null || _dropPopClip == null) return;
            _popSource.pitch = Random.Range(0.94f, 1.08f);
            _popSource.PlayOneShot(_dropPopClip, Mathf.Clamp(intensity, 0.35f, 1f) * 0.82f);
        }

        /// <summary>Plays the authentic viral meme sound of the merged cat tier (0..10).</summary>
        public void PlayCatMeme(int tier, int combo = 1)
        {
            if (Muted || _memeVoiceSource == null) return;

            int idx = Mathf.Clamp(tier, 0, _memeTierClips != null ? _memeTierClips.Length - 1 : 0);
            AudioClip clip = _memeTierClips != null ? _memeTierClips[idx] : null;
            if (clip == null)
            {
                PlayMergeChime(tier + combo);
                return;
            }

            float now = Time.unscaledTime;
            // In fast chain reactions, let higher tiers or fresh beats cleanly replace an ongoing lower-tier meme voice
            if (_memeVoiceSource.isPlaying && idx < _currentMemeTier && (now - _memeStartedAt) < 0.45f)
            {
                PlayComboSparkle(combo);
                return;
            }

            _memeVoiceSource.Stop();
            _memeVoiceSource.pitch = combo >= 3 && idx <= 4 ? 1.04f : 1.00f;
            _memeVoiceSource.clip = clip;
            _memeVoiceSource.volume = idx >= 7 ? 0.92f : 0.84f;
            _memeVoiceSource.Play();

            _currentMemeTier = idx;
            _memeStartedAt = now;

            if (idx >= 5)
                _duckUntilTime = Mathf.Max(_duckUntilTime, now + Mathf.Min(2.4f, clip.length));

            if (combo >= 2)
                PlayComboSparkle(combo);
        }

        private void PlayComboSparkle(int combo)
        {
            if (Muted || _sfxSource == null) return;
            int noteIdx = Mathf.Clamp(4 + combo * 2, 0, ScaleOffsets.Length - 1);
            if (_noteCache.TryGetValue(noteIdx, out var chime))
                _sfxSource.PlayOneShot(chime, 0.24f);
        }

        /// <summary>Doge BONK meme sound when removing a cat with УБРАТЬ / REMOVE.</summary>
        public void PlayRemoveBonk()
        {
            if (Muted || _sfxSource == null || _bonkClip == null) return;
            _sfxSource.PlayOneShot(_bonkClip, 0.88f);
        }

        /// <summary>Cartoon Boing meme sound when shaking the arena with ВЗБУЧКА / SHAKE.</summary>
        public void PlayShakeBoing()
        {
            if (Muted || _sfxSource == null || _boingClip == null) return;
            _sfxSource.PlayOneShot(_boingClip, 0.86f);
        }

        public void PlayMergeChime(int step)
        {
            PlayCatMeme(Mathf.Clamp(step, 0, 10), 1);
        }

        public void PlayAnimalChime()
        {
            if (Muted || _popSource == null || _dropPopClip == null) return;
            _popSource.pitch = 1.05f;
            _popSource.PlayOneShot(_dropPopClip, 0.72f);
        }

        /// <summary>Sad Meow Song ("Meow, meow, meow, meow...") on Game Over.</summary>
        public void PlayFail()
        {
            if (Muted || _memeVoiceSource == null || _failClip == null) return;
            _memeVoiceSource.Stop();
            _memeVoiceSource.pitch = 1f;
            _memeVoiceSource.clip = _failClip;
            _memeVoiceSource.volume = 0.86f;
            _memeVoiceSource.Play();
            _currentMemeTier = 10;
            _memeStartedAt = Time.unscaledTime;
            _duckUntilTime = Time.unscaledTime + Mathf.Min(3.1f, _failClip.length);
        }

        /// <summary>Bass-boosted Vine Boom explosion on slow-mo Game Over blast.</summary>
        public void PlayExplosion()
        {
            if (Muted || _sfxSource == null || _explosionClip == null) return;
            _sfxSource.PlayOneShot(_explosionClip, 0.95f);
            _duckUntilTime = Time.unscaledTime + 1.5f;
        }

        /// <summary>Happy Happy Happy Cat victory jingle on Level Complete or Supernova!</summary>
        public void PlayVictory()
        {
            if (Muted) return;
            if (_victoryClip != null && _memeVoiceSource != null)
            {
                _memeVoiceSource.Stop();
                _memeVoiceSource.pitch = 1f;
                _memeVoiceSource.clip = _victoryClip;
                _memeVoiceSource.volume = 0.88f;
                _memeVoiceSource.Play();
                _currentMemeTier = 10;
                _memeStartedAt = Time.unscaledTime;
                _duckUntilTime = Time.unscaledTime + Mathf.Min(2.5f, _victoryClip.length);
                return;
            }
            StartCoroutine(PlayVictoryArpeggio());
        }

        private IEnumerator PlayVictoryArpeggio()
        {
            int[] arp = { 5, 7, 9, 10 };
            foreach (int idx in arp)
            {
                if (!Muted && _noteCache.TryGetValue(idx, out var clip))
                    _sfxSource.PlayOneShot(clip, 0.44f);
                yield return new WaitForSecondsRealtime(0.09f);
            }
        }

        private static AudioClip CreateSoftNoteClip(string clipName, float frequency, float duration)
        {
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float twoPi = 2f * Mathf.PI;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 7.0f) * Mathf.Clamp01((duration - t) / 0.05f);
                float sample = Mathf.Sin(twoPi * frequency * t) * 0.72f + Mathf.Sin(twoPi * frequency * 2f * t) * 0.16f;
                data[i] = sample * env * 0.55f;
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
                phase += twoPi * Mathf.Lerp(260f, 520f, t / duration) / SampleRate;
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 24f);
                data[i] = Mathf.Sin(phase) * env * 0.65f;
            }
            var clip = AudioClip.Create("DropPopFallback", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFailClip()
        {
            const float duration = 0.55f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float[] freqs = { 329.63f, 261.63f };
            float twoPi = 2f * Mathf.PI;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                int idx = t < duration * 0.5f ? 0 : 1;
                float localT = idx == 0 ? t : t - duration * 0.5f;
                float env = Mathf.Clamp01(localT / 0.015f) * Mathf.Exp(-localT * 5.5f);
                data[i] = Mathf.Sin(twoPi * freqs[idx] * t) * env * 0.50f;
            }
            var clip = AudioClip.Create("FailFallback", length, 1, SampleRate, false);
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
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                phase += twoPi * Mathf.Lerp(140f, 32f, Mathf.Pow(t / duration, 0.42f)) / SampleRate;
                data[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 4.8f) * 0.85f;
            }
            var clip = AudioClip.Create("ExplosionFallback", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateCozyAmbientLoop()
        {
            const float duration = 6.4f;
            int length = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[length];
            float twoPi = 2f * Mathf.PI;
            float[] melody = { 523.25f, 659.25f, 783.99f, 659.25f, 440.00f, 523.25f, 659.25f, 523.25f };
            float noteStep = duration / melody.Length;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                int n = Mathf.Min(melody.Length - 1, Mathf.FloorToInt(t / noteStep));
                float local = t - n * noteStep;
                data[i] = Mathf.Sin(twoPi * melody[n] * local) * Mathf.Exp(-local * 3.5f) * 0.12f;
            }
            var clip = AudioClip.Create("AmbientFallback", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
