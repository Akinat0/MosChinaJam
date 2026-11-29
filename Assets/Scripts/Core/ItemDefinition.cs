using UnityEngine;

namespace TradeSim.Core
{
    [CreateAssetMenu(menuName = "TradeSim/Item Definition", fileName = "Item_")]
    public class ItemDefinition : ScriptableObject
    {
        public string itemId;
        public string displayName;
        [TextArea(2, 6)] public string description;
        public Sprite sprite;
        public string tag;
    }
}
