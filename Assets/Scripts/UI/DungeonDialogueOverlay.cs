using System;
using System.Collections;
using System.Collections.Generic;
using Aurelia.Core;
using Aurelia.UnityClient;
using UnityEngine;
using UnityEngine.UI;

namespace Antigravity.UI
{
    /// <summary>
    /// Hệ thống hội thoại Visual Novel chỉ dùng bên trong Phó Bản (Campaign):
    /// - Làm mờ tối toàn màn hình chiến đấu phía sau bằng nền đen + vignette
    /// - Hiện thanh hội thoại phong cách Dark Fantasy ở đáy màn hình với hiệu ứng gõ chữ
    /// - Nhân vật tương tác lần lượt xuất hiện ở góc Phải trước, sau đó sang góc Trái (làm nổi bật người đang nói, làm mờ người nghe),
    ///   và reset sạch sau mỗi đoạn câu chuyện.
    /// </summary>
    public class DungeonDialogueOverlay : MonoBehaviour
    {
        private GameObject rootObject;
        private CanvasGroup rootCanvasGroup;
        private RectTransform dialogueBarRt;
        private RectTransform speakerBadgeRt;
        private Image speakerBadgeBg;
        private Text stageHeaderText;
        private Text speakerNameText;
        private Text bodyText;
        private Text promptText;
        private Button continueClickArea;
        private Button skipButton;

        private RectTransform rightPortraitRt;
        private Image rightPortraitImg;
        private Image rightGlowImg;
        private RectTransform leftPortraitRt;
        private Image leftPortraitImg;
        private Image leftGlowImg;

        private Font uiFont;
        private readonly List<DialogueLineDto> queue = new List<DialogueLineDto>();
        private Action onSequenceCompleted;

        private string rightSpeakerKey = string.Empty;
        private string leftSpeakerKey = string.Empty;
        private bool nextNewSpeakerOnRight = true;
        private bool activeSideIsRight = true;

        private string currentFullLine = string.Empty;
        private bool isTyping;
        private bool isClosing;
        private bool isLastLine;
        private Coroutine fadeCoroutine;
        private Coroutine typewriterCoroutine;
        private Coroutine rightAnimCoroutine;
        private Coroutine leftAnimCoroutine;

        private static readonly Vector2 RightBaseAnchorPos = Vector2.zero;
        private static readonly Vector2 LeftBaseAnchorPos = Vector2.zero;

        public bool IsOpen => rootObject != null && rootObject.activeSelf;

        public void Initialize(Font preferredFont)
        {
            uiFont = preferredFont != null ? preferredFont : ResolveFallbackLiberationFont();
            EnsureBuilt();
            if (rootObject != null) rootObject.SetActive(false);
        }

