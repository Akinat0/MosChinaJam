using System.Collections.Generic;
using UnityEngine;

namespace TradeSim.Core
{
    [CreateAssetMenu(menuName = "TradeSim/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabase : ScriptableObject
    {
        public List<ItemDefinition> items = new();

        readonly Dictionary<string, ItemDefinition> _byId = new();

        public void RebuildLookup()
        {
            _byId.Clear();
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.itemId))
                    continue;
                _byId[item.itemId] = item;
            }
        }

        public ItemDefinition Get(string itemId)
        {
            if (_byId.Count == 0)
                RebuildLookup();
            return _byId.TryGetValue(itemId, out var item) ? item : null;
        }

        public bool TryGet(string itemId, out ItemDefinition item)
        {
            if (_byId.Count == 0)
                RebuildLookup();
            return _byId.TryGetValue(itemId, out item);
        }
    }
}
