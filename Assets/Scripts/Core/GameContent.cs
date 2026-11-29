using System.Collections.Generic;
using TradeSim.Chat;
using TradeSim.Levels;
using UnityEngine;

namespace TradeSim.Core
{
    public static class GameContent
    {
        static ItemDatabase _items;
        static GameContentCatalog _catalog;
        static EmojiAllowlist _emojis;

        public static ItemDatabase Items { get { if (_items == null) Build(); return _items; } }
        public static GameContentCatalog Catalog { get { if (_catalog == null) Build(); return _catalog; } }
        public static EmojiAllowlist Emojis { get { if (_emojis == null) Build(); return _emojis; } }
        public static int LevelCount => Catalog != null ? Catalog.levels.Count : 0;

        public static LevelDefinition GetLevel(int index) =>
            index >= 0 && index < LevelCount ? Catalog.levels[index] : null;

        public static List<CraftRecipe> GetAllRecipes() => Catalog != null
            ? new List<CraftRecipe>(Catalog.recipes) : new List<CraftRecipe>();

        public static void Build()
        {
            _items = Resources.Load<ItemDatabase>("ItemDatabase");
            _catalog = Resources.Load<GameContentCatalog>("GameContentCatalog");
            _emojis = Resources.Load<EmojiAllowlist>("EmojiAllowlist");
            if (_items != null) _items.RebuildLookup();
            if (_emojis != null) _emojis.Rebuild();
        }

        public static bool TryGetItem(string rawId, out ItemDefinition item)
        {
            string id = ItemIds.Normalize(rawId);
            item = null;
            return !string.IsNullOrEmpty(id) && Items != null && Items.TryGet(id, out item) && item != null;
        }
    }
}
