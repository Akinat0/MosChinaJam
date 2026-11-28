using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class DragGhostView : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] CanvasGroup canvasGroup;

        public RectTransform Rect => (RectTransform)transform;

        public void Bind(Image iconImage, CanvasGroup group)
        {
            icon = iconImage;
            canvasGroup = group;
        }

        public void Setup(Sprite sprite, Color color)
        {
            if (icon == null)
                return;
            icon.sprite = sprite;
            icon.color = color;
            icon.preserveAspect = true;
            icon.enabled = sprite != null;
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.alpha = 0.9f;
            }
        }
    }
}
