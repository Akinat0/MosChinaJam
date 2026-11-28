using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class CraftDropTarget : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] Image highlight;
        [SerializeField] Color normalColor = new(0.93f, 0.86f, 0.70f, 1f);
        [SerializeField] Color hoverColor = new(0.7f, 0.9f, 0.5f, 0.85f);

        public Action<string> Dropped;

        public void Bind(Image highlightImage, Color normal)
        {
            highlight = highlightImage;
            normalColor = normal;
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (!ItemDragSource.IsDragging || string.IsNullOrEmpty(ItemDragSource.ActiveItemId))
                return;
            Dropped?.Invoke(ItemDragSource.ActiveItemId);
            ResetHighlight();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!ItemDragSource.IsDragging || highlight == null)
                return;
            highlight.color = hoverColor;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ResetHighlight();
        }

        void ResetHighlight()
        {
            if (highlight != null)
                highlight.color = normalColor;
        }
    }
}
