using System;
using System.Collections;
using Antigravity.UI;
using Aurelia.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Vòng quay ngẫu nhiên chọn phe Ánh Sáng vs Bóng Tối (dựng 100% runtime trong SafeAreaContainer).
    /// Tái sử dụng cho cả Phòng Đấu với Máy (Gói A) và PvP 2 máy qua Photon PUN 2 (Gói B).
    /// </summary>
    public class FactionWheelOverlay : MonoBehaviour
    {
        private static FactionWheelOverlay activeInstance;

        private const int SegmentCount = 6; // 3 cung Ánh Sáng (0,2,4) xen kẽ 3 cung Bóng Tối (1,3,5)
        private const float SegmentDegrees = 360f / SegmentCount;
        private const float SpinDurationSeconds = 3.2f;
        private const int MinFullRotations = 5;
        private const float AutoProceedDelaySeconds = 1.2f;

        private static readonly Color LightWedgeOuter = new Color(0.831f, 0.635f, 0.298f, 1.00f);  // #D4A24C
        private static readonly Color LightWedgeInner = new Color(0.722f, 0.525f, 0.208f, 1.00f);  // #B88635
        private static readonly Color ShadowWedgeOuter = new Color(0.420f, 0.176f, 0.361f, 1.00f); // #6B2D5C
        private static readonly Color ShadowWedgeInner = new Color(0.561f, 0.176f, 0.212f, 1.00f); // #8F2D36
        private static readonly Color RimGoldColor = new Color(0.910f, 0.773f, 0.482f, 1.00f);     // #E8C57B
        private static readonly Color SpokeDarkColor = new Color(0.075f, 0.098f, 0.145f, 1.00f);   // #131925
        private static readonly Color HubFillColor = new Color(0.094f, 0.125f, 0.188f, 1.00f);     // #182030
        private static readonly Color ShadowBannerText = new Color(0.920f, 0.720f, 0.900f, 1.00f);

        private RectTransform wheelDiskRt;
        private Text subtitleText;
        private Text resultHeadlineText;
        private Text resultPassiveText;
        private Button proceedButton;
        private Button cancelButton;

        private Texture2D wheelTexture;
        private Sprite wheelSprite;
        private Texture2D pointerTexture;
        private Sprite pointerSprite;

        private Action onCompletedCallback;
        private Action onCancelCallback;
        private bool isSpinning;
        private bool isFinished;
        private bool hasDispatchedComplete;

        public static bool IsOpen => activeInstance != null;
        public static bool IsSpinning => activeInstance != null && activeInstance.isSpinning;

        public static void ShowAndSpin(
            PvpFaction targetLocalFaction,
            string opponentLabel,
            Action onCompleted,
            Action onCancelOptional = null,
            int spinSeed = 0)
        {
            Close();

            Transform parentContainer = ResolveSafeAreaContainer(out bool createdDedicatedCanvas);
            GameObject rootObj = new GameObject("FactionWheelOverlay", typeof(RectTransform));
            rootObj.transform.SetParent(parentContainer, false);

            RectTransform rootRt = rootObj.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootObj.transform.SetAsLastSibling();

            activeInstance = rootObj.AddComponent<FactionWheelOverlay>();
            activeInstance.onCompletedCallback = onCompleted;
            activeInstance.onCancelCallback = onCancelOptional;
            activeInstance.BuildUi(string.IsNullOrWhiteSpace(opponentLabel) ? "Đối thủ" : opponentLabel.Trim(), onCancelOptional != null);

            if (createdDedicatedCanvas)
            {
                DontDestroyOnLoad(parentContainer.gameObject);
            }

            activeInstance.StartCoroutine(activeInstance.SpinRoutine(
                targetLocalFaction,
                string.IsNullOrWhiteSpace(opponentLabel) ? "Đối thủ" : opponentLabel.Trim(),
                spinSeed));
        }

        public static void Close()
        {
            if (activeInstance == null) return;
            GameObject toDestroy = activeInstance.gameObject;
            Transform parent = toDestroy.transform.parent;
            activeInstance = null;
            Destroy(toDestroy);

            if (parent != null && parent.name == "FactionWheelFallbackCanvas")
            {
                Destroy(parent.gameObject);
            }
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }
            if (wheelSprite != null) Destroy(wheelSprite);
            if (wheelTexture != null) Destroy(wheelTexture);
            if (pointerSprite != null) Destroy(pointerSprite);
            if (pointerTexture != null) Destroy(pointerTexture);
            wheelSprite = null;
            wheelTexture = null;
            pointerSprite = null;
            pointerTexture = null;
        }

        private static Transform ResolveSafeAreaContainer(out bool createdDedicatedCanvas)
        {
            createdDedicatedCanvas = false;
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            Canvas bestCanvas = null;
            int highestOrder = int.MinValue;

            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (c == null || !c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                if (c.sortingOrder >= highestOrder)
                {
                    highestOrder = c.sortingOrder;
                    bestCanvas = c;
                }
            }

            if (bestCanvas != null)
            {
                Transform safe = bestCanvas.transform.Find("SafeAreaContainer")
                    ?? bestCanvas.transform.Find("SafeAreaRoot")
                    ?? bestCanvas.transform;
                return safe;
            }

            createdDedicatedCanvas = true;
            GameObject canvasGo = new GameObject("FactionWheelFallbackCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas fallbackCanvas = canvasGo.GetComponent<Canvas>();
            fallbackCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fallbackCanvas.sortingOrder = 955;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvasGo.transform;
        }

        private static Font ResolveLiberationFont()
        {
            Font loaded = Resources.Load<Font>("Fonts/LiberationSans") ?? Resources.Load<Font>("LiberationSans");
            if (loaded != null) return loaded;

            Font[] loadedFonts = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < loadedFonts.Length; i++)
            {
                if (loadedFonts[i] != null && loadedFonts[i].name.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return loadedFonts[i];
                }
            }

            Text existingText = FindAnyObjectByType<Text>();
            if (existingText != null && existingText.font != null)
            {
                return existingText.font;
            }

            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 22);
        }

        private void BuildUi(string opponentLabel, bool showCancel)
        {
            Font uiFont = ResolveLiberationFont();

            // Backdrop mờ #060911 alpha 0.86
            GameObject bgObj = CreateRect("Backdrop", transform, Vector2.zero, Vector2.one);
            Image backdropImage = bgObj.AddComponent<Image>();
            backdropImage.color = AureliaGraphicsUpgrader.ColorBackdropModal;
            backdropImage.raycastTarget = true;

            // Khung trung tâm ObsidianPanel dịu mắt
            GameObject winObj = CreateRect("WheelWindow", bgObj.transform, new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.94f));
            Image winImg = winObj.AddComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(winImg, DarkFantasyFrameStyle.ObsidianPanel);

            // Tiêu đề trên
            Text titleText = CreateText("TitleText", winObj.transform, uiFont, 28, AureliaGraphicsUpgrader.ColorTextAccentGold,
                new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
            titleText.alignment = TextAnchor.MiddleCenter;
            AureliaGraphicsUpgrader.ApplyTypographyTier(titleText, TypographyTier.Tier1_ModalHeader, true);
            titleText.text = "VÒNG QUAY CHỌN PHE — ÁNH SÁNG vs BÓNG TỐI";

            subtitleText = CreateText("SubtitleText", winObj.transform, uiFont, 18, AureliaGraphicsUpgrader.ColorTextSecondary,
                new Vector2(0.06f, 0.81f), new Vector2(0.94f, 0.88f));
            subtitleText.alignment = TextAnchor.MiddleCenter;
            AureliaGraphicsUpgrader.ApplyTypographyRange(subtitleText, 14, 18, FontStyle.Normal, false);
            subtitleText.text = $"Đối thủ: {opponentLabel}  |  Đang quay ngẫu nhiên phân chia 2 phe bất đối xứng...";

            // Vùng chứa đĩa vòng quay ở giữa
            GameObject wheelStage = CreateRect("WheelStage", winObj.transform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f));
            RectTransform stageRt = wheelStage.GetComponent<RectTransform>();
            stageRt.sizeDelta = new Vector2(400f, 400f);
            stageRt.anchoredPosition = Vector2.zero;

            // Hào quang nhẹ phía sau đĩa
            GameObject glowObj = CreateRect("WheelGlow", wheelStage.transform, new Vector2(-0.08f, -0.08f), new Vector2(1.08f, 1.08f));
            Image glowImg = glowObj.AddComponent<Image>();
            glowImg.sprite = AureliaGraphicsUpgrader.GetSoftGlowSprite();
            glowImg.color = new Color(0.831f, 0.635f, 0.298f, 0.24f);
            glowImg.raycastTarget = false;

            // Đĩa vòng quay 6 cung xen kẽ (procedural Texture2D)
            wheelSprite = CreateSixSegmentWheelSprite(512);
            GameObject diskObj = CreateRect("WheelDisk", wheelStage.transform, Vector2.zero, Vector2.one);
            wheelDiskRt = diskObj.GetComponent<RectTransform>();
            Image diskImg = diskObj.AddComponent<Image>();
            diskImg.sprite = wheelSprite;
            diskImg.preserveAspect = true;
            diskImg.raycastTarget = false;

            // Nhãn 6 cung xoay cùng đĩa (0 ký tự thiếu glyph)
            const float labelRadius = 128f;
            for (int k = 0; k < SegmentCount; k++)
            {
                bool isLight = (k % 2) == 0;
                float degCW = k * SegmentDegrees + SegmentDegrees * 0.5f;
                float rad = degCW * Mathf.Deg2Rad;

                GameObject segLblObj = new GameObject($"SegmentLabel_{k}", typeof(RectTransform), typeof(Text));
                segLblObj.transform.SetParent(wheelDiskRt, false);
                RectTransform lrt = segLblObj.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.5f, 0.5f);
                lrt.anchorMax = new Vector2(0.5f, 0.5f);
                lrt.sizeDelta = new Vector2(124f, 44f);
                lrt.anchoredPosition = new Vector2(Mathf.Sin(rad) * labelRadius, Mathf.Cos(rad) * labelRadius);
                lrt.localRotation = Quaternion.Euler(0f, 0f, -degCW);

                Text segTxt = segLblObj.GetComponent<Text>();
                segTxt.font = uiFont;
                segTxt.alignment = TextAnchor.MiddleCenter;
                segTxt.text = isLight ? "ÁNH SÁNG" : "BÓNG TỐI";
                segTxt.color = isLight ? AureliaGraphicsUpgrader.ColorTextOnPrimary : AureliaGraphicsUpgrader.ColorTextPrimary;
                AureliaGraphicsUpgrader.ApplyTypographyRange(segTxt, 13, 17, FontStyle.Bold, !isLight, 1.2f);
                segTxt.raycastTarget = false;
            }

            // Tâm đĩa (Hub text tĩnh không xoay)
            GameObject hubTextObj = CreateRect("HubCenterText", wheelStage.transform, new Vector2(0.39f, 0.39f), new Vector2(0.61f, 0.61f));
            Text hubTxt = hubTextObj.AddComponent<Text>();
            hubTxt.font = uiFont;
            hubTxt.alignment = TextAnchor.MiddleCenter;
            hubTxt.color = AureliaGraphicsUpgrader.ColorTextAccentGold;
            hubTxt.text = "PHE";
            AureliaGraphicsUpgrader.ApplyTypographyRange(hubTxt, 15, 20, FontStyle.Bold, true, 1.2f);
            hubTxt.raycastTarget = false;

            // Kim chỉ đỉnh 12 giờ (procedural)
            pointerSprite = CreatePointerSprite(96);
            GameObject pointerObj = new GameObject("TopPointer", typeof(RectTransform), typeof(Image));
            pointerObj.transform.SetParent(wheelStage.transform, false);
            RectTransform ptrRt = pointerObj.GetComponent<RectTransform>();
            ptrRt.anchorMin = new Vector2(0.5f, 1.0f);
            ptrRt.anchorMax = new Vector2(0.5f, 1.0f);
            ptrRt.pivot = new Vector2(0.5f, 0.5f);
            ptrRt.sizeDelta = new Vector2(54f, 62f);
            ptrRt.anchoredPosition = new Vector2(0f, 10f);
            Image ptrImg = pointerObj.GetComponent<Image>();
            ptrImg.sprite = pointerSprite;
            ptrImg.preserveAspect = true;
            ptrImg.raycastTarget = false;

            // Banner công bố kết quả phía dưới
            GameObject resultBox = CreateRect("ResultBox", winObj.transform, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.27f));
            Image resBg = resultBox.AddComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(resBg, DarkFantasyFrameStyle.SurfaceCardPanel);

            resultHeadlineText = CreateText("ResultHeadline", resultBox.transform, uiFont, 22, AureliaGraphicsUpgrader.ColorTextPrimary,
                new Vector2(0.03f, 0.50f), new Vector2(0.97f, 0.94f));
            resultHeadlineText.alignment = TextAnchor.MiddleCenter;
            AureliaGraphicsUpgrader.ApplyTypographyRange(resultHeadlineText, 16, 22, FontStyle.Bold, true, 1.2f);
            resultHeadlineText.text = "Đang quay chọn Phe Ánh Sáng / Bóng Tối...";

            resultPassiveText = CreateText("ResultPassive", resultBox.transform, uiFont, 15, AureliaGraphicsUpgrader.ColorTextSecondary,
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.50f));
            resultPassiveText.alignment = TextAnchor.MiddleCenter;
            AureliaGraphicsUpgrader.ApplyTypographyRange(resultPassiveText, 13, 15, FontStyle.Normal, false);
            resultPassiveText.text = "Mỗi bên sẽ nhận kho tướng và 4 Thẻ Sức Mạnh đặc trưng của phe quay trúng.";

            // Hàng nút đáy
            if (showCancel)
            {
                cancelButton = CreateButton("BtnCancelSpin", winObj.transform, uiFont, "HỦY",
                    new Vector2(0.06f, 0.03f), new Vector2(0.28f, 0.11f), ButtonTone.Danger);
                cancelButton.onClick.AddListener(OnCancelClicked);
            }

            proceedButton = CreateButton("BtnProceedPrep", winObj.transform, uiFont, "CHỌN ĐỘI HÌNH",
                showCancel ? new Vector2(0.32f, 0.03f) : new Vector2(0.28f, 0.03f),
                showCancel ? new Vector2(0.94f, 0.11f) : new Vector2(0.72f, 0.11f),
                ButtonTone.Primary);
            proceedButton.onClick.AddListener(TriggerCompleteOnce);
            proceedButton.gameObject.SetActive(false);
        }

        private IEnumerator SpinRoutine(PvpFaction targetFaction, string opponentLabel, int spinSeed)
        {
            isSpinning = true;
            isFinished = false;
            hasDispatchedComplete = false;

            ProceduralAudioManager audio = ProceduralAudioManager.EnsureExists();
            audio?.PlaySfx(GameSfxKind.UiClick);

            // Chọn tất định 1 trong 3 cung thuộc targetFaction (Light: 0,2,4; Shadow: 1,3,5)
            int safeSeed = spinSeed != 0 ? spinSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode());
            DeterministicRng rng = new DeterministicRng(safeSeed);
            int wedgePairIdx = rng.NextInt(0, 3); // 0, 1, 2
            int targetSegment = (targetFaction == PvpFaction.Light) ? (wedgePairIdx * 2) : (wedgePairIdx * 2 + 1);

            // Góc dừng chính xác tâm cung targetSegment dưới kim 12 giờ + jitter an toàn trong [-14, +14] độ
            float segmentCenterCW = targetSegment * SegmentDegrees + SegmentDegrees * 0.5f;
            float jitter = (rng.NextFloat() * 28f) - 14f;
            float totalRotation = (MinFullRotations * 360f) + segmentCenterCW + jitter;

            float elapsed = 0f;
            int lastTickIndex = 0;

            while (elapsed < SpinDurationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / SpinDurationSeconds);
                float eased = 1f - Mathf.Pow(1f - t, 3.3f);
                float curAngle = totalRotation * eased;

                if (wheelDiskRt != null)
                {
                    wheelDiskRt.localEulerAngles = new Vector3(0f, 0f, curAngle);
                }

                int tickIndex = Mathf.FloorToInt(curAngle / SegmentDegrees);
                if (tickIndex != lastTickIndex)
                {
                    lastTickIndex = tickIndex;
                    audio?.PlaySfx(GameSfxKind.CardSelect);
                }

                yield return null;
            }

            if (wheelDiskRt != null)
            {
                wheelDiskRt.localEulerAngles = new Vector3(0f, 0f, totalRotation);
            }

            isSpinning = false;
            isFinished = true;
            audio?.PlaySfx(GameSfxKind.Victory);

            bool isLight = targetFaction == PvpFaction.Light;
            string myFactionName = GameCatalog.GetFactionDisplayName(targetFaction);
            PvpFaction oppFaction = isLight ? PvpFaction.Shadow : PvpFaction.Light;
            string oppFactionName = GameCatalog.GetFactionDisplayName(oppFaction);

            if (resultHeadlineText != null)
            {
                resultHeadlineText.color = isLight ? AureliaGraphicsUpgrader.ColorTextAccentGold : ShadowBannerText;
                resultHeadlineText.text = $"BẠN TRÚNG {myFactionName} — ĐỐI THỦ ({opponentLabel}): {oppFactionName}";
            }
            if (resultPassiveText != null)
            {
                resultPassiveText.color = AureliaGraphicsUpgrader.ColorTextPrimary;
                resultPassiveText.text = $"Bị động phe [{GameCatalog.GetFactionPassiveName(targetFaction)}]: {GameCatalog.GetFactionPassiveDescription(targetFaction)}";
            }
            if (subtitleText != null)
            {
                subtitleText.text = isLight
                    ? "Bạn sẽ điều khiển Đội Tướng Ánh Sáng & 4 Thẻ Chiến Thuật Ánh Sáng!"
                    : "Bạn sẽ điều khiển Đội Quân Bóng Tối Ash-Kin & 4 Thẻ Chiến Thuật Bóng Tối!";
            }
            if (proceedButton != null)
            {
                proceedButton.gameObject.SetActive(true);
            }

            float waitElapsed = 0f;
            while (waitElapsed < AutoProceedDelaySeconds && !hasDispatchedComplete)
            {
                waitElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            TriggerCompleteOnce();
        }

        private void TriggerCompleteOnce()
        {
            if (hasDispatchedComplete || !isFinished) return;
            hasDispatchedComplete = true;
            ProceduralAudioManager.EnsureExists()?.PlaySfx(GameSfxKind.UiClick);
            Action cb = onCompletedCallback;
            onCompletedCallback = null;
            onCancelCallback = null;
            Close();
            cb?.Invoke();
        }

        private void OnCancelClicked()
        {
            if (hasDispatchedComplete) return;
            hasDispatchedComplete = true;
            ProceduralAudioManager.EnsureExists()?.PlaySfx(GameSfxKind.UiClick);
            Action cancelCb = onCancelCallback;
            onCompletedCallback = null;
            onCancelCallback = null;
            Close();
            cancelCb?.Invoke();
        }

        private Sprite CreateSixSegmentWheelSprite(int size)
        {
            wheelTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_FactionWheelDisk",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float outerRadius = half - 2f;
            float rimInner = outerRadius * 0.91f;
            float hubRadius = outerRadius * 0.21f;
            float hubBorder = outerRadius * 0.245f;

            for (int y = 0; y < size; y++)
            {
                float dy = y - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > outerRadius + 1f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float edgeAlpha = Mathf.Clamp01(outerRadius + 1f - dist);
                    Color col;

                    if (dist <= hubRadius)
                    {
                        col = HubFillColor;
                    }
                    else if (dist <= hubBorder)
                    {
                        col = RimGoldColor;
                    }
                    else if (dist >= rimInner)
                    {
                        float rimT = (dist - rimInner) / Mathf.Max(1f, outerRadius - rimInner);
                        col = Color.Lerp(SpokeDarkColor, RimGoldColor, Mathf.Sin(rimT * Mathf.PI));
                    }
                    else
                    {
                        float degCW = (Mathf.Atan2(dx, dy) * Mathf.Rad2Deg + 360f) % 360f;
                        int seg = Mathf.FloorToInt(degCW / SegmentDegrees) % SegmentCount;
                        float localDeg = degCW - seg * SegmentDegrees;
                        float distToSpoke = Mathf.Min(localDeg, SegmentDegrees - localDeg) * Mathf.Deg2Rad * dist;

                        if (distToSpoke < 2.6f)
                        {
                            col = SpokeDarkColor;
                        }
                        else
                        {
                            float radialT = Mathf.Clamp01((dist - hubBorder) / Mathf.Max(1f, rimInner - hubBorder));
                            bool isLight = (seg % 2) == 0;
                            col = isLight
                                ? Color.Lerp(LightWedgeInner, LightWedgeOuter, radialT)
                                : Color.Lerp(ShadowWedgeInner, ShadowWedgeOuter, radialT);
                        }
                    }

                    col.a *= edgeAlpha;
                    pixels[y * size + x] = col;
                }
            }

            wheelTexture.SetPixels(pixels);
            wheelTexture.Apply();
            return Sprite.Create(wheelTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private Sprite CreatePointerSprite(int size)
        {
            pointerTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Aurelia_FactionWheelPointer",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0 = bottom tip, 1 = top base
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)(size - 1)) * 2f - 1f; // -1..+1
                    float halfWidthAtV = Mathf.Lerp(0.02f, 0.82f, Mathf.Pow(v, 0.85f));
                    float distOutside = Mathf.Abs(u) - halfWidthAtV;

                    if (v < 0.06f || v > 0.94f || distOutside > 0.04f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    bool isBorder = distOutside > -0.09f || v > 0.86f || v < 0.13f;
                    Color c = isBorder
                        ? SpokeDarkColor
                        : Color.Lerp(LightWedgeOuter, AureliaGraphicsUpgrader.ColorTextAccentGold, 1f - Mathf.Abs(u));
                    c.a = distOutside > 0f ? Mathf.Clamp01(1f - distOutside / 0.04f) : 1f;
                    pixels[y * size + x] = c;
                }
            }

            pointerTexture.SetPixels(pixels);
            pointerTexture.Apply();
            return Sprite.Create(pointerTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static GameObject CreateRect(string objName, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static Text CreateText(string objName, Transform parent, Font font, int size, Color color, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = CreateRect(objName, parent, aMin, aMax);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreateButton(string objName, Transform parent, Font font, string label, Vector2 aMin, Vector2 aMax, ButtonTone tone)
        {
            GameObject go = CreateRect(objName, parent, aMin, aMax);
            go.AddComponent<Image>();
            Button btn = go.AddComponent<Button>();

            Text txt = CreateText("Label", go.transform, font, 18, Color.white, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));
            txt.alignment = TextAnchor.MiddleCenter;
            AureliaGraphicsUpgrader.ApplyTypographyRange(txt, 14, 18, FontStyle.Bold, false);
            txt.text = label;

            AureliaGraphicsUpgrader.ApplyButtonTheme(btn, tone, tone == ButtonTone.Primary);
            return btn;
        }
    }
}