        private static Font ResolveFallbackLiberationFont()
        {
            Font[] loaded = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.IndexOf("LiberationSans", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return loaded[i];
                }
            }
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 16);
        }

        public void ShowSequence(List<DialogueLineDto> lines, string stageContextTitle, string phaseLabel, Action onDone)
        {
            if (lines == null || lines.Count == 0)
            {
                onDone?.Invoke();
                return;
            }

            EnsureBuilt();
            StopAllDialogueCoroutines();

            queue.Clear();
            queue.AddRange(lines);
            onSequenceCompleted = onDone;
            isClosing = false;

            // Reset slots at the start of every story sequence so it cleanly starts from Right -> Left
            ResetCharacterSlots();

            if (stageHeaderText != null)
            {
                stageHeaderText.text = string.IsNullOrEmpty(stageContextTitle)
                    ? $"PHÓ BẢN • {phaseLabel}"
                    : $"PHÓ BẢN • {stageContextTitle} ({phaseLabel})";
            }

            rootObject.SetActive(true);
            rootObject.transform.SetAsLastSibling();
            rootCanvasGroup.alpha = 0f;
            fadeCoroutine = StartCoroutine(FadeCanvasGroupCoroutine(rootCanvasGroup, 0f, 1f, 0.22f, null));

            AdvanceLine();
        }

        public void HideImmediate()
        {
            StopAllDialogueCoroutines();
            ResetCharacterSlots();
            queue.Clear();
            onSequenceCompleted = null;
            isTyping = false;
            isClosing = false;
            if (rootObject != null) rootObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || isClosing) return;

            if (IsAdvanceKeyPressedThisFrame())
            {
                OnAdvanceClicked();
            }

            if (promptText != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4.5f);
                Color c = promptText.color;
                c.a = isTyping ? 0.45f : pulse;
                promptText.color = c;
            }
        }

        private void OnAdvanceClicked()
        {
            if (isClosing) return;

            if (isTyping)
            {
                FinishTypingImmediately();
                return;
            }

            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.CardSelect);
            AdvanceLine();
        }

        private void OnSkipClicked()
        {
            if (isClosing) return;
            ProceduralAudioManager.EnsureExists().PlaySfx(GameSfxKind.UiClick);
            queue.Clear();
            CompleteAndClose();
        }

        private void AdvanceLine()
        {
            if (queue.Count == 0)
            {
                CompleteAndClose();
                return;
            }

            DialogueLineDto line = queue[0];
            queue.RemoveAt(0);
            isLastLine = queue.Count == 0;

            UpdateCharacterPortraitsForLine(line);
            UpdateDialogueBarForLine(line);
        }

        private void CompleteAndClose()
        {
            if (isClosing) return;
            isClosing = true;
            StopTypingCoroutine();

            fadeCoroutine = StartCoroutine(FadeCanvasGroupCoroutine(rootCanvasGroup, rootCanvasGroup.alpha, 0f, 0.18f, () =>
            {
                ResetCharacterSlots();
                if (rootObject != null) rootObject.SetActive(false);
                isClosing = false;
                Action cb = onSequenceCompleted;
                onSequenceCompleted = null;
                cb?.Invoke();
            }));
        }

        private void ResetCharacterSlots()
        {
            rightSpeakerKey = string.Empty;
            leftSpeakerKey = string.Empty;
            nextNewSpeakerOnRight = true;
            activeSideIsRight = true;

            if (rightPortraitImg != null) rightPortraitImg.gameObject.SetActive(false);
            if (rightGlowImg != null) rightGlowImg.gameObject.SetActive(false);
            if (leftPortraitImg != null) leftPortraitImg.gameObject.SetActive(false);
            if (leftGlowImg != null) leftGlowImg.gameObject.SetActive(false);
        }

        private void UpdateCharacterPortraitsForLine(DialogueLineDto line)
        {
            string speakerKey = !string.IsNullOrEmpty(line.PortraitKey) ? line.PortraitKey : line.SpeakerId;
            if (string.IsNullOrEmpty(speakerKey)) speakerKey = "Paladin";

            bool placeOnRight;
            bool isNewlyAppearing;

            if (string.Equals(rightSpeakerKey, speakerKey, StringComparison.OrdinalIgnoreCase))
            {
                placeOnRight = true;
                isNewlyAppearing = false;
            }
            else if (string.Equals(leftSpeakerKey, speakerKey, StringComparison.OrdinalIgnoreCase))
            {
                placeOnRight = false;
                isNewlyAppearing = false;
            }
            else
            {
                // First speaker appears on RIGHT corner, second appears on LEFT corner, alternating cleanly afterwards
                placeOnRight = nextNewSpeakerOnRight;
                nextNewSpeakerOnRight = !nextNewSpeakerOnRight;
                isNewlyAppearing = true;

                if (placeOnRight) rightSpeakerKey = speakerKey;
                else leftSpeakerKey = speakerKey;
            }

            activeSideIsRight = placeOnRight;
            bool isBossOrEnemy = IsEnemySpeaker(speakerKey);
            Sprite portraitSprite = AssetLookupBridge.ResolveUnitSprite(speakerKey, isBossOrEnemy);
            Color speakerAccent = isBossOrEnemy
                ? new Color(1.00f, 0.36f, 0.28f, 0.55f)
                : new Color(0.32f, 0.80f, 1.00f, 0.50f);

            if (placeOnRight)
            {
                ApplyPortraitToSlot(rightPortraitRt, rightPortraitImg, rightGlowImg, speakerKey, portraitSprite, true, true, isNewlyAppearing, speakerAccent, ref rightAnimCoroutine);
                if (!string.IsNullOrEmpty(leftSpeakerKey))
                {
                    SetSlotDimmed(leftPortraitRt, leftPortraitImg, leftGlowImg, leftSpeakerKey, false, ref leftAnimCoroutine);
                }
            }
            else
            {
                ApplyPortraitToSlot(leftPortraitRt, leftPortraitImg, leftGlowImg, speakerKey, portraitSprite, false, true, isNewlyAppearing, speakerAccent, ref leftAnimCoroutine);
                if (!string.IsNullOrEmpty(rightSpeakerKey))
                {
                    SetSlotDimmed(rightPortraitRt, rightPortraitImg, rightGlowImg, rightSpeakerKey, true, ref rightAnimCoroutine);
                }
            }
        }

        private void ApplyPortraitToSlot(
            RectTransform rt,
            Image img,
            Image glow,
            string speakerKey,
            Sprite sprite,
            bool isRightSlot,
            bool isActiveSpeaker,
            bool slideIn,
            Color glowColor,
            ref Coroutine animRef)
        {
            if (rt == null || img == null) return;

            img.gameObject.SetActive(sprite != null);
            if (sprite != null)
            {
                img.sprite = sprite;
                img.preserveAspect = true;
            }

            if (glow != null)
            {
                glow.gameObject.SetActive(sprite != null && isActiveSpeaker);
                glow.color = glowColor;
            }

            float faceSign = ResolveFacingSign(speakerKey, isRightSlot);
            float targetScale = isActiveSpeaker ? 1.04f : 0.94f;
            Color targetColor = isActiveSpeaker ? Color.white : new Color(0.42f, 0.44f, 0.52f, 0.88f);
            Vector2 basePos = isRightSlot ? RightBaseAnchorPos : LeftBaseAnchorPos;

            if (animRef != null) StopCoroutine(animRef);
            animRef = StartCoroutine(AnimatePortraitCoroutine(rt, img, basePos, faceSign, targetScale, targetColor, slideIn, isRightSlot));
        }

        private void SetSlotDimmed(
            RectTransform rt,
            Image img,
            Image glow,
            string speakerKey,
            bool isRightSlot,
            ref Coroutine animRef)
        {
            if (rt == null || img == null || !img.gameObject.activeSelf) return;
            if (glow != null) glow.gameObject.SetActive(false);

            float faceSign = ResolveFacingSign(speakerKey, isRightSlot);
            Vector2 basePos = isRightSlot ? RightBaseAnchorPos : LeftBaseAnchorPos;

            if (animRef != null) StopCoroutine(animRef);
            animRef = StartCoroutine(AnimatePortraitCoroutine(rt, img, basePos, faceSign, 0.93f, new Color(0.40f, 0.43f, 0.50f, 0.86f), false, isRightSlot));
        }

        private IEnumerator AnimatePortraitCoroutine(
            RectTransform rt,
            Image img,
            Vector2 basePos,
            float faceSign,
            float targetScaleMag,
            Color targetColor,
            bool slideIn,
            bool isRightSlot)
        {
            float startOffset = slideIn ? (isRightSlot ? 85f : -85f) : 0f;
            Vector2 startPos = basePos + new Vector2(startOffset, 0f);
            Vector3 startScale = rt.localScale;
            if (Mathf.Abs(startScale.x) < 0.01f) startScale = new Vector3(faceSign * targetScaleMag, targetScaleMag, 1f);
            else startScale = new Vector3(faceSign * Mathf.Abs(startScale.x), Mathf.Abs(startScale.y), 1f);

            Vector3 endScale = new Vector3(faceSign * targetScaleMag, targetScaleMag, 1f);
            Color startColor = slideIn ? new Color(targetColor.r, targetColor.g, targetColor.b, 0f) : img.color;

            float duration = slideIn ? 0.26f : 0.18f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                rt.anchoredPosition = slideIn ? Vector2.Lerp(startPos, basePos, ease) : basePos;
                rt.localScale = Vector3.Lerp(startScale, endScale, ease);
                img.color = Color.Lerp(startColor, targetColor, ease);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            rt.anchoredPosition = basePos;
            rt.localScale = endScale;
            img.color = targetColor;
        }

        private void UpdateDialogueBarForLine(DialogueLineDto line)
        {
            bool isEnemy = IsEnemySpeaker(!string.IsNullOrEmpty(line.PortraitKey) ? line.PortraitKey : line.SpeakerId);

            if (speakerNameText != null)
            {
                speakerNameText.text = string.IsNullOrEmpty(line.SpeakerName) ? "Chiến Binh" : line.SpeakerName;
                speakerNameText.color = isEnemy
                    ? new Color(1.00f, 0.56f, 0.42f, 1f)
                    : new Color(1.00f, 0.88f, 0.42f, 1f);
            }

            if (speakerBadgeRt != null)
            {
                // Align speaker nameplate to the active speaking side (Right or Left)
                if (activeSideIsRight)
                {
                    speakerBadgeRt.anchorMin = new Vector2(0.62f, 0.85f);
                    speakerBadgeRt.anchorMax = new Vector2(0.97f, 1.15f);
                }
                else
                {
                    speakerBadgeRt.anchorMin = new Vector2(0.03f, 0.85f);
                    speakerBadgeRt.anchorMax = new Vector2(0.38f, 1.15f);
                }
                speakerBadgeRt.offsetMin = Vector2.zero;
                speakerBadgeRt.offsetMax = Vector2.zero;
            }

            if (speakerBadgeBg != null)
            {
                AureliaGraphicsUpgrader.ApplyBeveledFrame(
                    speakerBadgeBg,
                    isEnemy ? DarkFantasyFrameStyle.CrimsonButton : DarkFantasyFrameStyle.SpeakerBadgeFrame,
                    false,
                    true);
            }

            if (promptText != null)
            {
                promptText.text = isLastLine ? "NHẤN ĐỂ TIẾP TỤC [CHIẾN]" : "NHẤN ĐỂ ĐỌC TIẾP >";
            }

            StartTypewriter(line.Line ?? string.Empty);
        }

        private void StartTypewriter(string text)
        {
            StopTypingCoroutine();
            currentFullLine = text;
            typewriterCoroutine = StartCoroutine(TypewriterCoroutine(text));
        }

        private void FinishTypingImmediately()
        {
            StopTypingCoroutine();
            if (bodyText != null) bodyText.text = currentFullLine;
            isTyping = false;
        }

        private IEnumerator TypewriterCoroutine(string fullText)
        {
            isTyping = true;
            if (bodyText != null) bodyText.text = string.Empty;

            if (string.IsNullOrEmpty(fullText))
            {
                isTyping = false;
                yield break;
            }

            const float charsPerSecond = 62f;
            float visibleChars = 0f;
            int lastCount = 0;

            while (lastCount < fullText.Length)
            {
                visibleChars += Time.unscaledDeltaTime * charsPerSecond;
                int count = Mathf.Clamp(Mathf.FloorToInt(visibleChars), 0, fullText.Length);
                if (count != lastCount)
                {
                    lastCount = count;
                    if (bodyText != null) bodyText.text = fullText.Substring(0, count);
                }
                yield return null;
            }

            if (bodyText != null) bodyText.text = fullText;
            isTyping = false;
            typewriterCoroutine = null;
        }

        private void EnsureBuilt()
        {
            if (rootObject != null) return;

            Transform safeParent = transform.Find("SafeAreaRoot")
                ?? transform.Find("SafeAreaContainer")
                ?? transform;

            rootObject = new GameObject("DungeonDialogueOverlay", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            rootObject.transform.SetParent(safeParent, false);
            RectTransform rt = rootObject.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // Fullscreen dark dimmed overlay blocking battlefield interaction
            Image dimImg = rootObject.GetComponent<Image>();
            dimImg.color = new Color(0.01f, 0.02f, 0.04f, 0.84f);
            dimImg.raycastTarget = true;

            rootCanvasGroup = rootObject.GetComponent<CanvasGroup>();

            // Soft outer vignette layer over the dimmed backdrop
            GameObject vigGo = new GameObject("DialogueVignette", typeof(RectTransform), typeof(Image));
            vigGo.transform.SetParent(rootObject.transform, false);
            RectTransform vigRt = vigGo.GetComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            Image vigImg = vigGo.GetComponent<Image>();
            vigImg.sprite = AureliaGraphicsUpgrader.GetVignetteSprite();
            vigImg.color = new Color(0f, 0f, 0f, 0.65f);
            vigImg.raycastTarget = false;

            // Stage title header pill (top-left)
            GameObject hdrGo = new GameObject("StageContextBadge", typeof(RectTransform), typeof(Image));
            hdrGo.transform.SetParent(rootObject.transform, false);
            RectTransform hdrRt = hdrGo.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0.03f, 0.915f);
            hdrRt.anchorMax = new Vector2(0.50f, 0.975f);
            hdrRt.offsetMin = Vector2.zero;
            hdrRt.offsetMax = Vector2.zero;
            Image hdrBg = hdrGo.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(hdrBg, DarkFantasyFrameStyle.ObsidianPanel);
            hdrBg.raycastTarget = false;

            stageHeaderText = CreateText("StageText", hdrGo.transform, 19, FontStyle.Bold, new Color(0.95f, 0.82f, 0.42f), new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), TextAnchor.MiddleLeft);

            // Skip button (top-right)
            GameObject skipGo = new GameObject("SkipDialogueButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(rootObject.transform, false);
            RectTransform skipRt = skipGo.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(0.84f, 0.915f);
            skipRt.anchorMax = new Vector2(0.97f, 0.975f);
            skipRt.offsetMin = Vector2.zero;
            skipRt.offsetMax = Vector2.zero;
            Image skipImg = skipGo.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(skipImg, DarkFantasyFrameStyle.ObsidianPanel);
            skipButton = skipGo.GetComponent<Button>();
            skipButton.onClick.AddListener(OnSkipClicked);
            CreateText("Lbl", skipGo.transform, 18, FontStyle.Bold, new Color(0.88f, 0.92f, 1f), Vector2.zero, Vector2.one, TextAnchor.MiddleCenter).text = "BỎ QUA >>";

            // Interactive character portraits (Right & Left behind the bottom dialogue bar)
            BuildPortraitSlot("LeftCharacterSlot", false, out leftPortraitRt, out leftPortraitImg, out leftGlowImg);
            BuildPortraitSlot("RightCharacterSlot", true, out rightPortraitRt, out rightPortraitImg, out rightGlowImg);

            // Bottom dialogue bar (placed in front of portraits)
            GameObject barGo = new GameObject("DialogueBar", typeof(RectTransform), typeof(Image), typeof(Button));
            barGo.transform.SetParent(rootObject.transform, false);
            dialogueBarRt = barGo.GetComponent<RectTransform>();
            dialogueBarRt.anchorMin = new Vector2(0.04f, 0.03f);
            dialogueBarRt.anchorMax = new Vector2(0.96f, 0.30f);
            dialogueBarRt.offsetMin = Vector2.zero;
            dialogueBarRt.offsetMax = Vector2.zero;

            Image barBg = barGo.GetComponent<Image>();
            AureliaGraphicsUpgrader.ApplyBeveledFrame(barBg, DarkFantasyFrameStyle.DialogueBarFrame);

            continueClickArea = barGo.GetComponent<Button>();
            continueClickArea.transition = Selectable.Transition.None;
            continueClickArea.onClick.AddListener(OnAdvanceClicked);

            // Also allow clicking anywhere on the dimmed screen to advance
            Button bgTapBtn = rootObject.AddComponent<Button>();
            bgTapBtn.transition = Selectable.Transition.None;
            bgTapBtn.onClick.AddListener(OnAdvanceClicked);

            // Floating speaker nameplate badge
            GameObject badgeGo = new GameObject("SpeakerBadge", typeof(RectTransform), typeof(Image));
            badgeGo.transform.SetParent(barGo.transform, false);
            speakerBadgeRt = badgeGo.GetComponent<RectTransform>();
            speakerBadgeRt.anchorMin = new Vector2(0.62f, 0.85f);
            speakerBadgeRt.anchorMax = new Vector2(0.97f, 1.15f);
            speakerBadgeRt.offsetMin = Vector2.zero;
            speakerBadgeRt.offsetMax = Vector2.zero;
            speakerBadgeBg = badgeGo.GetComponent<Image>();
            speakerBadgeBg.raycastTarget = false;
            AureliaGraphicsUpgrader.ApplyBeveledFrame(speakerBadgeBg, DarkFantasyFrameStyle.SpeakerBadgeFrame, false, true);

            speakerNameText = CreateText("SpeakerName", badgeGo.transform, 24, FontStyle.Bold, new Color(1f, 0.88f, 0.42f), new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f), TextAnchor.MiddleCenter);

            bodyText = CreateText("DialogueBody", barGo.transform, 24, FontStyle.Normal, new Color(0.95f, 0.97f, 1f), new Vector2(0.035f, 0.22f), new Vector2(0.965f, 0.78f), TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.22f;
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;

            promptText = CreateText("ContinuePrompt", barGo.transform, 18, FontStyle.Bold, new Color(1f, 0.84f, 0.35f), new Vector2(0.60f, 0.05f), new Vector2(0.965f, 0.21f), TextAnchor.MiddleRight);
            promptText.text = "NHẤN ĐỂ ĐỌC TIẾP >";
        }

        private void BuildPortraitSlot(string name, bool isRight, out RectTransform portraitRt, out Image portraitImg, out Image glowImg)
        {
            GameObject slotGo = new GameObject(name, typeof(RectTransform));
            slotGo.transform.SetParent(rootObject.transform, false);
            RectTransform slotRt = slotGo.GetComponent<RectTransform>();
            slotRt.anchorMin = isRight ? new Vector2(0.55f, 0.22f) : new Vector2(0.01f, 0.22f);
            slotRt.anchorMax = isRight ? new Vector2(0.99f, 0.95f) : new Vector2(0.45f, 0.95f);
            slotRt.offsetMin = Vector2.zero;
            slotRt.offsetMax = Vector2.zero;

            GameObject glowGo = new GameObject("AuraGlow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(slotGo.transform, false);
            RectTransform grt = glowGo.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.08f, 0.04f);
            grt.anchorMax = new Vector2(0.92f, 0.92f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;
            glowImg = glowGo.GetComponent<Image>();
            glowImg.sprite = AureliaGraphicsUpgrader.GetSoftGlowSprite();
            glowImg.raycastTarget = false;
            glowGo.SetActive(false);

            GameObject charGo = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            charGo.transform.SetParent(slotGo.transform, false);
            portraitRt = charGo.GetComponent<RectTransform>();
            portraitRt.anchorMin = Vector2.zero;
            portraitRt.anchorMax = Vector2.one;
            portraitRt.offsetMin = Vector2.zero;
            portraitRt.offsetMax = Vector2.zero;

            portraitImg = charGo.GetComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;
            charGo.SetActive(false);
        }

        private Text CreateText(string name, Transform parent, int size, FontStyle style, Color color, Vector2 aMin, Vector2 aMax, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text t = go.GetComponent<Text>();
            t.font = uiFont;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;

            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(0f, 0f, 0f, 0.90f);
            ol.effectDistance = new Vector2(1.4f, -1.4f);

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(0f, -2f);

            return t;
        }

        private void StopTypingCoroutine()
        {
            if (typewriterCoroutine != null)
            {
                StopCoroutine(typewriterCoroutine);
                typewriterCoroutine = null;
            }
            isTyping = false;
        }

        private void StopAllDialogueCoroutines()
        {
            StopTypingCoroutine();
            if (fadeCoroutine != null) { StopCoroutine(fadeCoroutine); fadeCoroutine = null; }
            if (rightAnimCoroutine != null) { StopCoroutine(rightAnimCoroutine); rightAnimCoroutine = null; }
            if (leftAnimCoroutine != null) { StopCoroutine(leftAnimCoroutine); leftAnimCoroutine = null; }
        }

        private IEnumerator FadeCanvasGroupCoroutine(CanvasGroup cg, float from, float to, float duration, Action onComplete)
        {
            if (cg == null) { onComplete?.Invoke(); yield break; }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                cg.alpha = Mathf.Lerp(from, to, t);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            cg.alpha = to;
            fadeCoroutine = null;
            onComplete?.Invoke();
        }

        private static bool IsEnemySpeaker(string speakerKey)
        {
            if (string.IsNullOrEmpty(speakerKey)) return false;
            return speakerKey.IndexOf("Goblin", StringComparison.OrdinalIgnoreCase) >= 0 &&
                   !string.Equals(speakerKey, "GoblinKingAlly", StringComparison.OrdinalIgnoreCase) ||
                   speakerKey.StartsWith("ENEMY_", StringComparison.OrdinalIgnoreCase) ||
                   speakerKey.StartsWith("BOSS_", StringComparison.OrdinalIgnoreCase);
        }

        private static float ResolveFacingSign(string speakerKey, bool isRightSlot)
        {
            // Sniper, Mage, Assassin artwork naturally faces Left; Paladin, MagmaGolem, Goblin naturally face Right
            bool naturallyFacesLeft =
                string.Equals(speakerKey, "Sniper", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(speakerKey, "Mage", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(speakerKey, "Assassin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(speakerKey, "BOSS_HUNGRY_SUN", StringComparison.OrdinalIgnoreCase);

            if (isRightSlot)
            {
                // Right corner should look Left toward center
                return naturallyFacesLeft ? 1f : -1f;
            }
            // Left corner should look Right toward center
            return naturallyFacesLeft ? -1f : 1f;
        }

        private static bool IsAdvanceKeyPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
                 UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame ||
                 UnityEngine.InputSystem.Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) return true;
#endif
            return false;
        }
    }
}
