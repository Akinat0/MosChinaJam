using TradeSim.Core;
using TradeSim.Levels;
using TradeSim.Network;

namespace TradeSim.Gameplay
{
    public static class CraftSystem
    {
        public static CraftRecipe FindRecipe(LevelDefinition level, string ingredientA, string ingredientB)
        {
            if (level == null || string.IsNullOrEmpty(ingredientA) || string.IsNullOrEmpty(ingredientB))
                return null;

            foreach (CraftRecipe recipe in level.allowedRecipes)
            {
                if (recipe?.ingredients == null || recipe.ingredients.Count < 2 || recipe.result == null)
                    continue;
                if (recipe.ingredients[0] == null || recipe.ingredients[1] == null)
                    continue;

                string a = recipe.ingredients[0].itemId;
                string b = recipe.ingredients[1].itemId;
                if ((a == ingredientA && b == ingredientB) || (a == ingredientB && b == ingredientA))
                    return recipe;
            }

            return null;
        }

    }
}
