using TradeSim.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class ItemSlotView : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] ItemDragSource drag;
        [SerializeField] CanvasGroup canvasGroup;

        public Image Icon => icon;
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
            if (drag != null)
                drag.ItemId = id;
            ApplyIcon(icon, id);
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
