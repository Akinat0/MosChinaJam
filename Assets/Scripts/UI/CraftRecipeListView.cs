using TradeSim.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class CraftRecipeListView : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] CraftRecipeRowView rowPrefab;
        [SerializeField] ScrollRect scroll;
        ItemTooltipView _tooltip;
        bool _built;
        public void Bind(RectTransform container, CraftRecipeRowView prefab, ScrollRect scrollRect)
        { content = container; rowPrefab = prefab; scroll = scrollRect; }
        public void Initialize(ItemTooltipView tooltip)
        {
            if (_built) return;
            _built = true;
            _tooltip = tooltip;
            foreach (var recipe in GameContent.GetAllRecipes())
            {
                var row = Instantiate(rowPrefab, content);
                row.gameObject.SetActive(true);
                row.Setup(recipe, tooltip);
            }
            scroll.onValueChanged.AddListener(OnScroll);
        }
        void OnScroll(Vector2 position) => _tooltip?.Hide();
        void OnDestroy() { if (scroll != null) scroll.onValueChanged.RemoveListener(OnScroll); }
    }
}
