using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class ItemDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public static string ActiveItemId { get; private set; }
        public static int ActiveInventoryIndex { get; private set; } = -1;
        public static bool IsDragging { get; private set; }

        [SerializeField] Image icon;
        [SerializeField] DragGhostView ghostPrefab;
        [SerializeField] Canvas dragCanvas;
        [SerializeField] float dragThreshold = 12f;

        public string ItemId;
        public int InventoryIndex = -1;
        public bool Locked;
        public Action<string> Clicked;

        Vector2 _pressPos;
        bool _dragStarted;
        bool _pointerDown;
        DragGhostView _ghost;

        public void Bind(Image iconImage, DragGhostView ghost = null, Canvas canvas = null)
        {
            icon = iconImage;
            if (ghost != null)
                ghostPrefab = ghost;
            if (canvas != null)
                dragCanvas = canvas;
        }

        public void SetDragCanvas(Canvas canvas)
        {
            dragCanvas = canvas;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Locked || _dragStarted || IsDragging)
                return;
            InvokeClick();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Locked || string.IsNullOrEmpty(ItemId))
                return;
            _pressPos = eventData.position;
            _dragStarted = false;
            _pointerDown = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Locked || string.IsNullOrEmpty(ItemId) || !_pointerDown)
                return;

            if (!_dragStarted)
            {
                if ((eventData.position - _pressPos).magnitude < dragThreshold)
                    return;
                BeginGhost(eventData);
            }

            if (_ghost != null)
                _ghost.Rect.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            bool treatAsClick = _pointerDown && !_dragStarted && !Locked;
            ClearGhost();
            ActiveItemId = null;
            ActiveInventoryIndex = -1;
            IsDragging = false;
            _dragStarted = false;
            _pointerDown = false;

            if (treatAsClick)
                InvokeClick();
        }

        void InvokeClick()
        {
            if (string.IsNullOrEmpty(ItemId))
                return;
            Clicked?.Invoke(ItemId);
        }

        void BeginGhost(PointerEventData eventData)
        {
            _dragStarted = true;
            IsDragging = true;
            ActiveItemId = ItemId;
            ActiveInventoryIndex = InventoryIndex;

            if (ghostPrefab == null || dragCanvas == null)
                return;

            _ghost = Instantiate(ghostPrefab, dragCanvas.transform);
            _ghost.gameObject.SetActive(true);
            _ghost.Setup(icon != null ? icon.sprite : null, icon != null ? icon.color : Color.white);
            _ghost.Rect.position = eventData.position;
        }

        void ClearGhost()
        {
            if (_ghost != null)
                Destroy(_ghost.gameObject);
            _ghost = null;
        }

        void OnDisable()
        {
            ClearGhost();
            if (IsDragging && ActiveInventoryIndex == InventoryIndex)
            {
                IsDragging = false;
                ActiveItemId = null;
                ActiveInventoryIndex = -1;
            }

            _dragStarted = false;
            _pointerDown = false;
        }
    }
}
