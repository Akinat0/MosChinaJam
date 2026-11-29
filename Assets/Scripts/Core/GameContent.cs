using System.Collections.Generic;
using TradeSim.Chat;
using TradeSim.Levels;
using UnityEngine;

namespace TradeSim.Core
{
    public static class GameContent
    {
        const string ItemsResource = "ItemDatabase";
        const string Level01Resource = "Level01_OrangeLemon";
        const string Level02Resource = "Level02_Juicer";
        const string EmojiResource = "EmojiAllowlist";

        static ItemDatabase _items;
        static LevelDefinition _level01;
        static LevelDefinition _level02;
        static EmojiAllowlist _emojis;

        public static ItemDatabase Items
        {
            get
            {
                if (_items == null)
                    Build();
                return _items;
            }
        }

        public static LevelDefinition Level01
        {
            get
            {
                if (_level01 == null)
                    Build();
                return _level01;
            }
        }

        public static LevelDefinition Level02
        {
            get
            {
                if (_level02 == null)
                    Build();
                return _level02;
            }
        }

        public static EmojiAllowlist Emojis
        {
            get
            {
                if (_emojis == null)
                    Build();
                return _emojis;
            }
        }

        public static int LevelCount => 2;

        public static LevelDefinition GetLevel(int index)
        {
            return index switch
            {
                0 => Level01,
                1 => Level02,
                _ => null
            };
        }

        public static List<CraftRecipe> GetAllRecipes()
        {
            var recipes = new List<CraftRecipe>();
            var ids = new HashSet<string>();
            for (int i = 0; i < LevelCount; i++)
            {
                var level = GetLevel(i);
                if (level?.allowedRecipes == null) continue;
                foreach (var recipe in level.allowedRecipes)
                {
                    if (recipe == null || recipe.ingredients == null || recipe.ingredients.Count != 2 ||
                        recipe.ingredients[0] == null || recipe.ingredients[1] == null || recipe.result == null)
                        continue;
                    if (ids.Add(recipe.recipeId)) recipes.Add(recipe);
                }
            }
            return recipes;
        }

        public static void Build()
        {
            _items = Resources.Load<ItemDatabase>(ItemsResource);
            _level01 = Resources.Load<LevelDefinition>(Level01Resource);
            _level02 = Resources.Load<LevelDefinition>(Level02Resource);
            _emojis = Resources.Load<EmojiAllowlist>(EmojiResource);

            if (_items != null)
            {
                EnsureSprites(_items);
                _items.RebuildLookup();
            }
            else
            {
                BuildProceduralItems();
            }

            if (_level01 == null)
                BuildProceduralLevel01();
            if (_level02 == null)
                BuildProceduralLevel02();

            if (_emojis == null)
                BuildProceduralEmojis();
            else
                _emojis.Rebuild();
        }

        public static bool TryGetItem(string rawId, out ItemDefinition item)
        {
            string id = ItemIds.Normalize(rawId);
            item = null;
            if (string.IsNullOrEmpty(id))
                return false;

            if (Items != null && Items.TryGet(id, out item) && item != null)
                return true;

            return false;
        }

        static void EnsureSprites(ItemDatabase database)
        {
            foreach (ItemDefinition item in database.items)
            {
                if (item == null || item.sprite != null)
                    continue;
                item.sprite = MakeCircleSprite(item.itemId, ColorFor(item.itemId));
            }
        }

        static void BuildProceduralItems()
        {
            _items = ScriptableObject.CreateInstance<ItemDatabase>();
            _items.items = new List<ItemDefinition>
            {
                MakeItem("orange", "Апельсин", new Color(1f, 0.55f, 0.1f)),
                MakeItem("lemon", "Лимон", new Color(0.95f, 0.9f, 0.2f)),
                MakeItem("box", "Коробка", new Color(0.72f, 0.52f, 0.28f)),
                MakeItem("screw", "Винт", new Color(0.65f, 0.65f, 0.7f)),
                MakeItem("juicer", "Соковыжималка", new Color(0.35f, 0.55f, 0.75f), "tool"),
                MakeItem("lemon_juice", "Сок лимона", new Color(0.95f, 0.95f, 0.35f)),
                MakeItem("orange_juice", "Сок апельсина", new Color(1f, 0.65f, 0.15f))
            };
            _items.RebuildLookup();
        }

