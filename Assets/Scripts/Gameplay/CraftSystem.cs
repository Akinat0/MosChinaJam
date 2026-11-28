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

        public static bool TryCraft(PlayerNetworkState player, LevelDefinition level, string ingredientA, string ingredientB)
        {
            CraftRecipe recipe = FindRecipe(level, ingredientA, ingredientB);
            if (recipe == null || player == null)
                return false;

            string a = ItemIds.Normalize(ingredientA);
            string b = ItemIds.Normalize(ingredientB);
            if (!HasIngredients(player, a, b))
                return false;

            ItemDefinition defA = null;
            ItemDefinition defB = null;
            GameContent.TryGetItem(a, out defA);
            GameContent.TryGetItem(b, out defB);
            bool keepA = IsTool(defA);
            bool keepB = IsTool(defB);

            if (!keepA)
                player.ServerRemoveItem(a);
            if (!keepB)
                player.ServerRemoveItem(b);

            if (!player.ServerTryAddItem(recipe.result.itemId))
            {
                if (!keepA)
                    player.ServerTryAddItem(a);
                if (!keepB)
                    player.ServerTryAddItem(b);
                return false;
            }

            return true;
        }

        static bool HasIngredients(PlayerNetworkState player, string a, string b)
        {
            if (a == b)
                return player.ServerCountItem(a) >= 2;
            return player.ServerHasItem(a) && player.ServerHasItem(b);
        }

        static bool IsTool(ItemDefinition item)
        {
            return item != null && item.tag == "tool";
        }
    }
}
