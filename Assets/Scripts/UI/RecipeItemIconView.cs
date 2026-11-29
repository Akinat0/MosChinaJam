using TradeSim.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TradeSim.UI
{
    // Hover only: drag and scroll events bubble to the surrounding ScrollRect.
    public class RecipeItemIconView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] UnityEngine.UI.Image icon;
        ItemDefinition _item;
        ItemTooltipView _tooltip;
        public ItemDefinition Item => _item;
        public void Bind(UnityEngine.UI.Image image) => icon = image;
        public void Setup(ItemDefinition item, ItemTooltipView tooltip)
        {
            _tooltip?.Hide(this);
            _item = item;
            _tooltip = tooltip;
            icon.sprite = item != null ? item.sprite : null;
            icon.enabled = icon.sprite != null;
        }
        public void OnPointerEnter(PointerEventData e) { if (_item != null) _tooltip?.Show(this, _item.itemId); }
        public void OnPointerExit(PointerEventData e) => _tooltip?.Hide(this);
        void OnDisable() => _tooltip?.Hide(this);
    }
}