        static void BuildProceduralLevel01()
        {
            ItemDefinition orange = Items.Get("orange");
            ItemDefinition lemon = Items.Get("lemon");
            _level01 = ScriptableObject.CreateInstance<LevelDefinition>();
            _level01.levelId = "level01_orange_lemon";
            _level01.maxSlots = 8;
            _level01.allowOneSidedTrade = true;
            _level01.hostLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { orange },
                questItems = new List<ItemDefinition> { lemon }
            };
            _level01.clientLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { lemon },
                questItems = new List<ItemDefinition> { orange }
            };
            _level01.allowedRecipes = new List<CraftRecipe>();
        }

        static void BuildProceduralLevel02()
        {
            ItemDefinition orange = Items.Get("orange");
            ItemDefinition lemon = Items.Get("lemon");
            ItemDefinition box = Items.Get("box");
            ItemDefinition screw = Items.Get("screw");
            ItemDefinition juicer = Items.Get("juicer");
            ItemDefinition lemonJuice = Items.Get("lemon_juice");
            ItemDefinition orangeJuice = Items.Get("orange_juice");

            _level02 = ScriptableObject.CreateInstance<LevelDefinition>();
            _level02.levelId = "level02_juicer";
            _level02.maxSlots = 8;
            _level02.allowOneSidedTrade = true;
            _level02.hostLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { box, orange },
                questItems = new List<ItemDefinition> { lemonJuice }
            };
            _level02.clientLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { screw, lemon },
                questItems = new List<ItemDefinition> { orangeJuice }
            };
            _level02.allowedRecipes = new List<CraftRecipe>
            {
                MakeRecipe("box_screw_juicer", box, screw, juicer),
                MakeRecipe("juicer_lemon_juice", juicer, lemon, lemonJuice),
                MakeRecipe("juicer_orange_juice", juicer, orange, orangeJuice)
            };
        }

        static void BuildProceduralEmojis()
        {
            _emojis = ScriptableObject.CreateInstance<EmojiAllowlist>();
            _emojis.emojis = new List<string>
            {
                "👍", "👎", "😀", "😮", "😢", "😡",
                "🍊", "🍋", "🍎", "🍌", "🍇", "🍉",
                "➡️", "⬅️", "⬆️", "⬇️", "🔄", "❓",
                "✅", "❌", "🤝", "🎁", "✋", "🙏",
                "1️⃣", "2️⃣", "3️⃣", "4️⃣", "5️⃣", "6️⃣"
            };
            _emojis.Rebuild();
        }

        static CraftRecipe MakeRecipe(string id, ItemDefinition a, ItemDefinition b, ItemDefinition result)
        {
            var recipe = ScriptableObject.CreateInstance<CraftRecipe>();
            recipe.recipeId = id;
            recipe.ingredients = new List<ItemDefinition> { a, b };
            recipe.result = result;
            return recipe;
        }

        static ItemDefinition MakeItem(string id, string displayName, Color color, string tag = null)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.itemId = id;
            item.displayName = displayName;
            item.description = id switch
            {
                "orange" => "Сочный оранжевый фрукт.", "lemon" => "Кислый жёлтый фрукт.",
                "box" => "Прочная коробка для сборки полезных вещей.", "screw" => "Металлический крепёж для сборки.",
                "juicer" => "Инструмент для получения сока. Сохраняется после использования.",
                "lemon_juice" => "Свежий сок из лимона.", "orange_juice" => "Свежий сок из апельсина.", _ => ""
            };
            item.tag = tag ?? id;
            item.sprite = MakeCircleSprite(id, color);
            return item;
        }

        static Color ColorFor(string itemId)
        {
            return itemId switch
            {
                "orange" => new Color(1f, 0.55f, 0.1f),
                "lemon" => new Color(0.95f, 0.9f, 0.2f),
                "box" => new Color(0.72f, 0.52f, 0.28f),
                "screw" => new Color(0.65f, 0.65f, 0.7f),
                "juicer" => new Color(0.35f, 0.55f, 0.75f),
                "lemon_juice" => new Color(0.95f, 0.95f, 0.35f),
                "orange_juice" => new Color(1f, 0.65f, 0.15f),
                _ => Color.white
            };
        }

        static Sprite MakeCircleSprite(string name, Color color)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - 31.5f) / 28f;
                float dy = (y - 31.5f) / 28f;
                pixels[y * size + x] = dx * dx + dy * dy <= 1f ? color : new Color(0, 0, 0, 0);
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
