using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Hiệu ứng môi trường động cho Scene: ánh sáng thể tích, hạt tàn lửa / đom đóm ma thuật,
    /// vòng tròn ma pháp xoay giữa sân, rung màn hình và chớp sáng đòn chí mạng.
    /// </summary>
    public class ArenaAtmosphereController : MonoBehaviour
    {
        private class ParticleItem
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
            public float MaxAlpha;
            public float Phase;
        }

        private RectTransform fxRoot;
        private RectTransform runeSigilRt;
        private Image runeSigilImg;
        private Image impactFlashImg;
        private RectTransform shakeTarget;
        private Vector2 shakeOriginalPos;
        private bool hasShakeOriginalPos;
        private Coroutine shakeCoroutine;
        private Coroutine flashCoroutine;

        private readonly List<ParticleItem> particles = new List<ParticleItem>();
        private readonly List<Image> lightShaftImages = new List<Image>();
        private ArenaTheme currentTheme;
        private bool configured;

        public void Configure(ArenaTheme theme, int particleCount, bool includeCenterRune, RectTransform targetShakeRoot)
        {
            currentTheme = theme;
            if (targetShakeRoot != null)
            {
                shakeTarget = targetShakeRoot;
                if (!hasShakeOriginalPos)
                {
                    shakeOriginalPos = targetShakeRoot.anchoredPosition;
                    hasShakeOriginalPos = true;
                }
            }

            if (configured)
            {
                ApplyThemeColors();
                return;
            }
            configured = true;

            GameObject rootGo = new GameObject("AureliaAtmosphereLayer", typeof(RectTransform));
            rootGo.transform.SetParent(transform, false);
            fxRoot = rootGo.GetComponent<RectTransform>();
            fxRoot.anchorMin = Vector2.zero;
            fxRoot.anchorMax = Vector2.one;
            fxRoot.offsetMin = Vector2.zero;
            fxRoot.offsetMax = Vector2.zero;

            // If attached directly to a backdrop Image container, place slightly above backdrop (sibling 1)
            if (transform.childCount > 1)
            {
                fxRoot.SetSiblingIndex(1);
            }

            BuildLightShafts();
            if (includeCenterRune)
            {
                BuildCenterRune();
            }
            BuildParticles(particleCount);
            BuildImpactFlashOverlay();
            ApplyThemeColors();
        }

        private void BuildLightShafts()
        {
            Sprite shaftSprite = AureliaGraphicsUpgrader.GetLightShaftSprite();
            float[] anchorsX = { 0.20f, 0.50f, 0.80f };
            float[] rotations = { -16f, -6f, 14f };

            for (int i = 0; i < anchorsX.Length; i++)
            {
                GameObject go = new GameObject($"VolumetricRay_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(fxRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(anchorsX[i] - 0.14f, 0.20f);
                rt.anchorMax = new Vector2(anchorsX[i] + 0.14f, 1.08f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.localRotation = Quaternion.Euler(0f, 0f, rotations[i]);

                Image img = go.GetComponent<Image>();
                img.sprite = shaftSprite;
                img.raycastTarget = false;
                lightShaftImages.Add(img);
            }
        }

        private void BuildCenterRune()
        {
            GameObject wrap = new GameObject("ArenaFloorRunePerspective", typeof(RectTransform));
            wrap.transform.SetParent(fxRoot, false);
            RectTransform wrt = wrap.GetComponent<RectTransform>();
            wrt.anchorMin = new Vector2(0.5f, 0.36f);
            wrt.anchorMax = new Vector2(0.5f, 0.36f);
            wrt.sizeDelta = new Vector2(360f, 360f);
            wrt.anchoredPosition = Vector2.zero;
            wrt.localScale = new Vector3(1.55f, 0.44f, 1f);

            GameObject go = new GameObject("ArenaCenterRuneSigil", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(wrap.transform, false);
            runeSigilRt = go.GetComponent<RectTransform>();
            runeSigilRt.anchorMin = Vector2.zero;
            runeSigilRt.anchorMax = Vector2.one;
            runeSigilRt.offsetMin = Vector2.zero;
            runeSigilRt.offsetMax = Vector2.zero;

            runeSigilImg = go.GetComponent<Image>();
            runeSigilImg.sprite = AureliaGraphicsUpgrader.GetRuneSigilSprite();
            runeSigilImg.raycastTarget = false;
        }

        private void BuildParticles(int count)
        {
            Sprite glow = AureliaGraphicsUpgrader.GetSoftGlowSprite();
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject($"AtmMote_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(fxRoot, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                float sz = Random.Range(5f, 15f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.anchoredPosition = new Vector2(Random.Range(-920f, 920f), Random.Range(-520f, 520f));

                Image img = go.GetComponent<Image>();
                img.sprite = glow;
                img.raycastTarget = false;

                particles.Add(new ParticleItem
                {
                    Rect = rt,
                    Img = img,
                    Velocity = new Vector2(Random.Range(-18f, 18f), Random.Range(20f, 56f)),
                    Life = Random.Range(0f, 7f),
                    MaxLife = Random.Range(5f, 11f),
                    MaxAlpha = Random.Range(0.28f, 0.78f),
                    Phase = Random.Range(0f, Mathf.PI * 2f)
                });
            }
        }

        private void BuildImpactFlashOverlay()
        {
            Transform flashParent = shakeTarget != null ? shakeTarget : transform;
            GameObject go = new GameObject("ImpactFlashOverlay", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(flashParent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            impactFlashImg = go.GetComponent<Image>();
            impactFlashImg.sprite = AureliaGraphicsUpgrader.GetVignetteSprite();
            impactFlashImg.color = new Color(1f, 1f, 1f, 0f);
            impactFlashImg.raycastTarget = false;
            go.SetActive(false);
        }

        private void ApplyThemeColors()
        {
            Color rayCol;
            Color runeCol;
            if (currentTheme == ArenaTheme.MagmaCitadel)
            {
                rayCol = new Color(1.00f, 0.45f, 0.14f, 0.28f);
                runeCol = new Color(1.00f, 0.46f, 0.16f, 0.16f);
            }
            else if (currentTheme == ArenaTheme.EclipseSanctum)
            {
                rayCol = new Color(0.95f, 0.72f, 0.30f, 0.28f);
                runeCol = new Color(0.86f, 0.58f, 1.00f, 0.16f);
            }
            else
            {
                rayCol = new Color(0.32f, 0.80f, 1.00f, 0.24f);
                runeCol = new Color(0.30f, 0.78f, 0.98f, 0.14f);
            }

            for (int i = 0; i < lightShaftImages.Count; i++)
            {
                if (lightShaftImages[i] != null)
                {
                    lightShaftImages[i].color = rayCol;
                }
            }

            if (runeSigilImg != null)
            {
                runeSigilImg.color = runeCol;
            }
        }

        private Color ResolveParticleBaseColor()
        {
            if (currentTheme == ArenaTheme.MagmaCitadel) return new Color(1.00f, 0.48f, 0.14f, 1f);
            if (currentTheme == ArenaTheme.EclipseSanctum) return new Color(0.96f, 0.76f, 0.32f, 1f);
            return new Color(0.40f, 0.88f, 1.00f, 1f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (runeSigilRt != null)
            {
                runeSigilRt.Rotate(0f, 0f, -8f * dt);
            }

            for (int i = 0; i < lightShaftImages.Count; i++)
            {
                Image img = lightShaftImages[i];
                if (img == null) continue;
                Color c = img.color;
                c.a = 0.22f + 0.14f * Mathf.Sin(t * 0.7f + i * 1.4f);
                img.color = c;
            }

            Color baseParticleCol = ResolveParticleBaseColor();
            for (int i = 0; i < particles.Count; i++)
            {
                ParticleItem p = particles[i];
                if (p.Rect == null || p.Img == null) continue;

                p.Life += dt;
                float prog = p.Life / p.MaxLife;
                float sway = Mathf.Sin(t * 1.8f + p.Phase) * 20f * dt;
                Vector2 pos = p.Rect.anchoredPosition;
                pos.x += p.Velocity.x * dt + sway;
                pos.y += p.Velocity.y * dt;

                if (prog >= 1f || pos.y > 560f)
                {
                    pos = new Vector2(Random.Range(-920f, 920f), -540f);
                    p.Life = 0f;
                    p.MaxLife = Random.Range(5f, 11f);
                }

                float alpha = prog < 0.2f
                    ? Mathf.Lerp(0f, p.MaxAlpha, prog / 0.2f)
                    : (prog > 0.75f ? Mathf.Lerp(p.MaxAlpha, 0f, (prog - 0.75f) / 0.25f) : p.MaxAlpha);

                p.Rect.anchoredPosition = pos;
                p.Img.color = new Color(baseParticleCol.r, baseParticleCol.g, baseParticleCol.b, alpha);
            }
        }

        public void PlayScreenShake(float intensity = 10f, float duration = 0.22f)
        {
            if (shakeTarget == null) return;
            if (!hasShakeOriginalPos)
            {
                shakeOriginalPos = shakeTarget.anchoredPosition;
                hasShakeOriginalPos = true;
            }
            if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
            shakeCoroutine = StartCoroutine(ScreenShakeCoroutine(intensity, duration));
        }

        public void PlayImpactFlash(Color flashColor, float peakAlpha = 0.36f, float duration = 0.24f)
        {
            if (impactFlashImg == null) return;
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(ImpactFlashCoroutine(flashColor, peakAlpha, duration));
        }

        private IEnumerator ScreenShakeCoroutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 offset = new Vector2(
                    Random.Range(-1f, 1f) * intensity * t,
                    Random.Range(-1f, 1f) * intensity * 0.7f * t);
                shakeTarget.anchoredPosition = shakeOriginalPos + offset;
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            shakeTarget.anchoredPosition = shakeOriginalPos;
            shakeCoroutine = null;
        }

        private IEnumerator ImpactFlashCoroutine(Color color, float peakAlpha, float duration)
        {
            impactFlashImg.gameObject.SetActive(true);
            impactFlashImg.transform.SetAsLastSibling();
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float prog = Mathf.Clamp01(elapsed / duration);
                float a = prog < 0.25f
                    ? Mathf.Lerp(0f, peakAlpha, prog / 0.25f)
                    : Mathf.Lerp(peakAlpha, 0f, (prog - 0.25f) / 0.75f);
                impactFlashImg.color = new Color(color.r, color.g, color.b, a);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            impactFlashImg.color = new Color(color.r, color.g, color.b, 0f);
            impactFlashImg.gameObject.SetActive(false);
            flashCoroutine = null;
        }
    }
}
