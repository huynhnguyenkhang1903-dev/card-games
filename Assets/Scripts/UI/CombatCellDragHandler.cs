using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Antigravity.UI
{
    public class CombatCellDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public static float LastDragEndTime { get; private set; } = -10f;
        public static CombatCellDragHandler ActiveDragSource { get; private set; }

        public TacticalCombatUI OwnerUI;
        public TacticalCombatUI.CombatCellSlot Cell;

        private GameObject dragGhost;
        private RectTransform dragGhostRect;
        private Canvas rootCanvas;
        private bool didDropOnTarget;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (OwnerUI == null || Cell == null) return;
            if (!OwnerUI.TryBeginCellDrag(Cell, out string unitName, out Sprite portraitSprite, out int moveCost))
            {
                return;
            }

            rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;

            ActiveDragSource = this;
            didDropOnTarget = false;
            CreateGhost(unitName, portraitSprite, moveCost);
            UpdateGhostPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (ActiveDragSource != this || dragGhostRect == null) return;
            UpdateGhostPosition(eventData);
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (ActiveDragSource == null || OwnerUI == null || Cell == null) return;
            ActiveDragSource.didDropOnTarget = true;
            OwnerUI.CompleteCellDragDrop(Cell);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (ActiveDragSource == this)
            {
                LastDragEndTime = Time.unscaledTime;
                ActiveDragSource = null;
                if (!didDropOnTarget && OwnerUI != null)
                {
                    OwnerUI.CancelCellDragDrop();
                }
            }
            DestroyGhost();
        }

        private void OnDisable()
        {
            if (ActiveDragSource == this) ActiveDragSource = null;
            DestroyGhost();
        }

        private void CreateGhost(string unitName, Sprite portraitSprite, int moveCost)
        {
            DestroyGhost();
            dragGhost = new GameObject("DragCombatUnitGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            dragGhost.transform.SetParent(rootCanvas.transform, false);
            dragGhost.transform.SetAsLastSibling();

            dragGhostRect = dragGhost.GetComponent<RectTransform>();
            dragGhostRect.sizeDelta = new Vector2(132f, 132f);

            CanvasGroup cg = dragGhost.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            cg.alpha = 0.88f;

            Image bg = dragGhost.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.24f, 0.36f, 0.92f);
            bg.raycastTarget = false;

            if (portraitSprite != null)
            {
                GameObject iconObj = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(dragGhost.transform, false);
                RectTransform iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.08f, 0.16f);
                iconRect.anchorMax = new Vector2(0.92f, 0.92f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;
                Image iconImg = iconObj.GetComponent<Image>();
                iconImg.sprite = portraitSprite;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            GameObject labelObj = new GameObject("CostBadge", typeof(RectTransform), typeof(Text));
            labelObj.transform.SetParent(dragGhost.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0.24f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            Text txt = labelObj.GetComponent<Text>();
            txt.font = ResolveDragGhostFont();
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = moveCost == 0 ? AureliaGraphicsUpgrader.ColorTextAccentBlue : AureliaGraphicsUpgrader.ColorTextAccentGold;
            txt.text = moveCost == 0 ? $"{unitName} (0 AP)" : $"{unitName} (-{moveCost} AP)";
            txt.raycastTarget = false;
        }

        private Font ResolveDragGhostFont()
        {
            if (OwnerUI != null && OwnerUI.StageTitleText != null && OwnerUI.StageTitleText.font != null)
            {
                return OwnerUI.StageTitleText.font;
            }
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
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 16);
        }

        private void UpdateGhostPosition(PointerEventData eventData)
        {
            if (dragGhostRect == null || rootCanvas == null) return;
            Camera cam = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rootCanvas.transform as RectTransform,
                eventData.position,
                cam,
                out Vector2 localPoint))
            {
                dragGhostRect.anchoredPosition = localPoint;
            }
        }

        private void DestroyGhost()
        {
            if (dragGhost != null)
            {
                Destroy(dragGhost);
                dragGhost = null;
                dragGhostRect = null;
            }
        }
    }
}
