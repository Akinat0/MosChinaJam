using System.Collections.Generic;
using TMPro;
using TradeSim.Core;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class ItemTooltipView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [FormerlySerializedAs("description")]
        [SerializeField] TMP_Text cannotCraftMessage;
        [SerializeField] string cannotCraftText = "Этот предмет нельзя создать";
        [SerializeField] RectTransform recipeRows;
        [SerializeField] CraftRecipeRowView recipeRowPrefab;

        readonly List<CraftRecipeRowView> _rows = new();
        RectTransform Rect => (RectTransform)transform;
        Component _owner;

        public void Show(Component owner, string id)
        {
            if (!GameContent.TryGetItem(id, out var item)) return;
            _owner = owner;
            title.text = item.displayName;
            int count = 0;
            foreach (var recipe in GameContent.GetAllRecipes())
            {
                if (recipe == null || recipe.result == null || recipe.result.itemId != item.itemId ||
                    recipe.ingredients == null || recipe.ingredients.Count != 2 ||
                    recipe.ingredients[0] == null || recipe.ingredients[1] == null)
                    continue;
                if (count == _rows.Count)
                    _rows.Add(Instantiate(recipeRowPrefab, recipeRows));
                var row = _rows[count++];
                // Tooltip content is presentation only: no nested hover or item movement.
                row.Setup(recipe, null);
                row.gameObject.SetActive(true);
            }
            for (int i = count; i < _rows.Count; i++) _rows[i].gameObject.SetActive(false);
            recipeRows.gameObject.SetActive(count > 0);
            cannotCraftMessage.gameObject.SetActive(count == 0);
            cannotCraftMessage.text = cannotCraftText;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(Rect);
            LateUpdate();
        }
        public void Hide(Component owner = null)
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
