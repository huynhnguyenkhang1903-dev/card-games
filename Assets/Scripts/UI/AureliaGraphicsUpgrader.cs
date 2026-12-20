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
        NeutralTintableFrame,
        SurfaceCardPanel,
        SecondaryButton,
        DisabledButton
    }

    public enum ButtonTone
    {
        Primary = 0,
        Secondary = 1,
        Positive = 2,
        Danger = 3,
        Disabled = 4
    }

    public enum TypographyTier
    {
        Tier1_ModalHeader = 0,
        Tier2_SubHeaderMetric = 1,
        Tier3_ButtonAndCardTitle = 2,
        Tier4_BodyAndLog = 3,
        Tier5_CellMicroLabel = 4
    }

    /// <summary>
    /// Lớp nâng cấp đồ họa Dark Fantasy & hệ màu dịu mắt (Muted / Low-Glare) dùng chung cho toàn bộ 4 Scene:
    /// - Tạo khung viền kim loại 9-slice vát cạnh, khung chọn thẻ rỗng ruột, gradient thanh máu bóng & vòng rune
    /// - Áp dụng hệ màu nút 4 tông chuẩn tương phản >= 4.5:1 và hệ chữ dịu mắt
    /// </summary>
    public static class AureliaGraphicsUpgrader
    {
        // ==================== MUTED LOW-GLARE DESIGN TOKENS ====================
        public static readonly Color ColorBackdropModal = new Color(0.024f, 0.035f, 0.067f, 0.86f);       // #060911 (a=0.86)
        public static readonly Color ColorSurfacePanelTop = new Color(0.075f, 0.102f, 0.149f, 0.96f);     // #131A26
        public static readonly Color ColorSurfacePanelBottom = new Color(0.055f, 0.078f, 0.122f, 0.96f);  // #0E141F
        public static readonly Color ColorSurfacePanelBorder = new Color(0.200f, 0.255f, 0.361f, 0.90f);  // #33415C
        public static readonly Color ColorSurfaceCard = new Color(0.106f, 0.141f, 0.204f, 0.96f);         // #1B2434
        public static readonly Color ColorSurfaceCardBorder = new Color(0.235f, 0.302f, 0.420f, 0.85f);   // #3C4D6B

        public static readonly Color ColorTextPrimary = new Color(0.929f, 0.949f, 0.969f, 1.00f);         // #EDF2F7
        public static readonly Color ColorTextSecondary = new Color(0.722f, 0.780f, 0.863f, 1.00f);       // #B8C7DC
        public static readonly Color ColorTextAccentGold = new Color(0.949f, 0.816f, 0.478f, 1.00f);      // #F2D07A
        public static readonly Color ColorTextAccentBlue = new Color(0.486f, 0.769f, 0.980f, 1.00f);      // #7CC4FA
        public static readonly Color ColorTextWarningRed = new Color(0.949f, 0.545f, 0.510f, 1.00f);      // #F28B82
        public static readonly Color ColorTextOnPrimary = new Color(0.071f, 0.090f, 0.133f, 1.00f);       // #121722
        public static readonly Color ColorTextOnSecondary = new Color(0.933f, 0.949f, 0.969f, 1.00f);     // #EEF2F7
        public static readonly Color ColorTextOnPositive = new Color(0.949f, 0.969f, 0.961f, 1.00f);      // #F2F7F5
        public static readonly Color ColorTextOnDanger = new Color(1.000f, 0.961f, 0.961f, 1.00f);        // #FFF5F5
        public static readonly Color ColorTextDisabled = new Color(0.494f, 0.545f, 0.620f, 1.00f);        // #7E8B9E

        private static Sprite whiteFullRectSprite;
        private static Sprite hollowSelectionBorderSprite;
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
            hollowSelectionBorderSprite = null;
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

        /// <summary>
        /// Tạo Sprite 9-slice khung viền rỗng ruột (32x32, viền ngoài dày 4px màu trắng, tâm hoàn toàn trong suốt alpha=0)
        /// để tô sáng viền chọn thẻ bài mà KHÔNG BAO GIỜ che hay làm tối tranh Artwork ở giữa.
        /// </summary>
        public static Sprite GetHollowSelectionBorderSprite()
        {
            if (hollowSelectionBorderSprite != null) return hollowSelectionBorderSprite;

            const int size = 32;
            const int thickness = 4;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_HollowSelectionBorder",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int cornerDist = dx + dy;

                    // Bo vát cực nhẹ 1px ở 4 góc ngoài
                    if (cornerDist < 2)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    bool isBorder = dx < thickness || dy < thickness;
                    if (!isBorder)
                    {
                        px[y * size + x] = Color.clear;
                        continue;
                    }

                    // Mép ngoài sắc nét, mép trong mềm nhẹ 1px cho đỡ răng cưa
                    int minEdge = Mathf.Min(dx, dy);
                    float a = (minEdge == thickness - 1) ? 0.72f : 1.0f;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            hollowSelectionBorderSprite = RegisterSprite(tex, new Vector4(6f, 6f, 6f, 6f));
            return hollowSelectionBorderSprite;
        }

        public static Color GetButtonTextColor(ButtonTone tone)
        {
            return tone switch
            {
                ButtonTone.Primary => ColorTextOnPrimary,
                ButtonTone.Secondary => ColorTextOnSecondary,
                ButtonTone.Positive => ColorTextOnPositive,
                ButtonTone.Danger => ColorTextOnDanger,
                ButtonTone.Disabled => ColorTextDisabled,
                _ => ColorTextPrimary
            };
        }

        public static DarkFantasyFrameStyle ResolveButtonFrameStyle(ButtonTone tone)
        {
            return tone switch
            {
                ButtonTone.Primary => DarkFantasyFrameStyle.GoldActionButton,
                ButtonTone.Secondary => DarkFantasyFrameStyle.SecondaryButton,
                ButtonTone.Positive => DarkFantasyFrameStyle.EmeraldButton,
                ButtonTone.Danger => DarkFantasyFrameStyle.CrimsonButton,
                ButtonTone.Disabled => DarkFantasyFrameStyle.DisabledButton,
                _ => DarkFantasyFrameStyle.SecondaryButton
            };
        }

        /// <summary>
        /// Áp đồng bộ bảng màu nút 4 tông chuẩn dịu mắt (khung 9-slice + ColorBlock + màu chữ tương phản >= 4.5:1 cho toàn bộ Text con trực tiếp).
        /// </summary>
        public static void ApplyButtonTheme(Button btn, ButtonTone tone, bool withSheen = false)
        {
            if (btn == null) return;

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                ApplyBeveledFrame(img, ResolveButtonFrameStyle(tone), false, withSheen);
                if (!withSheen)
                {
                    img.material = null;
                }
                btn.targetGraphic = img;
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.86f, 0.87f, 0.90f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.66f, 0.70f, 0.76f, 0.90f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            Color textCol = GetButtonTextColor(tone);
            Transform tr = btn.transform;
            for (int i = 0; i < tr.childCount; i++)
            {
                Text childText = tr.GetChild(i).GetComponent<Text>();
                if (childText != null)
                {
                    childText.color = textCol;
                }
            }
        }

        public static Outline EnsureSubtleOutline(GameObject target, Color outlineColor, float distance = 1.4f)
        {
            if (target == null) return null;
            Outline ol = target.GetComponent<Outline>() ?? target.AddComponent<Outline>();
            ol.effectColor = outlineColor;
            ol.effectDistance = new Vector2(distance, -distance);
            return ol;
        }

        /// <summary>
        /// Chuẩn hóa đồng bộ thang 5 cấp cỡ chữ toàn game (tham chiếu 1920x1080, hiển thị rõ nét trên điện thoại 2340x1080).
        /// </summary>
        public static void ApplyTypographyTier(Text text, TypographyTier tier, bool addDarkOutline = false)
        {
            if (text == null) return;

            int minSize;
            int maxSize;
            int baseSize;
            FontStyle style;
            bool forceOutline;
            float outlineDist;

            switch (tier)
            {
                case TypographyTier.Tier1_ModalHeader:
                    minSize = 22;
                    maxSize = 28;
                    baseSize = 26;
                    style = FontStyle.Bold;
                    forceOutline = true;
                    outlineDist = 1.4f;
                    break;

                case TypographyTier.Tier2_SubHeaderMetric:
                    minSize = 17;
                    maxSize = 22;
                    baseSize = 20;
                    style = FontStyle.Bold;
                    forceOutline = true;
                    outlineDist = 1.2f;
                    break;

                case TypographyTier.Tier3_ButtonAndCardTitle:
                    minSize = 14;
                    maxSize = 18;
                    baseSize = 16;
                    style = FontStyle.Bold;
                    forceOutline = false;
                    outlineDist = 1.2f;
                    break;

                case TypographyTier.Tier4_BodyAndLog:
                    minSize = 13;
                    maxSize = 16;
                    baseSize = 15;
                    style = FontStyle.Normal;
                    forceOutline = false;
                    outlineDist = 1.0f;
                    break;

                case TypographyTier.Tier5_CellMicroLabel:
                default:
                    minSize = 11;
                    maxSize = 14;
                    baseSize = 13;
                    style = FontStyle.Bold;
                    forceOutline = true;
                    outlineDist = 1.1f;
                    break;
            }

            text.fontSize = baseSize;
            text.fontStyle = style;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = maxSize;

            if ((forceOutline || addDarkOutline) && IsLightTextColor(text.color))
            {
                EnsureSubtleOutline(text.gameObject, new Color(0f, 0f, 0f, 0.92f), outlineDist);
            }
        }

        public static void ApplyTypographyRange(
            Text text,
            int minSize,
            int maxSize,
            FontStyle style,
            bool addDarkOutline = false,
            float outlineDist = 1.1f)
        {
            if (text == null) return;
            int clampedMin = Mathf.Max(11, minSize);
            int clampedMax = Mathf.Max(clampedMin, maxSize);
            text.fontSize = clampedMax;
            text.fontStyle = style;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = clampedMin;
            text.resizeTextMaxSize = clampedMax;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;

            if (addDarkOutline && IsLightTextColor(text.color))
            {
                EnsureSubtleOutline(text.gameObject, new Color(0f, 0f, 0f, 0.92f), outlineDist);
            }
        }

        private static bool IsLightTextColor(Color c)
        {
            float luminance = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            return luminance >= 0.35f;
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
                    // Primary CTA dịu mắt: #D4A24C -> #B88635, viền #E8C57B (đi cùng chữ đậm tối #121722)
                    borderCol = new Color(0.910f, 0.773f, 0.482f, 0.98f);
                    innerHighlight = new Color(0.965f, 0.875f, 0.651f, 0.45f);
                    topFill = new Color(0.831f, 0.635f, 0.298f, 0.98f);
                    bottomFill = new Color(0.722f, 0.525f, 0.208f, 0.98f);
                    cornerCut = 9;
                    break;

                case DarkFantasyFrameStyle.SecondaryButton:
                case DarkFantasyFrameStyle.ArcaneBlueButton:
                    // Secondary dịu mắt: #243247 -> #1B2638, viền #4A6285 (chữ #EEF2F7)
                    borderCol = new Color(0.290f, 0.384f, 0.522f, 0.95f);
                    innerHighlight = new Color(0.451f, 0.565f, 0.722f, 0.28f);
                    topFill = new Color(0.141f, 0.196f, 0.278f, 0.98f);
                    bottomFill = new Color(0.106f, 0.149f, 0.220f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.CrimsonButton:
                    // Danger / Close đỏ rượu trầm: #8F2D36 -> #6E2028, viền #C25B64 (chữ #FFF5F5)
                    borderCol = new Color(0.761f, 0.357f, 0.392f, 0.95f);
                    innerHighlight = new Color(0.878f, 0.557f, 0.584f, 0.28f);
                    topFill = new Color(0.561f, 0.176f, 0.212f, 0.98f);
                    bottomFill = new Color(0.431f, 0.125f, 0.157f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.EmeraldButton:
                    // Positive xanh ngọc trầm: #236B5E -> #1A5248, viền #499E8E (chữ #F2F7F5)
                    borderCol = new Color(0.286f, 0.620f, 0.557f, 0.95f);
                    innerHighlight = new Color(0.490f, 0.780f, 0.722f, 0.28f);
                    topFill = new Color(0.137f, 0.420f, 0.369f, 0.98f);
                    bottomFill = new Color(0.102f, 0.322f, 0.282f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.DisabledButton:
                    // Disabled tách biên rõ ràng: #1D232E (a=0.90), viền #323B4B (chữ #7E8B9E)
                    borderCol = new Color(0.196f, 0.231f, 0.294f, 0.92f);
                    innerHighlight = new Color(0.267f, 0.314f, 0.400f, 0.20f);
                    topFill = new Color(0.114f, 0.137f, 0.180f, 0.90f);
                    bottomFill = new Color(0.090f, 0.110f, 0.149f, 0.90f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.SurfaceCardPanel:
                    // Surface Tầng 3 (Card / Row): #1B2434 (a=0.96), viền #3C4D6B (a=0.85)
                    borderCol = ColorSurfaceCardBorder;
                    innerHighlight = new Color(0.345f, 0.439f, 0.588f, 0.22f);
                    topFill = ColorSurfaceCard;
                    bottomFill = new Color(0.082f, 0.114f, 0.169f, 0.96f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.HeroCardFrame:
                    borderCol = new Color(0.620f, 0.525f, 0.318f, 0.92f);
                    innerHighlight = new Color(0.420f, 0.580f, 0.780f, 0.24f);
                    topFill = new Color(0.125f, 0.169f, 0.247f, 0.96f);
                    bottomFill = new Color(0.075f, 0.102f, 0.157f, 0.98f);
                    cornerCut = 9;
                    break;

                case DarkFantasyFrameStyle.TacticalCardFrame:
                    borderCol = new Color(0.510f, 0.412f, 0.678f, 0.92f);
                    innerHighlight = new Color(0.680f, 0.580f, 0.840f, 0.24f);
                    topFill = new Color(0.145f, 0.122f, 0.212f, 0.96f);
                    bottomFill = new Color(0.086f, 0.071f, 0.137f, 0.98f);
                    cornerCut = 9;
                    break;

                case DarkFantasyFrameStyle.DialogueBarFrame:
                    borderCol = new Color(0.635f, 0.529f, 0.302f, 0.94f);
                    innerHighlight = new Color(0.820f, 0.730f, 0.490f, 0.30f);
                    topFill = ColorSurfacePanelTop;
                    bottomFill = ColorSurfacePanelBottom;
                    cornerCut = 10;
                    break;

                case DarkFantasyFrameStyle.SpeakerBadgeFrame:
                    borderCol = new Color(0.761f, 0.624f, 0.333f, 0.95f);
                    innerHighlight = new Color(0.882f, 0.788f, 0.549f, 0.35f);
                    topFill = new Color(0.125f, 0.169f, 0.247f, 0.98f);
                    bottomFill = new Color(0.082f, 0.114f, 0.173f, 0.98f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.GridSlotFrame:
                    borderCol = new Color(0.247f, 0.337f, 0.467f, 0.80f);
                    innerHighlight = new Color(0.412f, 0.545f, 0.722f, 0.22f);
                    topFill = new Color(0.094f, 0.129f, 0.192f, 0.92f);
                    bottomFill = new Color(0.063f, 0.090f, 0.141f, 0.95f);
                    cornerCut = 8;
                    break;

                case DarkFantasyFrameStyle.NeutralTintableFrame:
                    borderCol = new Color(1.00f, 1.00f, 1.00f, 1.00f);
                    innerHighlight = new Color(1.00f, 1.00f, 1.00f, 0.30f);
                    topFill = new Color(0.95f, 0.96f, 0.98f, 0.96f);
                    bottomFill = new Color(0.78f, 0.80f, 0.85f, 0.98f);
                    cornerCut = 8;
                    break;

                default: // ObsidianPanel — Surface Tầng 2 dịu mắt: #131A26 -> #0E141F (a=0.96), viền #33415C (a=0.90)
                    borderCol = ColorSurfacePanelBorder;
                    innerHighlight = new Color(0.306f, 0.392f, 0.541f, 0.24f);
                    topFill = ColorSurfacePanelTop;
                    bottomFill = ColorSurfacePanelBottom;
                    cornerCut = 10;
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
