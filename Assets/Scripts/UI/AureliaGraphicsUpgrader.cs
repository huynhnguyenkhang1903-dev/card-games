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
        private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
        private static readonly List<Object> createdAssets = new List<Object>();
        private static bool cleanupRegistered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void RegisterLifecycleCleanup()
        {
            CleanupRuntimeAssets();
            if (!cleanupRegistered)
            {
                cleanupRegistered = true;
                Application.quitting += CleanupRuntimeAssets;
            }
        }

        public static void CleanupRuntimeAssets()
        {
            for (int i = 0; i < createdAssets.Count; i++)
            {
                Object asset = createdAssets[i];
                if (asset != null)
                {
                    if (Application.isPlaying) Object.Destroy(asset);
                    else Object.DestroyImmediate(asset);
                }
            }
            createdAssets.Clear();
            materialCache.Clear();
            frameCache.Clear();
            itemIconCache.Clear();
            whiteFullRectSprite = null;
            softGlowSprite = null;
            lightShaftSprite = null;
            runeSigilSprite = null;
            hpBarGlossSprite = null;
            vignetteSprite = null;
        }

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

            int quantizedAlpha = Mathf.RoundToInt(Mathf.Clamp01(sheenAlpha) * 100f);
            string key = $"Aurelia/UI/GoldSheen:{quantizedAlpha}";
            if (!materialCache.TryGetValue(key, out Material mat) || mat == null || mat.shader != sh)
            {
                mat = new Material(sh)
                {
                    name = $"Aurelia_GoldSheen_{quantizedAlpha}",
                    hideFlags = HideFlags.DontSave
                };
                mat.SetColor("_SheenColor", new Color(1f, 0.88f, 0.48f, quantizedAlpha * 0.01f));
                mat.SetFloat("_SheenSpeed", 0.55f);
                mat.SetFloat("_SheenWidth", 0.16f);
                mat.SetFloat("_SheenInterval", 3.2f);
                mat.SetFloat("_RimStrength", 0.18f);
                materialCache[key] = mat;
                createdAssets.Add(mat);
            }
            img.material = mat;
        }

        public static bool ApplyArenaBackdrop(Image backdropImg, ArenaTheme theme)
        {
            if (backdropImg == null) return false;
            Shader sh = Shader.Find("Aurelia/UI/ArenaBackdrop");
            if (sh != null && sh.isSupported)
            {
                string key = $"Aurelia/UI/ArenaBackdrop:{(int)theme}";
                if (!materialCache.TryGetValue(key, out Material mat) || mat == null || mat.shader != sh)
                {
                    mat = new Material(sh)
                    {
                        name = $"Aurelia_ArenaBackdrop_{theme}",
                        hideFlags = HideFlags.DontSave
                    };
                    mat.SetFloat("_ThemeMode", (float)(int)theme);
                    mat.SetFloat("_Aspect", 1.7778f);
                    mat.SetFloat("_TimeScale", 1.0f);
                    materialCache[key] = mat;
                    createdAssets.Add(mat);
                }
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
}
