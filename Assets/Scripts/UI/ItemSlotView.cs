using TradeSim.Core;
using TradeSim.Network;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class ItemSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [SerializeField] Image icon;
        [SerializeField] ItemDragSource drag;
        [SerializeField] CanvasGroup canvasGroup;

        public Image Icon => icon;
        public int Address { get; private set; }
        string _itemId;
        bool _canDrag;
        Canvas _canvas;
        DragGhostView _ghostPrefab;
        DragGhostView _ghost;
        ItemTooltipView _tooltip;
        System.Action<int, int> _drop;
        static ItemSlotView _source;
        static string _draggedId;

        public void Configure(int address, bool canDrag, Canvas canvas, DragGhostView ghost, ItemTooltipView tooltip, System.Action<int, int> drop)
        {
            Address = address; _canDrag = canDrag; _canvas = canvas;
            _ghostPrefab = ghost; _tooltip = tooltip; _drop = drop;
            if (drag != null) drag.enabled = false;
        }
        public void OnPointerEnter(PointerEventData e) { if (_source == null) _tooltip?.Show(this, _itemId); }
        public void OnPointerExit(PointerEventData e) => _tooltip?.Hide(this);
        public void OnBeginDrag(PointerEventData e)
        {
            if (!_canDrag || string.IsNullOrEmpty(_itemId) || GameSession.Instance?.GetLocalPlayer()?.OperationPending != false) return;
            _tooltip?.Hide();
            _source = this;
            _draggedId = _itemId;
            if (_ghostPrefab != null)
            {
                _ghost = Instantiate(_ghostPrefab, _canvas.transform);
                _ghost.gameObject.SetActive(true);
                _ghost.Setup(icon.sprite, Color.white);
                _ghost.Rect.position = e.position;
            }
            icon.enabled = false;
        }
        public void OnDrag(PointerEventData e) { if (_ghost != null) _ghost.Rect.position = e.position; }
        public void OnEndDrag(PointerEventData e) => CancelDrag();
        public void OnDrop(PointerEventData e)
        {
            if (_source != null && _source != this && _source._itemId == _draggedId) _drop?.Invoke(_source.Address, Address);
        }
        public static void CancelActiveDrag() { if (_source != null) _source.CancelDrag(); }
        void CancelDrag()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            _ghost = null;
            if (_source == this) _source = null;
            ApplyIcon(icon, _itemId);
        }
        void OnDisable() { CancelDrag(); _tooltip?.Hide(this); }

        public ItemDragSource Drag => drag;

        public void Bind(Image iconImage, ItemDragSource dragSource, CanvasGroup group)
        {
            icon = iconImage;
            drag = dragSource;
            canvasGroup = group;
            dragSource?.Bind(iconImage);
        }

        public void SetItem(string itemId)
        {
            string id = ItemIds.Normalize(itemId);
            if (_itemId != id) _tooltip?.Hide(this);
            _itemId = id;
            if (drag != null)
                drag.ItemId = id;
            ApplyIcon(icon, id);
            if (_source == this) icon.enabled = false;
        }

        public void SetOccupied(bool occupied)
        {
            if (canvasGroup == null)
                return;
            canvasGroup.alpha = occupied ? 0.35f : 1f;
            canvasGroup.blocksRaycasts = !occupied;
        }

        public static void ApplyIcon(Image image, string itemId)
        {
            if (image == null)
                return;

            string id = ItemIds.Normalize(itemId);
            if (string.IsNullOrEmpty(id) || !GameContent.TryGetItem(id, out var def))
            {
                image.enabled = false;
                image.sprite = null;
                image.color = Color.white;
                return;
            }

            image.enabled = true;
            if (def.sprite != null)
            {
                image.sprite = def.sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }
            else
            {
                image.sprite = null;
                image.color = id == "lemon"
                    ? new Color(0.95f, 0.9f, 0.2f)
                    : id == "orange"
                        ? new Color(1f, 0.55f, 0.1f)
                        : Color.magenta;
            }
        }
    }
}
