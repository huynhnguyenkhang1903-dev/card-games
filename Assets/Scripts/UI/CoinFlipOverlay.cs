using System;
using System.Collections;
using Antigravity.UI;
using Aurelia.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Aurelia.UnityClient
{
    /// <summary>
    /// Overlay hiệu ứng tung đồng xu chọn phe Light (Ánh Sáng) vs Shadow (Bóng Tối) trước khi vào trận PvP.
    /// Tự khởi tạo Canvas nên không cần gắn prefab thủ công trên Scene.
    /// </summary>
    public class CoinFlipOverlay : MonoBehaviour
    {
        private static CoinFlipOverlay activeInstance;

        private Canvas overlayCanvas;
        private Image backdropImage;
        private RectTransform coinRoot;
        private Image coinOuterRing;
        private Image coinFace;
        private Image coinEmblem;
        private Text coinSymbolText;
        private Text coinSubLabelText;
        private Text titleText;
        private Text resultBannerText;
        private Text versusText;
        private Sprite circleSprite;

        private bool isPlaying;

        private static readonly Color LightGoldPrimary = new Color(1.0f, 0.84f, 0.28f, 1.0f);
        private static readonly Color LightGoldDeep = new Color(0.80f, 0.56f, 0.12f, 1.0f);
        private static readonly Color LightCreamText = new Color(0.32f, 0.20f, 0.04f, 1.0f);
        private static readonly Color LightBannerColor = new Color(1.0f, 0.90f, 0.42f, 1.0f);

        private static readonly Color ShadowVioletPrimary = new Color(0.42f, 0.20f, 0.68f, 1.0f);
        private static readonly Color ShadowAbyssDeep = new Color(0.14f, 0.07f, 0.24f, 1.0f);
        private static readonly Color ShadowTextColor = new Color(0.92f, 0.80f, 1.0f, 1.0f);
        private static readonly Color ShadowBannerColor = new Color(0.78f, 0.48f, 1.0f, 1.0f);

        public static void Show(
            PvpFaction localFaction,
            string localPlayerName,
            string opponentPlayerName,
            Action onCompleted)
        {
            if (activeInstance != null)
            {
                Destroy(activeInstance.gameObject);
                activeInstance = null;
            }

            GameObject go = new GameObject("LightShadowCoinFlipOverlay");
            DontDestroyOnLoad(go);
            activeInstance = go.AddComponent<CoinFlipOverlay>();
            activeInstance.BuildUi();
            activeInstance.StartCoroutine(activeInstance.PlayFlipRoutine(
                localFaction,
                string.IsNullOrWhiteSpace(localPlayerName) ? "Bạn" : localPlayerName.Trim(),
                string.IsNullOrWhiteSpace(opponentPlayerName) ? "Đối thủ" : opponentPlayerName.Trim(),
                onCompleted));
        }

        private void OnDestroy()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }
            if (circleSprite != null)
            {
                Texture2D tex = circleSprite.texture;
                Destroy(circleSprite);
                if (tex != null) Destroy(tex);
                circleSprite = null;
            }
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

            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 24);
        }

        private void BuildUi()
        {
            circleSprite = CreateSmoothCircleSprite(256);

            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 950;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            Font uiFont = ResolveLiberationFont();

            // Nền mờ toàn màn hình (#060911)
            GameObject bgObj = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(transform, false);
            RectTransform bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            backdropImage = bgObj.GetComponent<Image>();
            backdropImage.color = new Color(
                AureliaGraphicsUpgrader.ColorBackdropModal.r,
                AureliaGraphicsUpgrader.ColorBackdropModal.g,
                AureliaGraphicsUpgrader.ColorBackdropModal.b,
                0.0f);

            // Tiêu đề trên (hạ 44 -> 30pt cân đối theo thang chữ)
            titleText = CreateUiText("TitleText", bgObj.transform, uiFont, 30, FontStyle.Bold,
                AureliaGraphicsUpgrader.ColorTextAccentGold,
                new Vector2(0.10f, 0.78f), new Vector2(0.90f, 0.90f));
            AureliaGraphicsUpgrader.ApplyTypographyRange(titleText, 22, 30, FontStyle.Bold, true, 1.4f);
            titleText.text = "LIGHT & SHADOW — TUNG ĐỒNG XU CHỌN PHE";

            // Tên 2 người chơi
            versusText = CreateUiText("VersusText", bgObj.transform, uiFont, 22, FontStyle.Normal,
                AureliaGraphicsUpgrader.ColorTextSecondary,
                new Vector2(0.12f, 0.70f), new Vector2(0.88f, 0.78f));
            AureliaGraphicsUpgrader.ApplyTypographyRange(versusText, 16, 22, FontStyle.Normal, true, 1.1f);

            // Đồng xu ở giữa
            GameObject coinObj = new GameObject("CoinRoot", typeof(RectTransform));
            coinObj.transform.SetParent(bgObj.transform, false);
            coinRoot = coinObj.GetComponent<RectTransform>();
            coinRoot.anchorMin = new Vector2(0.5f, 0.48f);
            coinRoot.anchorMax = new Vector2(0.5f, 0.48f);
            coinRoot.sizeDelta = new Vector2(300f, 300f);
            coinRoot.anchoredPosition = Vector2.zero;

            GameObject ringObj = new GameObject("CoinOuterRing", typeof(RectTransform), typeof(Image));
            ringObj.transform.SetParent(coinRoot, false);
            RectTransform ringRt = ringObj.GetComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero;
            ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = Vector2.zero;
            ringRt.offsetMax = Vector2.zero;
            coinOuterRing = ringObj.GetComponent<Image>();
            coinOuterRing.sprite = circleSprite;
            coinOuterRing.raycastTarget = false;

            GameObject faceObj = new GameObject("CoinFace", typeof(RectTransform), typeof(Image));
            faceObj.transform.SetParent(coinRoot, false);
            RectTransform faceRt = faceObj.GetComponent<RectTransform>();
            faceRt.anchorMin = new Vector2(0.08f, 0.08f);
            faceRt.anchorMax = new Vector2(0.92f, 0.92f);
            faceRt.offsetMin = Vector2.zero;
            faceRt.offsetMax = Vector2.zero;
            coinFace = faceObj.GetComponent<Image>();
            coinFace.sprite = circleSprite;
            coinFace.raycastTarget = false;

            GameObject emblemObj = new GameObject("CoinEmblem", typeof(RectTransform), typeof(Image));
            emblemObj.transform.SetParent(faceObj.transform, false);
            RectTransform emblemRt = emblemObj.GetComponent<RectTransform>();
            emblemRt.anchorMin = new Vector2(0.16f, 0.16f);
            emblemRt.anchorMax = new Vector2(0.84f, 0.84f);
            emblemRt.offsetMin = Vector2.zero;
            emblemRt.offsetMax = Vector2.zero;
            coinEmblem = emblemObj.GetComponent<Image>();
            coinEmblem.sprite = circleSprite;
            coinEmblem.raycastTarget = false;

            coinSymbolText = CreateUiText("CoinSymbol", faceObj.transform, uiFont, 54, FontStyle.Bold,
                LightCreamText, new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.84f));
            AureliaGraphicsUpgrader.ApplyTypographyRange(coinSymbolText, 36, 54, FontStyle.Bold, true, 1.4f);

            coinSubLabelText = CreateUiText("CoinSubLabel", faceObj.transform, uiFont, 22, FontStyle.Bold,
                LightCreamText, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.36f));
            AureliaGraphicsUpgrader.ApplyTypographyRange(coinSubLabelText, 16, 22, FontStyle.Bold, true, 1.2f);

            // Banner kết quả phía dưới (hạ 38 -> 26pt)
            resultBannerText = CreateUiText("ResultBanner", bgObj.transform, uiFont, 26, FontStyle.Bold,
                Color.white, new Vector2(0.08f, 0.10f), new Vector2(0.92f, 0.28f));
            AureliaGraphicsUpgrader.ApplyTypographyRange(resultBannerText, 18, 26, FontStyle.Bold, true, 1.3f);
            resultBannerText.text = "Đang tung đồng xu...";

            ApplyCoinVisual(PvpFaction.Light);
        }

        private IEnumerator PlayFlipRoutine(
            PvpFaction targetFaction,
            string localPlayerName,
            string opponentPlayerName,
            Action onCompleted)
        {
            if (isPlaying) yield break;
            isPlaying = true;

            versusText.text = $"{localPlayerName}   VS   {opponentPlayerName}";
            ProceduralAudioManager audio = ProceduralAudioManager.EnsureExists();

            // Fade nền vào nhanh
            float fadeDuration = 0.22f;
            float fadeElapsed = 0f;
            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(fadeElapsed / fadeDuration);
                backdropImage.color = new Color(
                    AureliaGraphicsUpgrader.ColorBackdropModal.r,
                    AureliaGraphicsUpgrader.ColorBackdropModal.g,
                    AureliaGraphicsUpgrader.ColorBackdropModal.b,
                    Mathf.Lerp(0f, AureliaGraphicsUpgrader.ColorBackdropModal.a, t));
                yield return null;
            }

            audio?.PlaySfx(GameSfxKind.UiClick);

            // Số nửa vòng xoay (mỗi π là lật sang mặt còn lại)
            // Chọn số lẻ/chẵn sao cho góc kết thúc (totalHalfTurns * PI) dừng đúng mặt targetFaction
            int baseHalfTurns = 10; // 5 vòng đầy đủ
            bool endIsShadow = targetFaction == PvpFaction.Shadow;
            int totalHalfTurns = endIsShadow ? baseHalfTurns + 1 : baseHalfTurns;
            float totalAngle = totalHalfTurns * Mathf.PI;

            float flipDuration = 2.0f;
            float elapsed = 0f;
            int lastHalfTurnIndex = 0;

            while (elapsed < flipDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / flipDuration);

                // Ease-out cubic: xoay nhanh lúc đầu, chậm dần trước khi dừng
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                float angle = totalAngle * eased;
                float cosVal = Mathf.Cos(angle);

                // Xác định đang ở mặt nào để đổi sprite/màu khi cos đi qua 0
                int halfTurnIndex = Mathf.FloorToInt((angle + Mathf.PI * 0.5f) / Mathf.PI);
                if (halfTurnIndex != lastHalfTurnIndex)
                {
                    lastHalfTurnIndex = halfTurnIndex;
                    bool showingShadow = (halfTurnIndex % 2) != 0;
                    ApplyCoinVisual(showingShadow ? PvpFaction.Shadow : PvpFaction.Light);
                }

                // Co giãn X giả lập xoay 3D quanh trục Y + thêm độ dày tối thiểu 0.06
                float scaleX = Mathf.Max(0.06f, Mathf.Abs(cosVal));
                float bounceHeight = Mathf.Sin(progress * Mathf.PI) * 190f;
                float popScale = 1f + Mathf.Sin(progress * Mathf.PI) * 0.22f;

                coinRoot.anchoredPosition = new Vector2(0f, bounceHeight);
                coinRoot.localScale = new Vector3(scaleX * popScale, popScale, 1f);
                coinRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(progress * Mathf.PI * 2f) * 8f);

                yield return null;
            }

            // Chốt cứng đúng mặt phe từ MasterClient
            ApplyCoinVisual(targetFaction);
            coinRoot.anchoredPosition = Vector2.zero;
            coinRoot.localRotation = Quaternion.identity;
            coinRoot.localScale = Vector3.one;

            audio?.PlaySfx(GameSfxKind.UiClick);

            bool isLight = targetFaction == PvpFaction.Light;
            string myFactionTitle = isLight ? "PHE ÁNH SÁNG (TƯỚNG)" : "PHE BÓNG TỐI (QUÁI VẬT)";
            string oppFactionTitle = isLight ? "PHE BÓNG TỐI" : "PHE ÁNH SÁNG";

            resultBannerText.color = isLight ? LightBannerColor : ShadowBannerColor;
            resultBannerText.text = $"BẠN THUỘC {myFactionTitle}\nĐối thủ ({opponentPlayerName}): {oppFactionTitle}";
            versusText.text = $"{localPlayerName} ({(isLight ? "Ánh Sáng" : "Bóng Tối")})   VS   {opponentPlayerName} ({(isLight ? "Bóng Tối" : "Ánh Sáng")})";

            // Nhịp phóng nhẹ khi lộ diện kết quả
            float settleDuration = 0.35f;
            float settleElapsed = 0f;
            while (settleElapsed < settleDuration)
            {
                settleElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(settleElapsed / settleDuration);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.18f;
                coinRoot.localScale = new Vector3(pulse, pulse, 1f);
                yield return null;
            }
            coinRoot.localScale = Vector3.one;

            // Giữ kết quả trên màn hình để 2 người chơi đọc rõ phe
            yield return new WaitForSecondsRealtime(1.35f);

            onCompleted?.Invoke();

            yield return new WaitForSecondsRealtime(0.25f);
            Destroy(gameObject);
        }

        private void ApplyCoinVisual(PvpFaction faction)
        {
            if (faction == PvpFaction.Light)
            {
                coinOuterRing.color = new Color(1.0f, 0.94f, 0.62f, 1.0f);
                coinFace.color = LightGoldPrimary;
                coinEmblem.color = LightGoldDeep;
                coinSymbolText.color = LightCreamText;
                coinSubLabelText.color = LightCreamText;
                coinSymbolText.text = "☀";
                coinSubLabelText.text = "LIGHT";
            }
            else
            {
                coinOuterRing.color = new Color(0.76f, 0.50f, 1.0f, 1.0f);
                coinFace.color = ShadowVioletPrimary;
                coinEmblem.color = ShadowAbyssDeep;
                coinSymbolText.color = ShadowTextColor;
                coinSubLabelText.color = ShadowTextColor;
                coinSymbolText.text = "☾";
                coinSubLabelText.text = "SHADOW";
            }
        }

        private static Text CreateUiText(
            string objName,
            Transform parent,
            Font font,
            int fontSize,
            FontStyle style,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            GameObject obj = new GameObject(objName, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = obj.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static Sprite CreateSmoothCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float radius = size * 0.5f;
            Vector2 center = new Vector2(radius, radius);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = Mathf.Clamp01(radius - dist);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
