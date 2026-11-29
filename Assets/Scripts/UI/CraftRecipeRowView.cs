using TradeSim.Core;
using UnityEngine;

namespace TradeSim.UI
{
    public class CraftRecipeRowView : MonoBehaviour
    {
        [SerializeField] RecipeItemIconView ingredientA;
        [SerializeField] RecipeItemIconView ingredientB;
        [SerializeField] RecipeItemIconView result;

        public void Setup(CraftRecipe recipe, ItemTooltipView tooltip)
        {
            ingredientA.Setup(recipe.ingredients[0], tooltip);
            ingredientB.Setup(recipe.ingredients[1], tooltip);
            result.Setup(recipe.result, tooltip);
        }
    }
}
