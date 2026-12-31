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
        TowerShot,
        ForbiddenResist,
        ForbiddenHit,
        HoldRelease,
        ParrySuccess,
        FeverStart,
        TrueUltimate,
        IceShatter,
        LightningZap,
        TowerSyncLeft,
        TowerSyncRight,
        HeatVent
    }

    /// <summary>
    /// Procedural DSP audio service with:
    /// - 3-layer beat-synced music driven via AudioSettings.dspTime PlayScheduled
    ///   (Layer 1: kick/bass, Layer 2: melody from Chain >= 10, Layer 3: climax in Fever/Boss)
    /// - Zero-leading-silence SFX clips (trimmed sample onset, soft hiss for Miss — no harsh buzzer)
    /// </summary>
    public class ProceduralAudioService : MonoBehaviour
    {
        public bool MusicEnabled { get; set; } = true;
        public bool SfxEnabled { get; set; } = true;

        private readonly Dictionary<SfxKind, AudioClip> _clips = new Dictionary<SfxKind, AudioClip>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private AudioSource _layer1Base;
        private AudioSource _layer2Melody;
        private AudioSource _layer3Climax;
        private bool _layersScheduled;
        private float _targetL2Vol;
        private float _targetL3Vol;
        private int _nextVoice;
        private bool _ready;
        private const int MaxVoices = 8;
        private const int SampleRate = 22050;

        private void Awake()
        {
            EnsureReady();
        }

        public void EnsureReady()
        {
            if (_ready) return;
            _ready = true;

            for (int i = 0; i < MaxVoices; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _voices.Add(src);
            }

            _layer1Base = CreateMusicLayerSource(0.14f);
            _layer2Melody = CreateMusicLayerSource(0f);
            _layer3Climax = CreateMusicLayerSource(0f);

            BuildAllClips();
            _layer1Base.clip = BuildLayer1Loop();
            _layer2Melody.clip = BuildLayer2MelodyLoop();
            _layer3Climax.clip = BuildLayer3ClimaxLoop();

            if (MusicEnabled) ScheduleMusicLayers();
        }

        private AudioSource CreateMusicLayerSource(float initialVol)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = initialVol;
            return src;
        }

        private void ScheduleMusicLayers()
        {
            if (_layer1Base == null || _layer2Melody == null || _layer3Climax == null) return;
            double start = AudioSettings.dspTime + 0.05;
            _layer1Base.PlayScheduled(start);
            _layer2Melody.PlayScheduled(start);
            _layer3Climax.PlayScheduled(start);
            _layersScheduled = true;
        }

        private void Update()
        {
            if (!MusicEnabled || !_layersScheduled) return;
            float lerp = Time.unscaledDeltaTime * 3.5f;
            if (_layer2Melody != null) _layer2Melody.volume = Mathf.Lerp(_layer2Melody.volume, _targetL2Vol, lerp);
            if (_layer3Climax != null) _layer3Climax.volume = Mathf.Lerp(_layer3Climax.volume, _targetL3Vol, lerp);
        }

        public void SetMusicIntensity(int chain, bool fever, bool bossActive)
        {
            _targetL2Vol = (chain >= 10 || fever || bossActive) ? 0.11f : 0f;
            _targetL3Vol = (fever || bossActive) ? 0.10f : 0f;
        }

        public void SetMusic(bool enabled)
        {
            MusicEnabled = enabled;
            if (!_ready) return;
            if (enabled && !_layersScheduled)
            {
                ScheduleMusicLayers();
            }
            else if (!enabled && _layersScheduled)
            {
                if (_layer1Base != null) _layer1Base.Stop();
                if (_layer2Melody != null) _layer2Melody.Stop();
                if (_layer3Climax != null) _layer3Climax.Stop();
                _layersScheduled = false;
            }
        }

        public void Play(SfxKind kind, int chain = 0)
        {
            if (!_ready) EnsureReady();
            if (!SfxEnabled || !_clips.TryGetValue(kind, out var clip) || clip == null) return;
            var src = _voices[_nextVoice % MaxVoices];
            _nextVoice++;
            src.pitch = kind == SfxKind.Great
                ? Mathf.Clamp(1.0f + chain * 0.008f, 1.0f, 1.48f)
                : (kind == SfxKind.TowerSyncRight ? 0.92f : (kind == SfxKind.TowerSyncLeft ? 1.18f : 1.0f));
            src.volume = kind == SfxKind.TowerShot ? 0.18f
                : (kind == SfxKind.Miss ? 0.24f
                : (kind == SfxKind.TowerSyncLeft || kind == SfxKind.TowerSyncRight ? 0.26f : 0.55f));
            src.clip = clip;
            src.Play();
        }

        private void BuildAllClips()
        {
            _clips[SfxKind.Great] = TrimLeadingSilence(MakeChordTone("sfx_great", 0.15f, new[] { 523.25f, 659.25f, 783.99f }, 0.45f));
            _clips[SfxKind.Good] = TrimLeadingSilence(MakeTone("sfx_good", 0.10f, 360f, 440f, 0.30f, false));
            // Soft short air hiss instead of harsh buzzer
            _clips[SfxKind.Miss] = TrimLeadingSilence(MakeNoiseBurst("sfx_miss_hiss", 0.11f, 0.22f, 0.12f));
            _clips[SfxKind.ForbiddenHit] = TrimLeadingSilence(MakeNoiseBurst("sfx_forb_hit", 0.18f, 0.36f, 0.20f));
            _clips[SfxKind.ForbiddenResist] = TrimLeadingSilence(MakeArpeggio("sfx_forb_ok", new[] { 660f, 990f }, 0.055f));
            _clips[SfxKind.HoldRelease] = TrimLeadingSilence(MakeChordTone("sfx_hold_rel", 0.20f, new[] { 392f, 587.3f, 784f }, 0.50f));
            _clips[SfxKind.ParrySuccess] = TrimLeadingSilence(MakeChordTone("sfx_parry", 0.22f, new[] { 784f, 1046.5f, 1318.5f }, 0.55f));
            _clips[SfxKind.FeverStart] = TrimLeadingSilence(MakeArpeggio("sfx_fever", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.06f));
            _clips[SfxKind.TrueUltimate] = TrimLeadingSilence(MakeChordTone("sfx_true_ult", 0.40f, new[] { 261.6f, 392f, 523.25f, 784f }, 0.65f));
            _clips[SfxKind.IceShatter] = TrimLeadingSilence(MakeTone("sfx_ice_shat", 0.16f, 1450f, 620f, 0.40f, true));
            _clips[SfxKind.LightningZap] = TrimLeadingSilence(MakeNoiseBurst("sfx_zap", 0.10f, 0.38f, 0.72f));
            _clips[SfxKind.TowerSyncLeft] = TrimLeadingSilence(MakeTone("sfx_tach", 0.055f, 740f, 420f, 0.30f, false));
            _clips[SfxKind.TowerSyncRight] = TrimLeadingSilence(MakeTone("sfx_bum", 0.095f, 180f, 68f, 0.36f, false));
            _clips[SfxKind.HeatVent] = TrimLeadingSilence(MakeNoiseBurst("sfx_vent", 0.24f, 0.45f, 0.18f));
            _clips[SfxKind.ShieldBreak] = TrimLeadingSilence(MakeTone("sfx_shield", 0.22f, 1200f, 380f, 0.52f, true));
            _clips[SfxKind.Explosion] = TrimLeadingSilence(MakeNoiseBurst("sfx_exp", 0.26f, 0.58f, 0.25f));
            _clips[SfxKind.BossStun] = TrimLeadingSilence(MakeTone("sfx_stun", 0.32f, 300f, 880f, 0.55f, false));
            _clips[SfxKind.WallHit] = TrimLeadingSilence(MakeTone("sfx_wall", 0.11f, 140f, 70f, 0.42f, true));
            _clips[SfxKind.Upgrade] = TrimLeadingSilence(MakeArpeggio("sfx_upg", new[] { 523f, 659f, 784f }, 0.08f));
            _clips[SfxKind.Victory] = TrimLeadingSilence(MakeArpeggio("sfx_win", new[] { 523f, 659f, 784f, 1046f }, 0.13f));
            _clips[SfxKind.Defeat] = TrimLeadingSilence(MakeArpeggio("sfx_lose", new[] { 392f, 330f, 261f }, 0.17f));
            _clips[SfxKind.TowerShot] = TrimLeadingSilence(MakeTone("sfx_tower", 0.045f, 520f, 260f, 0.18f, false));
        }

        private AudioClip TrimLeadingSilence(AudioClip src)
        {
            if (src == null) return null;
            int total = src.samples;
            float[] data = new float[total];
            src.GetData(data, 0);
            int start = 0;
            while (start < total - 1 && Mathf.Abs(data[start]) < 0.008f) start++;
            if (start == 0) return src;
            int len = total - start;
            float[] trimmed = new float[len];
            System.Array.Copy(data, start, trimmed, 0, len);
            var outClip = AudioClip.Create(src.name + "_t", len, 1, SampleRate, false);
            outClip.SetData(trimmed, 0);
            Destroy(src);
            return outClip;
        }

        private AudioClip MakeChordTone(string name, float duration, float[] freqs, float amp)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float inv = 1f / Mathf.Max(1, freqs.Length);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Pow(1f - t, 1.4f);
                float sum = 0f;
                float sec = i / (float)SampleRate;
                for (int k = 0; k < freqs.Length; k++)
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[k] * sec);
                data[i] = sum * inv * env * amp;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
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
                float wave = harsh ? Mathf.Sign(Mathf.Sin(phase)) * 0.45f + Mathf.Sin(phase) * 0.55f : Mathf.Sin(phase);
                data[i] = wave * env * amp;
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeNoiseBurst(string name, float duration, float amp, float lpAlpha = 0.25f)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float env = Mathf.Pow(1f - t, 1.6f);
                float raw = Random.Range(-1f, 1f);
                prev = Mathf.Lerp(prev, raw, lpAlpha);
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
                    float env = Mathf.Pow(1f - t, 0.9f);
                    data[n * noteSamples + i] = Mathf.Sin(2f * Mathf.PI * f * (i / (float)SampleRate)) * env * 0.45f;
                }
            }
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildLayer1Loop()
        {
            float duration = 2.6f; // 4 rhythm cycles (4 * 0.65s)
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
                    float env = Mathf.Clamp01(t * 14f) * Mathf.Exp(-t * 2.5f);
                    float s = Mathf.Sin(2f * Mathf.PI * f * (i / (float)SampleRate)) * 0.58f;
                    float kick = t < 0.09f ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(125f, 44f, t / 0.09f) * (i / (float)SampleRate)) * 0.55f : 0f;
                    data[b * beatSamples + i] = (s * env + kick) * 0.42f;
                }
            }
            var clip = AudioClip.Create("bgm_layer1_base", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildLayer2MelodyLoop()
        {
            float duration = 2.6f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float[] notes = { 523.25f, 659.25f, 587.33f, 783.99f, 659.25f, 880f, 783.99f, 659.25f };
            int step = count / notes.Length;
            for (int n = 0; n < notes.Length; n++)
            {
                float f = notes[n];
                for (int i = 0; i < step; i++)
                {
                    float t = i / (float)step;
                    float env = Mathf.Clamp01(t * 18f) * Mathf.Exp(-t * 3.0f);
                    data[n * step + i] = Mathf.Sin(2f * Mathf.PI * f * (i / (float)SampleRate)) * env * 0.34f;
                }
            }
            var clip = AudioClip.Create("bgm_layer2_melody", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildLayer3ClimaxLoop()
        {
            float duration = 2.6f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float[] arp = { 783.99f, 987.77f, 1046.5f, 1318.5f, 1046.5f, 1174.66f, 1318.5f, 1567.98f,
                            783.99f, 987.77f, 1046.5f, 1318.5f, 1174.66f, 1046.5f, 987.77f, 783.99f };
            int step = count / arp.Length;
            for (int n = 0; n < arp.Length; n++)
            {
                float f = arp[n];
                for (int i = 0; i < step; i++)
                {
                    float t = i / (float)step;
                    float env = Mathf.Exp(-t * 4.5f);
                    float hat = (n % 2 == 1 && t < 0.15f) ? Random.Range(-0.18f, 0.18f) * (1f - t / 0.15f) : 0f;
                    data[n * step + i] = (Mathf.Sin(2f * Mathf.PI * f * (i / (float)SampleRate)) * env * 0.24f) + hat;
                }
            }
            var clip = AudioClip.Create("bgm_layer3_climax", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
