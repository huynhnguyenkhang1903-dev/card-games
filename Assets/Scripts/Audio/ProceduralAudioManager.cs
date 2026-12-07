using System.Collections.Generic;
using UnityEngine;

namespace Aurelia.UnityClient
{
    public enum GameSfxKind
    {
        UiClick = 0,
        CardSelect = 1,
        Slash = 2,
        Arrow = 3,
        FireImpact = 4,
        Shield = 5,
        Heal = 6,
        Invade = 7,
        Victory = 8,
        Defeat = 9
    }

    /// <summary>
    /// Bộ tổng hợp âm thanh thủ tục (Procedural Audio Synthesizer):
    /// Tự tạo AudioClip từ sóng sin/tam giác/nhiễu ngay lúc runtime để game luôn có BGM và SFX rõ ràng
    /// mà không phụ thuộc file .wav/.mp3 ngoài.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        public static ProceduralAudioManager Instance { get; private set; }

        private AudioSource bgmSource;
        private AudioSource sfxSource;
        private readonly Dictionary<GameSfxKind, AudioClip> sfxClips = new Dictionary<GameSfxKind, AudioClip>();
        private AudioClip ambientClip;

        public static ProceduralAudioManager EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("ProceduralAudioManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ProceduralAudioManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = 0.22f;
            bgmSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.volume = 0.55f;
            sfxSource.playOnAwake = false;

            BuildAllProceduralClips();
            if (ambientClip != null)
            {
                bgmSource.clip = ambientClip;
                bgmSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (AudioClip clip in sfxClips.Values)
            {
                if (clip != null) Destroy(clip);
            }
            sfxClips.Clear();
            if (ambientClip != null) Destroy(ambientClip);
        }

        public void PlaySfx(GameSfxKind kind)
        {
            if (sfxSource == null) return;
            if (sfxClips.TryGetValue(kind, out AudioClip clip) && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        private void BuildAllProceduralClips()
        {
            const int sr = 22050;
            sfxClips[GameSfxKind.UiClick] = CreateToneClip("SFX_UiClick", sr, 0.06f, t =>
                Mathf.Sin(2f * Mathf.PI * 740f * t) * Mathf.Exp(-t * 45f) * 0.4f);

            sfxClips[GameSfxKind.CardSelect] = CreateToneClip("SFX_CardSelect", sr, 0.11f, t =>
                (Mathf.Sin(2f * Mathf.PI * (520f + t * 900f) * t)) * Mathf.Exp(-t * 25f) * 0.45f);

            sfxClips[GameSfxKind.Slash] = CreateToneClip("SFX_Slash", sr, 0.18f, t =>
            {
                float noise = (Mathf.PerlinNoise(t * 2600f, 0.5f) * 2f - 1f);
                float sweep = Mathf.Sin(2f * Mathf.PI * (650f - t * 2400f) * t);
                return (noise * 0.5f + sweep * 0.5f) * Mathf.Exp(-t * 16f) * 0.65f;
            });

            sfxClips[GameSfxKind.Arrow] = CreateToneClip("SFX_Arrow", sr, 0.16f, t =>
                Mathf.Sin(2f * Mathf.PI * (1200f - t * 4200f) * t) * Mathf.Exp(-t * 18f) * 0.5f);

            sfxClips[GameSfxKind.FireImpact] = CreateToneClip("SFX_FireImpact", sr, 0.30f, t =>
            {
                float rumble = Mathf.Sin(2f * Mathf.PI * (140f - t * 220f) * t);
                float crackle = Mathf.PerlinNoise(t * 1800f, 1.3f) * 2f - 1f;
                return (rumble * 0.65f + crackle * 0.45f) * Mathf.Exp(-t * 9f) * 0.7f;
            });

            sfxClips[GameSfxKind.Shield] = CreateToneClip("SFX_Shield", sr, 0.24f, t =>
            {
                float c1 = Mathf.Sin(2f * Mathf.PI * 440f * t);
                float c2 = Mathf.Sin(2f * Mathf.PI * 660f * t);
                return (c1 + c2) * 0.5f * Mathf.Exp(-t * 10f) * 0.5f;
            });

            sfxClips[GameSfxKind.Heal] = CreateToneClip("SFX_Heal", sr, 0.34f, t =>
            {
                float freq = t < 0.12f ? 523.25f : (t < 0.24f ? 659.25f : 783.99f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 5f) * 0.45f;
            });

            sfxClips[GameSfxKind.Invade] = CreateToneClip("SFX_Invade", sr, 0.26f, t =>
            {
                float rise = Mathf.Sin(2f * Mathf.PI * (260f + t * 1400f) * t);
                float hit = Mathf.Sin(2f * Mathf.PI * 120f * t);
                return (rise * 0.5f + hit * 0.5f) * Mathf.Exp(-t * 8f) * 0.65f;
            });

            sfxClips[GameSfxKind.Victory] = CreateToneClip("SFX_Victory", sr, 0.65f, t =>
            {
                float freq = t < 0.15f ? 523.25f : (t < 0.30f ? 659.25f : (t < 0.45f ? 783.99f : 1046.5f));
                return Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 2.5f) * 0.5f;
            });

            sfxClips[GameSfxKind.Defeat] = CreateToneClip("SFX_Defeat", sr, 0.60f, t =>
            {
                float freq = t < 0.25f ? 293.66f : 220.0f;
                return Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 3f) * 0.5f;
            });

            // Soft 4-second Dark Fantasy harmonic pad (D minor chord loop)
            ambientClip = CreateToneClip("BGM_DarkFantasyPad", sr, 4.0f, t =>
            {
                float env = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                float d2 = Mathf.Sin(2f * Mathf.PI * 73.42f * t);
                float a2 = Mathf.Sin(2f * Mathf.PI * 110.0f * t);
                float f3 = Mathf.Sin(2f * Mathf.PI * 174.61f * t);
                return (d2 * 0.45f + a2 * 0.35f + f3 * 0.20f) * (0.35f + 0.65f * env) * 0.22f;
            });
        }

        private static AudioClip CreateToneClip(string name, int sampleRate, float durationSeconds, System.Func<float, float> sampleFunc)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSeconds));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                data[i] = Mathf.Clamp(sampleFunc(t), -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
