using System.Collections;
using System.Collections.Generic;
using Aurelia.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    public enum ArenaTheme
    {
        AshPlains = 0,
        MagmaCitadel = 1,
        EclipseSanctum = 2
    }

    public enum DarkFantasyFrameStyle
    {
        ObsidianPanel,
        GoldActionButton,
        ArcaneBlueButton,
        CrimsonButton,
        EmeraldButton,
        HeroCardFrame,
        TacticalCardFrame,
        DialogueBarFrame,
        SpeakerBadgeFrame,
        GridSlotFrame,
        NeutralTintableFrame
    }

    /// <summary>
    /// Lớp nâng cấp đồ họa Dark Fantasy dùng chung cho toàn bộ 4 Scene:
    /// - Tạo khung viền kim loại 9-slice vát cạnh, gradient thanh máu bóng, vòng rune & ánh sáng thể tích
    /// - Áp dụng Shader nền đấu trường thời gian thực (Aurelia/UI/ArenaBackdrop) và hiệu ứng ánh kim
    /// </summary>
    public static class AureliaGraphicsUpgrader
    {
        private static Sprite whiteFullRectSprite;
        private static Sprite softGlowSprite;
        private static Sprite lightShaftSprite;
        private static Sprite runeSigilSprite;
        private static Sprite hpBarGlossSprite;
        private static Sprite vignetteSprite;
        private static readonly Dictionary<DarkFantasyFrameStyle, Sprite> frameCache = new Dictionary<DarkFantasyFrameStyle, Sprite>();
        private static readonly Dictionary<InventoryItemKind, Sprite> itemIconCache = new Dictionary<InventoryItemKind, Sprite>();
        private static readonly List<Object> createdAssets = new List<Object>();

        public static Sprite GetFullRectWhiteSprite()
        {
            if (whiteFullRectSprite != null) return whiteFullRectSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_FullRectWhite",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            Color[] px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            whiteFullRectSprite = RegisterSprite(tex, new Vector4(0f, 0f, 0f, 0f));
            return whiteFullRectSprite;
        }

        public static Sprite GetSoftGlowSprite()
        {
            if (softGlowSprite != null) return softGlowSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_SoftGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            softGlowSprite = RegisterSprite(tex, Vector4.zero);
            return softGlowSprite;
        }

        public static Sprite GetLightShaftSprite()
        {
            if (lightShaftSprite != null) return lightShaftSprite;
            const int w = 64;
            const int h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_LightShaft",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float vertFade = Mathf.Sin(v * Mathf.PI) * Mathf.Lerp(0.15f, 1f, v);
                for (int x = 0; x < w; x++)
                {
                    float u = (x / (float)(w - 1)) * 2f - 1f;
                    float horizFade = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u)), 2.2f);
                    px[y * w + x] = new Color(1f, 1f, 1f, horizFade * vertFade * 0.35f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            lightShaftSprite = RegisterSprite(tex, Vector4.zero);
            return lightShaftSprite;
        }

        public static Sprite GetRuneSigilSprite()
        {
            if (runeSigilSprite != null) return runeSigilSprite;
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_RuneSigil",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ang = Mathf.Atan2(ny, nx);

                    float outerRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.90f) / 0.025f);
                    float midRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.72f) / 0.018f) * 0.75f;
                    float innerRing = Mathf.Clamp01(1f - Mathf.Abs(r - 0.44f) / 0.018f) * 0.65f;

                    float ticks = (r > 0.75f && r < 0.87f)
                        ? Mathf.Pow(Mathf.Clamp01(Mathf.Cos(ang * 12f)), 6f) * 0.70f
                        : 0f;

                    // 8-point geometric star lines inside
                    float starA = Mathf.Abs(Mathf.Sin(ang * 4f + 0.39f));
                    float starRing = Mathf.Abs(r - (0.45f + 0.24f * starA));
                    float starMask = (r >= 0.42f && r <= 0.72f) ? Mathf.Clamp01(1f - starRing / 0.022f) * 0.58f : 0f;

                    float glow = Mathf.Exp(-Mathf.Abs(r - 0.81f) * 14f) * 0.25f;
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(outerRing, midRing), Mathf.Max(innerRing, Mathf.Max(ticks, starMask))) + glow);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            runeSigilSprite = RegisterSprite(tex, Vector4.zero);
            return runeSigilSprite;
        }

        public static Sprite GetVignetteSprite()
        {
            if (vignetteSprite != null) return vignetteSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_Vignette",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            Color[] px = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float d = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 0.95f);
                    float edge = Mathf.SmoothStep(0.32f, 1.18f, d);
                    px[y * size + x] = new Color(0f, 0f, 0f, edge);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            vignetteSprite = RegisterSprite(tex, Vector4.zero);
            return vignetteSprite;
        }

        public static Sprite GetHpBarGlossSprite()
        {
            if (hpBarGlossSprite != null) return hpBarGlossSprite;
            const int w = 64;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_HpBarGloss",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            Color[] px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float shade = Mathf.Lerp(0.68f, 1.0f, v);
                float spec = v > 0.70f ? (v - 0.70f) * 1.1f : 0f;
                float val = Mathf.Clamp01(shade + spec * 0.25f);
                for (int x = 0; x < w; x++)
                {
                    px[y * w + x] = new Color(val, val, val, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            hpBarGlossSprite = RegisterSprite(tex, new Vector4(4f, 2f, 4f, 2f));
            return hpBarGlossSprite;
        }

        public static Sprite GetBeveledFrameSprite(DarkFantasyFrameStyle style)
        {
            if (frameCache.TryGetValue(style, out Sprite cached) && cached != null)
            {
                return cached;
            }

            GetStylePalette(style, out Color borderCol, out Color innerHighlight, out Color topFill, out Color bottomFill, out int cornerSize);
            Sprite sp = CreateBeveledFrameSprite(borderCol, innerHighlight, topFill, bottomFill, cornerSize, style.ToString());
            frameCache[style] = sp;
            return sp;
        }

        public static void ApplyBeveledFrame(Image img, DarkFantasyFrameStyle style, bool preserveExistingTint = false, bool applySheen = false)
        {
            if (img == null) return;
            DarkFantasyFrameStyle resolvedStyle = preserveExistingTint ? DarkFantasyFrameStyle.NeutralTintableFrame : style;
            img.sprite = GetBeveledFrameSprite(resolvedStyle);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            if (!preserveExistingTint)
            {
                img.color = Color.white;
            }
            if (applySheen)
            {
                ApplyGoldSheenMaterial(img, 0.22f);
            }
        }

        public static void ApplyGoldSheenMaterial(Image img, float sheenAlpha = 0.24f)
        {
            if (img == null) return;
            Shader sh = Shader.Find("Aurelia/UI/GoldSheen");
            if (sh == null || !sh.isSupported) return;
            Material mat = new Material(sh) { hideFlags = HideFlags.DontSave };
            mat.SetColor("_SheenColor", new Color(1f, 0.88f, 0.48f, sheenAlpha));
            mat.SetFloat("_SheenSpeed", 0.55f);
            mat.SetFloat("_SheenWidth", 0.16f);
            mat.SetFloat("_SheenInterval", 3.2f);
            mat.SetFloat("_RimStrength", 0.18f);
            img.material = mat;
        }

        public static bool ApplyArenaBackdrop(Image backdropImg, ArenaTheme theme)
        {
            if (backdropImg == null) return false;
            Shader sh = Shader.Find("Aurelia/UI/ArenaBackdrop");
            if (sh != null && sh.isSupported)
            {
                Material mat = backdropImg.material;
                if (mat == null || mat.shader != sh)
                {
                    mat = new Material(sh) { hideFlags = HideFlags.DontSave };
                }
                mat.SetFloat("_ThemeMode", (float)(int)theme);
                mat.SetFloat("_Aspect", 1.7778f);
                mat.SetFloat("_TimeScale", 1.0f);
                backdropImg.sprite = GetFullRectWhiteSprite();
                backdropImg.type = Image.Type.Simple;
                backdropImg.color = Color.white;
                backdropImg.material = mat;
                return true;
            }
            return false;
        }

        public static void EnhanceSliderVisuals(Slider slider)
        {
            if (slider == null) return;
            Transform bg = slider.transform.Find("Background");
            if (bg != null)
            {
                Image bgImg = bg.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.color = new Color(0.05f, 0.06f, 0.10f, 0.92f);
                }
            }

            if (slider.fillRect != null)
            {
                Image fillImg = slider.fillRect.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.sprite = GetHpBarGlossSprite();
                    fillImg.type = Image.Type.Sliced;
                }
            }
        }

        public static ArenaAtmosphereController AttachAtmosphere(Transform parent, ArenaTheme theme, int particleCount = 26, bool includeCenterRune = false, RectTransform shakeRoot = null)
        {
            if (parent == null) return null;
            ArenaAtmosphereController existing = parent.GetComponent<ArenaAtmosphereController>();
            if (existing == null) existing = parent.gameObject.AddComponent<ArenaAtmosphereController>();
            existing.Configure(theme, particleCount, includeCenterRune, shakeRoot);
            return existing;
        }

        private static void GetStylePalette(
            DarkFantasyFrameStyle style,
            out Color borderCol,
            out Color innerHighlight,
            out Color topFill,
            out Color bottomFill,
            out int cornerCut)
        {
            switch (style)
            {
                case DarkFantasyFrameStyle.GoldActionButton:
                    borderCol = new Color(0.95f, 0.74f, 0.24f, 1f);
                    innerHighlight = new Color(1.00f, 0.92f, 0.62f, 0.85f);
                    topFill = new Color(0.76f, 0.46f, 0.12f, 0.98f);
                    bottomFill = new Color(0.45f, 0.23f, 0.06f, 0.98f);
                    cornerCut = 10;
                    break;

                case DarkFantasyFrameStyle.ArcaneBlueButton:
                    borderCol = new Color(0.35f, 0.78f, 0.98f, 0.95f);
                    innerHighlight = new Color(0.68f, 0.92f, 1.00f, 0.70f);
                    topFill = new Color(0.14f, 0.36f, 0.62f, 0.96f);
                    bottomFill = new Color(0.07f, 0.17f, 0.34f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.CrimsonButton:
                    borderCol = new Color(0.94f, 0.36f, 0.32f, 0.95f);
                    innerHighlight = new Color(1.00f, 0.65f, 0.55f, 0.70f);
                    topFill = new Color(0.58f, 0.16f, 0.20f, 0.96f);
                    bottomFill = new Color(0.30f, 0.07f, 0.10f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.EmeraldButton:
                    borderCol = new Color(0.32f, 0.88f, 0.58f, 0.95f);
                    innerHighlight = new Color(0.66f, 1.00f, 0.80f, 0.70f);
                    topFill = new Color(0.14f, 0.44f, 0.30f, 0.96f);
                    bottomFill = new Color(0.07f, 0.22f, 0.15f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.HeroCardFrame:
                    borderCol = new Color(0.84f, 0.67f, 0.32f, 0.95f);
                    innerHighlight = new Color(0.52f, 0.80f, 1.00f, 0.45f);
                    topFill = new Color(0.14f, 0.20f, 0.34f, 0.96f);
                    bottomFill = new Color(0.06f, 0.09f, 0.16f, 0.98f);
                    cornerCut = 10;
                    break;

                case DarkFantasyFrameStyle.TacticalCardFrame:
                    borderCol = new Color(0.76f, 0.52f, 0.96f, 0.95f);
                    innerHighlight = new Color(0.94f, 0.78f, 1.00f, 0.50f);
                    topFill = new Color(0.22f, 0.14f, 0.34f, 0.96f);
                    bottomFill = new Color(0.10f, 0.06f, 0.18f, 0.98f);
                    cornerCut = 10;
                    break;

                case DarkFantasyFrameStyle.DialogueBarFrame:
                    borderCol = new Color(0.92f, 0.72f, 0.28f, 0.98f);
                    innerHighlight = new Color(1.00f, 0.89f, 0.58f, 0.75f);
                    topFill = new Color(0.08f, 0.11f, 0.19f, 0.96f);
                    bottomFill = new Color(0.03f, 0.05f, 0.09f, 0.98f);
                    cornerCut = 12;
                    break;

                case DarkFantasyFrameStyle.SpeakerBadgeFrame:
                    borderCol = new Color(0.98f, 0.78f, 0.32f, 1f);
                    innerHighlight = new Color(1.00f, 0.94f, 0.72f, 0.85f);
                    topFill = new Color(0.18f, 0.24f, 0.38f, 0.98f);
                    bottomFill = new Color(0.09f, 0.13f, 0.22f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.GridSlotFrame:
                    borderCol = new Color(0.36f, 0.52f, 0.72f, 0.75f);
                    innerHighlight = new Color(0.55f, 0.78f, 1.00f, 0.32f);
                    topFill = new Color(0.09f, 0.14f, 0.23f, 0.88f);
                    bottomFill = new Color(0.05f, 0.08f, 0.14f, 0.94f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.NeutralTintableFrame:
                    borderCol = new Color(1.00f, 1.00f, 1.00f, 1.00f);
                    innerHighlight = new Color(1.00f, 1.00f, 1.00f, 0.45f);
                    topFill = new Color(0.96f, 0.98f, 1.00f, 0.96f);
                    bottomFill = new Color(0.68f, 0.72f, 0.80f, 0.98f);
                    cornerCut = 8;
                    break;

                default: // ObsidianPanel
                    borderCol = new Color(0.76f, 0.60f, 0.28f, 0.88f);
                    innerHighlight = new Color(0.92f, 0.80f, 0.48f, 0.38f);
                    topFill = new Color(0.08f, 0.11f, 0.18f, 0.92f);
                    bottomFill = new Color(0.04f, 0.06f, 0.11f, 0.95f);
                    cornerCut = 12;
                    break;
            }
        }

        private static Sprite CreateBeveledFrameSprite(Color borderCol, Color innerHighlight, Color topFill, Color bottomFill, int cornerCut, string suffix)
        {
            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Aurelia_Frame_{suffix}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                Color bodyCol = Color.Lerp(bottomFill, topFill, v);

                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int bevelDist = dx + dy;

                    if (bevelDist < cornerCut)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    int minEdge = Mathf.Min(dx, dy);
                    bool isCornerBevelEdge = bevelDist <= cornerCut + 2;

                    if (minEdge == 0 || bevelDist == cornerCut)
                    {
                        // Outer crisp shadow edge
                        px[y * size + x] = new Color(0.01f, 0.02f, 0.04f, 0.95f);
                    }
                    else if (minEdge <= 2 || isCornerBevelEdge)
                    {
                        // Metallic border
                        float cornerAccent = (dx <= 14 && dy <= 14) ? 1.18f : 1f;
                        px[y * size + x] = new Color(
                            Mathf.Clamp01(borderCol.r * cornerAccent),
                            Mathf.Clamp01(borderCol.g * cornerAccent),
                            Mathf.Clamp01(borderCol.b * cornerAccent),
                            borderCol.a);
                    }
                    else if (y == size - 4 || minEdge == 3)
                    {
                        // Inner bright rim
                        px[y * size + x] = Color.Lerp(bodyCol, innerHighlight, innerHighlight.a);
                    }
                    else
                    {
                        // Subtle corner diamond rivet ornament
                        int rdx = Mathf.Abs(dx - 8);
                        int rdy = Mathf.Abs(dy - 8);
                        if (rdx + rdy <= 2 && dx <= 12 && dy <= 12)
                        {
                            px[y * size + x] = Color.Lerp(bodyCol, borderCol, 0.85f);
                        }
                        else
                        {
                            px[y * size + x] = bodyCol;
                        }
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return RegisterSprite(tex, new Vector4(22f, 22f, 22f, 22f));
        }

        public static Sprite GetInventoryItemSprite(InventoryItemKind kind)
        {
            if (itemIconCache.TryGetValue(kind, out Sprite cached) && cached != null)
            {
                return cached;
            }
            Sprite built = BuildInventoryItemSprite(kind);
            itemIconCache[kind] = built;
            return built;
        }

        private static Sprite BuildInventoryItemSprite(InventoryItemKind kind)
        {
            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Aurelia_ItemIcon_{kind}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            Color primary;
            Color trim;
            Color gem;
            switch (kind)
            {
                case InventoryItemKind.SilverChest:
                    primary = new Color(0.26f, 0.34f, 0.44f, 1f);
                    trim = new Color(0.76f, 0.85f, 0.96f, 1f);
                    gem = new Color(0.32f, 0.88f, 1.00f, 1f);
                    break;
                case InventoryItemKind.GoldChest:
                    primary = new Color(0.45f, 0.25f, 0.10f, 1f);
                    trim = new Color(0.98f, 0.80f, 0.28f, 1f);
                    gem = new Color(1.00f, 0.36f, 0.22f, 1f);
                    break;
                case InventoryItemKind.RuneChest:
                    primary = new Color(0.20f, 0.14f, 0.36f, 1f);
                    trim = new Color(0.68f, 0.56f, 1.00f, 1f);
                    gem = new Color(0.42f, 0.96f, 0.92f, 1f);
                    break;
                case InventoryItemKind.HintPack:
                    primary = new Color(0.14f, 0.34f, 0.48f, 1f);
                    trim = new Color(0.55f, 0.88f, 1.00f, 1f);
                    gem = new Color(1.00f, 0.90f, 0.38f, 1f);
                    break;
                case InventoryItemKind.SpinTicket:
                    primary = new Color(0.42f, 0.16f, 0.24f, 1f);
                    trim = new Color(0.98f, 0.78f, 0.28f, 1f);
                    gem = new Color(0.32f, 0.96f, 0.72f, 1f);
                    break;
                default:
                    primary = new Color(0.34f, 0.21f, 0.12f, 1f);
                    trim = new Color(0.76f, 0.50f, 0.26f, 1f);
                    gem = new Color(0.34f, 0.86f, 0.62f, 1f);
                    break;
            }

            Color[] px = new Color[size * size];
            bool isTicketOrHint = kind == InventoryItemKind.HintPack || kind == InventoryItemKind.SpinTicket;

            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float radial = Mathf.Sqrt(nx * nx + ny * ny);
                    float aura = Mathf.Pow(Mathf.Clamp01(1f - radial), 2.2f) * 0.42f;
                    Color outCol = new Color(gem.r, gem.g, gem.b, aura);

                    if (isTicketOrHint)
                    {
                        float ax = Mathf.Abs(nx);
                        float ay = Mathf.Abs(ny);
                        if (ax <= 0.68f && ay <= 0.44f && (ax + ay <= 1.02f))
                        {
                            bool border = ax > 0.58f || ay > 0.34f || (ax + ay > 0.94f);
                            bool emblem = Mathf.Abs(nx) + Mathf.Abs(ny) < 0.22f;
                            outCol = emblem ? gem : (border ? trim : Color.Lerp(primary, Color.white, (ny + 0.5f) * 0.25f));
                        }
                    }
                    else
                    {
                        // Chest silhouette: arched lid + sturdy beveled chest body + lock clasp
                        bool inBody = Mathf.Abs(nx) <= 0.64f && ny >= -0.58f && ny <= 0.08f;
                        float arch = 0.08f + 0.44f * Mathf.Sqrt(Mathf.Clamp01(1f - (nx * nx) / (0.64f * 0.64f)));
                        bool inLid = Mathf.Abs(nx) <= 0.64f && ny > 0.08f && ny <= arch;
                        if (inBody || inLid)
                        {
                            bool isSeam = Mathf.Abs(ny - 0.08f) < 0.06f;
                            bool isStrap = Mathf.Abs(Mathf.Abs(nx) - 0.36f) < 0.07f;
                            bool isOuterRim = Mathf.Abs(nx) > 0.55f || ny < -0.49f || (inLid && ny > arch - 0.08f);
                            bool isLock = Mathf.Abs(nx) < 0.14f && ny >= -0.10f && ny <= 0.20f;
                            bool isGem = Mathf.Abs(nx) < 0.07f && ny >= -0.02f && ny <= 0.12f;

                            if (isGem)
                            {
                                outCol = gem;
                            }
                            else if (isLock || isSeam || isStrap || isOuterRim)
                            {
                                float shine = Mathf.Clamp01(0.85f + ny * 0.25f);
                                outCol = new Color(trim.r * shine, trim.g * shine, trim.b * shine, 1f);
                            }
                            else
                            {
                                float woodShade = 0.72f + (ny + 0.6f) * 0.28f;
                                outCol = new Color(primary.r * woodShade, primary.g * woodShade, primary.b * woodShade, 1f);
                            }
                        }
                    }

                    px[y * size + x] = outCol;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return RegisterSprite(tex, Vector4.zero);
        }

        private static Sprite RegisterSprite(Texture2D tex, Vector4 border)
        {
            if (tex == null) return null;
            createdAssets.Add(tex);
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            if (sp != null)
            {
                sp.hideFlags = HideFlags.DontSave;
                createdAssets.Add(sp);
            }
            return sp;
        }
    }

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
        private Image impactFlashImg;
        private RectTransform shakeTarget;
        private Vector2 shakeOriginalPos;
        private bool hasShakeOriginalPos;
        private Coroutine shakeCoroutine;
        private Coroutine flashCoroutine;

        private readonly List<ParticleItem> particles = new List<ParticleItem>();
        private readonly List<RectTransform> lightShafts = new List<RectTransform>();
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
                lightShafts.Add(rt);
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

            Image img = go.GetComponent<Image>();
            img.sprite = AureliaGraphicsUpgrader.GetRuneSigilSprite();
            img.raycastTarget = false;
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

            for (int i = 0; i < lightShafts.Count; i++)
            {
                if (lightShafts[i] != null)
                {
                    Image img = lightShafts[i].GetComponent<Image>();
                    if (img != null) img.color = rayCol;
                }
            }

            if (runeSigilRt != null)
            {
                Image img = runeSigilRt.GetComponent<Image>();
                if (img != null) img.color = runeCol;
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

            for (int i = 0; i < lightShafts.Count; i++)
            {
                RectTransform ray = lightShafts[i];
                if (ray == null) continue;
                Image img = ray.GetComponent<Image>();
                if (img != null)
                {
                    Color c = img.color;
                    c.a = 0.22f + 0.14f * Mathf.Sin(t * 0.7f + i * 1.4f);
                    img.color = c;
                }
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
