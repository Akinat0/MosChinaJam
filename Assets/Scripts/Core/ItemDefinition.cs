using UnityEngine;

namespace TradeSim.Core
{
    [CreateAssetMenu(menuName = "TradeSim/Item Definition", fileName = "Item_")]
    public class ItemDefinition : ScriptableObject
    {
        public string itemId;
        public string displayName;
        public Sprite sprite;
        public string tag;
    }
}
