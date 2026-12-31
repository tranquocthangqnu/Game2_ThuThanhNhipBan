using System.Collections.Generic;
using UnityEngine;

namespace Game2.Gameplay
{
    public enum SfxKind
    {
        Great,
        Good,
        Miss,
        ShieldBreak,
        Explosion,
        BossStun,
        WallHit,
        Upgrade,
        Victory,
        Defeat,
        TowerShot
    }

    public class ProceduralAudioService : MonoBehaviour
    {
        public bool MusicEnabled { get; set; } = true;
        public bool SfxEnabled { get; set; } = true;

        private readonly Dictionary<SfxKind, AudioClip> _clips = new Dictionary<SfxKind, AudioClip>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private AudioSource _musicSource;
        private int _nextVoice;
        private const int MaxVoices = 6;
        private const int SampleRate = 22050;

        private void Awake()
        {
            for (int i = 0; i < MaxVoices; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _voices.Add(src);
            }

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.volume = 0.14f;

            BuildAllClips();
            _musicSource.clip = BuildAmbientLoop();
            if (MusicEnabled) _musicSource.Play();
        }

        public void SetMusic(bool enabled)
        {
            MusicEnabled = enabled;
            if (_musicSource == null) return;
            if (enabled && !_musicSource.isPlaying) _musicSource.Play();
            else if (!enabled && _musicSource.isPlaying) _musicSource.Stop();
        }

        public void Play(SfxKind kind, int chain = 0)
        {
            if (!SfxEnabled || !_clips.TryGetValue(kind, out var clip) || clip == null) return;
            var src = _voices[_nextVoice % MaxVoices];
            _nextVoice++;
            src.pitch = kind == SfxKind.Great ? Mathf.Clamp(1.0f + chain * 0.012f, 1.0f, 1.55f) : 1.0f;
            src.volume = kind == SfxKind.TowerShot ? 0.22f : 0.6f;
            src.clip = clip;
            src.Play();
        }

        private void BuildAllClips()
        {
            _clips[SfxKind.Great] = MakeTone("sfx_great", 0.14f, 660f, 1040f, 0.5f, false);
            _clips[SfxKind.Good] = MakeTone("sfx_good", 0.11f, 440f, 560f, 0.35f, false);
            _clips[SfxKind.Miss] = MakeTone("sfx_miss", 0.16f, 200f, 110f, 0.35f, true);
            _clips[SfxKind.ShieldBreak] = MakeTone("sfx_shield", 0.24f, 1200f, 380f, 0.55f, true);
            _clips[SfxKind.Explosion] = MakeNoiseBurst("sfx_exp", 0.28f, 0.65f);
            _clips[SfxKind.BossStun] = MakeTone("sfx_stun", 0.35f, 300f, 880f, 0.6f, false);
            _clips[SfxKind.WallHit] = MakeTone("sfx_wall", 0.12f, 140f, 70f, 0.45f, true);
            _clips[SfxKind.Upgrade] = MakeArpeggio("sfx_upg", new[] { 523f, 659f, 784f }, 0.09f);
            _clips[SfxKind.Victory] = MakeArpeggio("sfx_win", new[] { 523f, 659f, 784f, 1046f }, 0.14f);
            _clips[SfxKind.Defeat] = MakeArpeggio("sfx_lose", new[] { 392f, 330f, 261f }, 0.18f);
            _clips[SfxKind.TowerShot] = MakeTone("sfx_tower", 0.05f, 520f, 260f, 0.2f, false);
        }

        private AudioClip MakeTone(string name, float duration, float f0, float f1, float amp, bool harsh)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = (1f - t) * (1f - t);
                float freq = Mathf.Lerp(f0, f1, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float wave = harsh ? Mathf.Sign(Mathf.Sin(phase)) * 0.5f + Mathf.Sin(phase) * 0.5f : Mathf.Sin(phase);
                data[i] = wave * env * amp;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeNoiseBurst(string name, float duration, float amp)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Pow(1f - t, 1.8f);
                float raw = Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, raw, 0.25f);
                data[i] = prev * env * amp;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeArpeggio(string name, float[] freqs, float noteLen)
        {
            int noteSamples = Mathf.CeilToInt(SampleRate * noteLen);
            int total = noteSamples * freqs.Length;
            float[] data = new float[total];
            for (int n = 0; n < freqs.Length; n++)
            {
                float f = freqs[n];
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = i / (float)noteSamples;
                    float env = Mathf.Sin(t * Mathf.PI);
                    data[n * noteSamples + i] = Mathf.Sin(2f * Mathf.PI * f * (i / (float)SampleRate)) * env * 0.45f;
                }
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildAmbientLoop()
        {
            float duration = 2.6f; // matches 4 rhythm cycles (4 * 0.65s)
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float[] bass = { 130.81f, 164.81f, 196.00f, 146.83f };
            int beatSamples = count / 4;
            for (int b = 0; b < 4; b++)
            {
                float f = bass[b];
                for (int i = 0; i < beatSamples; i++)
                {
                    float t = i / (float)beatSamples;
                    float env = Mathf.Clamp01(t * 10f) * Mathf.Exp(-t * 2.5f);
                    float s = Mathf.Sin(2f * Mathf.PI * f * (i / (float)SampleRate)) * 0.6f;
                    float kick = t < 0.08f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 45f, t / 0.08f) * (i / (float)SampleRate)) * 0.5f : 0f;
                    data[b * beatSamples + i] = (s * env + kick) * 0.4f;
                }
            }
            var clip = AudioClip.Create("bgm_rhythm_loop", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
