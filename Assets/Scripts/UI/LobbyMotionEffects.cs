using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Hiệu ứng chuyển động môi trường ở Sảnh chờ (MainMenu):
    /// - Hiệu ứng thở (breathing) & nhấp nhô nhẹ cho ảnh tướng đại diện
    /// - Hiệu ứng trôi chậm / parallax cho hình nền sảnh
    /// - Hệ thống đom đóm / bụi sáng ma thuật (Floating Motes) bay bổng
    /// - Hiệu ứng phát sáng nhịp nhàng (Pulsing Glow) cho các biểu tượng / hoa văn
    /// </summary>
    public class LobbyMotionEffects : MonoBehaviour
    {
        [Header("Hero Showcase Animation")]
        public RectTransform HeroShowcaseTransform;
        public float BreathingScaleAmount = 0.025f;
        public float BreathingSpeed = 1.8f;
        public float BobbingAmount = 8.0f;

        [Header("Background Motion")]
        public RectTransform BackgroundTransform;
        public float BackgroundParallaxSpeed = 0.5f;
        public float BackgroundParallaxScale = 0.015f;

        [Header("Floating Light Motes")]
        public RectTransform MotesContainer;
        public int MoteCount = 18;
        public Color MoteColor = new Color(0.35f, 0.85f, 1.0f, 0.65f);

        [Header("Pulsing Glow Accents")]
        public List<Graphic> PulsingGraphics = new List<Graphic>();
        public float PulseMinAlpha = 0.4f;
        public float PulseMaxAlpha = 1.0f;
        public float PulseSpeed = 2.2f;

        private Vector2 heroInitialPos;
        private Vector3 heroInitialScale = Vector3.one;
        private Vector2 bgInitialPos;
        private List<MoteData> activeMotes = new List<MoteData>();
        private Texture2D moteGlowTexture;
        private Sprite moteGlowSprite;

        private class MoteData
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Velocity;
            public float Lifetime;
            public float MaxLifetime;
            public float InitialAlpha;
            public float Phase;
        }

        private void Awake()
        {
            if (HeroShowcaseTransform != null)
            {
                heroInitialPos = HeroShowcaseTransform.anchoredPosition;
                heroInitialScale = HeroShowcaseTransform.localScale;
            }

            if (BackgroundTransform != null)
            {
                bgInitialPos = BackgroundTransform.anchoredPosition;
            }
        }

        private void Start()
        {
            SetupMotes();
        }

        private void Update()
        {
            float time = Time.time;

            // 1. Hero Showcase Breathing & Bobbing
            if (HeroShowcaseTransform != null && HeroShowcaseTransform.gameObject.activeInHierarchy)
            {
                float breathe = Mathf.Sin(time * BreathingSpeed) * BreathingScaleAmount;
                HeroShowcaseTransform.localScale = new Vector3(
                    heroInitialScale.x * (1f + breathe * 0.7f),
                    heroInitialScale.y * (1f + breathe),
                    1f);

                float bob = Mathf.Sin(time * BreathingSpeed * 0.85f) * BobbingAmount;
                HeroShowcaseTransform.anchoredPosition = new Vector2(heroInitialPos.x, heroInitialPos.y + bob);
            }

            // 2. Background Subtle Drift
            if (BackgroundTransform != null)
            {
                float bgX = Mathf.Sin(time * BackgroundParallaxSpeed) * 10f;
                float bgY = Mathf.Cos(time * BackgroundParallaxSpeed * 0.7f) * 6f;
                float bgScale = 1f + Mathf.Sin(time * BackgroundParallaxSpeed * 0.5f) * BackgroundParallaxScale;

                BackgroundTransform.anchoredPosition = bgInitialPos + new Vector2(bgX, bgY);
                BackgroundTransform.localScale = new Vector3(bgScale, bgScale, 1f);
            }

            // 3. Floating Motes Update
            UpdateMotes();

            // 4. Pulsing Glow
            if (PulsingGraphics != null && PulsingGraphics.Count > 0)
            {
                float pulse = (Mathf.Sin(time * PulseSpeed) + 1f) * 0.5f;
                float targetAlpha = Mathf.Lerp(PulseMinAlpha, PulseMaxAlpha, pulse);
                for (int i = 0; i < PulsingGraphics.Count; i++)
                {
                    if (PulsingGraphics[i] != null)
                    {
                        Color c = PulsingGraphics[i].color;
                        c.a = targetAlpha;
                        PulsingGraphics[i].color = c;
                    }
                }
            }
        }

        private void SetupMotes()
        {
            if (MotesContainer == null)
            {
                GameObject containerObj = new GameObject("MotesContainer", typeof(RectTransform));
                containerObj.transform.SetParent(transform, false);
                MotesContainer = containerObj.GetComponent<RectTransform>();
                MotesContainer.anchorMin = Vector2.zero;
                MotesContainer.anchorMax = Vector2.one;
                MotesContainer.offsetMin = Vector2.zero;
                MotesContainer.offsetMax = Vector2.zero;
                MotesContainer.SetAsFirstSibling();
            }

            for (int i = 0; i < MoteCount; i++)
            {
                SpawnSingleMote(true);
            }
        }

        private void OnDestroy()
        {
            if (moteGlowSprite != null)
            {
                Destroy(moteGlowSprite);
                moteGlowSprite = null;
            }
            if (moteGlowTexture != null)
            {
                Destroy(moteGlowTexture);
                moteGlowTexture = null;
            }
        }

        private void EnsureMoteGlowSprite()
        {
            if (moteGlowSprite != null) return;

            const int size = 32;
            moteGlowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "LobbyMoteGlowTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float falloff = Mathf.Clamp01(1f - dist);
                    float softAlpha = falloff * falloff * (3f - 2f * falloff);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, softAlpha);
                }
            }

            moteGlowTexture.SetPixels(pixels);
            moteGlowTexture.Apply(false, false);

            moteGlowSprite = Sprite.Create(
                moteGlowTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            moteGlowSprite.name = "LobbyMoteGlowSprite";
            moteGlowSprite.hideFlags = HideFlags.DontSave;
        }

        private void SpawnSingleMote(bool randomizeTime)
        {
            if (MotesContainer == null) return;

            EnsureMoteGlowSprite();

            GameObject moteObj = new GameObject($"Mote_{activeMotes.Count}", typeof(RectTransform), typeof(Image));
            moteObj.transform.SetParent(MotesContainer, false);

            RectTransform rt = moteObj.GetComponent<RectTransform>();
            Image img = moteObj.GetComponent<Image>();
            img.sprite = moteGlowSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            float size = Random.Range(4f, 12f);
            rt.sizeDelta = new Vector2(size, size);

            float screenW = MotesContainer.rect.width > 0 ? MotesContainer.rect.width : 1920f;
            float screenH = MotesContainer.rect.height > 0 ? MotesContainer.rect.height : 1080f;

            float startX = Random.Range(-screenW * 0.5f, screenW * 0.5f);
            float startY = randomizeTime ? Random.Range(-screenH * 0.5f, screenH * 0.5f) : -screenH * 0.55f;
            rt.anchoredPosition = new Vector2(startX, startY);

            float speedY = Random.Range(18f, 45f);
            float speedX = Random.Range(-15f, 15f);

            MoteData mote = new MoteData
            {
                Rect = rt,
                Img = img,
                Velocity = new Vector2(speedX, speedY),
                Lifetime = randomizeTime ? Random.Range(0f, 6f) : 0f,
                MaxLifetime = Random.Range(6f, 12f),
                InitialAlpha = Random.Range(0.35f, 0.85f),
                Phase = Random.Range(0f, Mathf.PI * 2)
            };

            img.color = new Color(MoteColor.r, MoteColor.g, MoteColor.b, 0f);
            activeMotes.Add(mote);
        }

        private void UpdateMotes()
        {
            float dt = Time.deltaTime;
            float screenW = MotesContainer != null && MotesContainer.rect.width > 0 ? MotesContainer.rect.width : 1920f;
            float screenH = MotesContainer != null && MotesContainer.rect.height > 0 ? MotesContainer.rect.height : 1080f;

            for (int i = 0; i < activeMotes.Count; i++)
            {
                MoteData m = activeMotes[i];
                if (m.Rect == null) continue;

                m.Lifetime += dt;
                float progress = m.Lifetime / m.MaxLifetime;

                // Drift motion with sinusoidal sway
                float sway = Mathf.Sin(Time.time * 1.5f + m.Phase) * 12f * dt;
                Vector2 pos = m.Rect.anchoredPosition;
                pos.x += (m.Velocity.x * dt) + sway;
                pos.y += m.Velocity.y * dt;

                // Fade in and fade out
                float alpha;
                if (progress < 0.2f)
                {
                    alpha = Mathf.Lerp(0f, m.InitialAlpha, progress / 0.2f);
                }
                else if (progress > 0.8f)
                {
                    alpha = Mathf.Lerp(m.InitialAlpha, 0f, (progress - 0.8f) / 0.2f);
                }
                else
                {
                    alpha = m.InitialAlpha;
                }

                m.Rect.anchoredPosition = pos;
                Color c = m.Img.color;
                c.a = alpha;
                m.Img.color = c;

                // Respawn at bottom when expired or out of screen
                if (progress >= 1.0f || pos.y > screenH * 0.6f)
                {
                    pos.x = Random.Range(-screenW * 0.5f, screenW * 0.5f);
                    pos.y = -screenH * 0.55f;
                    m.Rect.anchoredPosition = pos;
                    m.Lifetime = 0f;
                    m.MaxLifetime = Random.Range(6f, 12f);
                }
            }
        }
    }
}
