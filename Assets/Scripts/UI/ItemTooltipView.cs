using TMPro;
using TradeSim.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class ItemTooltipView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text description;
        RectTransform Rect => (RectTransform)transform;
        ItemSlotView _owner;
        public void Bind(TMP_Text nameText, TMP_Text body) { title = nameText; description = body; }
        public void Show(ItemSlotView owner, string id)
        {
            if (!GameContent.TryGetItem(id, out var item)) return;
            _owner = owner;
            title.text = item.displayName;
            description.text = item.description;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(Rect);
            LateUpdate();
        }
        public void Hide(ItemSlotView owner = null)
        {
            if (owner != null && owner != _owner) return;
            _owner = null;
            gameObject.SetActive(false);
        }
        void LateUpdate()
        {
            var parent = (RectTransform)transform.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Input.mousePosition, null, out var point);
            var bounds = parent.rect;
            float x = Mathf.Clamp(point.x + 18, bounds.xMin + 4, Mathf.Max(bounds.xMin + 4, bounds.xMax - Rect.rect.width - 4));
            float y = Mathf.Clamp(point.y - 18, Mathf.Min(bounds.yMax - 4, bounds.yMin + Rect.rect.height + 4), bounds.yMax - 4);
            Rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
