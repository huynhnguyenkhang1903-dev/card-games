using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Antigravity.UI
{
    public enum PrepDragSourceKind
    {
        RosterCard,
        GridSlot
    }

    public class PrepDraggableHero : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public static float LastDragEndTime { get; private set; } = -10f;

        [Header("Binding")]
        public PrepDragSourceKind Kind;
        public int Row;
        public int Column;
        public CharacterStats CharacterData;
        public TacticalPrepUI OwnerUI;
        public Canvas RootCanvas;
        public Font GhostFont;

        private GameObject dragGhost;
        private RectTransform dragGhostRect;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (OwnerUI == null || CharacterData == null) return;
            if (Kind == PrepDragSourceKind.RosterCard && OwnerUI.IsHeroDeployed(CharacterData)) return;

            Canvas canvas = RootCanvas != null ? RootCanvas : GetComponentInParent<Canvas>();
            if (canvas == null) return;

            DestroyGhost();

            dragGhost = new GameObject("DragHeroGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            dragGhost.transform.SetParent(canvas.transform, false);
            dragGhost.transform.SetAsLastSibling();

            dragGhostRect = dragGhost.GetComponent<RectTransform>();
            dragGhostRect.sizeDelta = new Vector2(180f, 92f);

            CanvasGroup cg = dragGhost.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            cg.alpha = 0.90f;

            Image bg = dragGhost.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.22f, 0.34f, 0.95f);
            bg.raycastTarget = false;

            if (CharacterData.Portrait != null)
            {
                GameObject iconObj = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(dragGhost.transform, false);
                RectTransform iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.05f, 0.10f);
                iconRect.anchorMax = new Vector2(0.40f, 0.90f);
                iconRect.offsetMin = Vector2.zero;
                iconRect.offsetMax = Vector2.zero;

                Image iconImg = iconObj.GetComponent<Image>();
                iconImg.sprite = CharacterData.Portrait;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(dragGhost.transform, false);
            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = new Vector2(0.44f, 0.08f);
            txtRect.anchorMax = new Vector2(0.96f, 0.92f);
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            Text txt = txtObj.GetComponent<Text>();
            txt.font = ResolveFont();
            txt.text = $"{CharacterData.CharacterName}\n+{CharacterData.APContribution} AP";
            txt.fontSize = 14;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.raycastTarget = false;

            UpdateGhostPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragGhostRect == null) return;
            UpdateGhostPosition(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragGhost != null)
            {
                LastDragEndTime = Time.unscaledTime;
            }
            DestroyGhost();
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (Kind != PrepDragSourceKind.GridSlot || OwnerUI == null || eventData == null || eventData.pointerDrag == null)
            {
                return;
            }

            PrepDraggableHero source = eventData.pointerDrag.GetComponent<PrepDraggableHero>();
            if (source == null || source.CharacterData == null) return;

            if (source.Kind == PrepDragSourceKind.RosterCard)
            {
                OwnerUI.HandleDropRosterOntoSlot(source.CharacterData, Row, Column);
            }
            else if (source.Kind == PrepDragSourceKind.GridSlot)
            {
                OwnerUI.HandleDropSlotOntoSlot(source.Row, source.Column, Row, Column);
            }
        }

        private void OnDisable()
        {
            DestroyGhost();
        }

        private void OnDestroy()
        {
            DestroyGhost();
        }

        private void UpdateGhostPosition(PointerEventData eventData)
        {
            if (dragGhostRect == null || eventData == null) return;
            Canvas canvas = RootCanvas != null ? RootCanvas : GetComponentInParent<Canvas>();
            if (canvas != null && canvas.transform is RectTransform canvasRect)
            {
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, eventData.position, eventData.pressEventCamera, out Vector3 worldPos))
                {
                    dragGhostRect.position = worldPos;
                    return;
                }
            }
            dragGhostRect.position = eventData.position;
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

        private Font ResolveFont()
        {
            if (GhostFont != null) return GhostFont;
            Font[] loaded = Resources.FindObjectsOfTypeAll<Font>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.IndexOf("LiberationSans", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return loaded[i];
                }
            }
            return Font.CreateDynamicFontFromOSFont("Liberation Sans", 16);
        }
    }
}
