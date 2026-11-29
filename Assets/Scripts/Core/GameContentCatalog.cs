using System.Collections.Generic;
using TradeSim.Levels;
using UnityEngine;

namespace TradeSim.Core
{
    [CreateAssetMenu(menuName = "TradeSim/Game Content Catalog", fileName = "GameContentCatalog")]
    public class GameContentCatalog : ScriptableObject
    {
        public List<LevelDefinition> levels = new();
        public List<CraftRecipe> recipes = new();
    }
}
