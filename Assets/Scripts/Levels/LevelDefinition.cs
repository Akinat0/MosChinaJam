using System;
using System.Collections.Generic;
using TradeSim.Core;
using UnityEngine;

namespace TradeSim.Levels
{
    [Serializable]
    public class RoleLoadout
    {
        public List<ItemDefinition> startingItems = new();
        public List<ItemDefinition> questItems = new();
    }

    [CreateAssetMenu(menuName = "TradeSim/Level Definition", fileName = "Level_")]
    public class LevelDefinition : ScriptableObject
    {
        public string levelId;
        public int maxSlots = 8;
        public bool allowOneSidedTrade = true;
        public RoleLoadout hostLoadout = new();
        public RoleLoadout clientLoadout = new();
        public List<CraftRecipe> allowedRecipes = new();

        public RoleLoadout GetLoadout(bool isHost) => isHost ? hostLoadout : clientLoadout;
    }
}
