using System.Collections.Generic;
using UnityEngine;

namespace TradeSim.Core
{
    [CreateAssetMenu(menuName = "TradeSim/Craft Recipe", fileName = "Recipe_")]
    public class CraftRecipe : ScriptableObject
    {
        public string recipeId;
        public List<ItemDefinition> ingredients = new();
        public ItemDefinition result;
    }
}
