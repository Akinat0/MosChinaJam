#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using TradeSim.Chat;
using TradeSim.Core;
using TradeSim.Levels;
using TradeSim.Network;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace TradeSim.EditorTools
{
    public static class TradeSimBootstrap
    {
        const string Root = "Assets";
        const string ItemsPath = "Assets/ScriptableObjects/Items";
        const string LevelsPath = "Assets/ScriptableObjects/Levels";
        const string ChatPath = "Assets/ScriptableObjects/Chat";
        const string ResourcesPath = "Assets/Resources";
        const string PrefabPath = "Assets/Prefabs";
        const string ArtItems = "Assets/Art/Items";

        [MenuItem("TradeSim/Initialize Content And Network", false, 10)]
        public static void Bootstrap()
        {
            EnsureFolders();
            CreateAllContent();
            CreateEmojiAllowlist();
            RebuildNetworkPrefabs();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("TradeSim content and network initialized. UI is edited in Assets/Prefabs/UI.");
        }

        [MenuItem("TradeSim/Rebuild Game Content", false, 12)]
        public static void RebuildGameContentMenu()
        {
            EnsureFolders();
            CreateAllContent();
            CreateEmojiAllowlist();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("TradeSim: game content (items/levels/emoji) rebuilt.");
        }

        public static void CreateAllContent()
        {
            var orange = CreateItem("orange", "Апельсин", new Color(1f, 0.55f, 0.1f));
            var lemon = CreateItem("lemon", "Лимон", new Color(0.95f, 0.9f, 0.2f));
            var box = CreateItem("box", "Коробка", new Color(0.72f, 0.52f, 0.28f));
            var screw = CreateItem("screw", "Винт", new Color(0.65f, 0.65f, 0.7f));
            var juicer = CreateItem("juicer", "Соковыжималка", new Color(0.35f, 0.55f, 0.75f), "tool");
            var lemonJuice = CreateItem("lemon_juice", "Сок лимона", new Color(0.95f, 0.95f, 0.35f));
            var orangeJuice = CreateItem("orange_juice", "Сок апельсина", new Color(1f, 0.65f, 0.15f));
            CreateItemDatabase(orange, lemon, box, screw, juicer, lemonJuice, orangeJuice);
            CreateLevel01(orange, lemon);
            CreateLevel02(orange, lemon, box, screw, juicer, lemonJuice, orangeJuice);
        }

        [MenuItem("TradeSim/Rebuild Network Prefabs", false, 13)]
        public static void RebuildNetworkPrefabs()
        {
            EnsureFolders();
            if (!AssetDatabase.IsValidFolder($"{ResourcesPath}/Network"))
                AssetDatabase.CreateFolder(ResourcesPath, "Network");

            CreateNetworkPrefab($"{ResourcesPath}/Network/PlayerNetwork.prefab", "PlayerNetwork", typeof(PlayerNetworkState));
            CreateNetworkPrefab($"{ResourcesPath}/Network/GameSession.prefab", "GameSession", typeof(GameSession));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Network prefabs rebuilt in Resources/Network with GlobalObjectIdHash.");
        }

        static void CreateNetworkPrefab(string path, string objectName, System.Type behaviourType)
        {
            var root = new GameObject(objectName);
            var net = root.AddComponent<NetworkObject>();
            root.AddComponent(behaviourType);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            ForceNetworkObjectHash(path);
            PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            Debug.Log($"Saved {path}");
        }

        static void ForceNetworkObjectHash(string prefabPath)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            var networkObject = contents.GetComponent<NetworkObject>();
            if (networkObject != null)
            {
                MethodInfo onValidate = typeof(NetworkObject).GetMethod(
                    "OnValidate",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                onValidate?.Invoke(networkObject, null);
                EditorUtility.SetDirty(networkObject);
            }

            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Scripts", "Assets/Art/Fonts", ArtItems, ItemsPath, LevelsPath, ChatPath,
                "Assets/ScriptableObjects/Recipes", PrefabPath + "/UI", PrefabPath + "/Network",
                ResourcesPath, "Assets/Scenes"
            };
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
                    string name = Path.GetFileName(folder);
                    if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
                        AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        static Sprite CreateColorSprite(string name, Color color)
        {
            string path = $"{ArtItems}/{name}.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                var pixels = new Color[64 * 64];
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 28f;
                    float dy = (y - 31.5f) / 28f;
                    bool inside = dx * dx + dy * dy <= 1f;
                    pixels[y * 64 + x] = inside ? color : new Color(0, 0, 0, 0);
                }

                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 64;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static string Description(string id) => id switch
        {
            "orange" => "Сочный оранжевый фрукт.", "lemon" => "Кислый жёлтый фрукт.",
            "box" => "Прочная коробка для сборки полезных вещей.", "screw" => "Металлический крепёж для сборки.",
            "juicer" => "Инструмент для получения сока. Сохраняется после использования.",
            "lemon_juice" => "Свежий сок из лимона.", "orange_juice" => "Свежий сок из апельсина.", _ => ""
        };
        static ItemDefinition CreateItem(string id, string displayName, Color color, string tag = null)
        {
            string path = $"{ItemsPath}/Item_{id}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            bool isNew = item == null;
            if (isNew)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.itemId = id;
            if (isNew) item.displayName = displayName;
            if (string.IsNullOrEmpty(item.description)) item.description = Description(id);
            item.tag = tag ?? id;
            item.sprite = CreateColorSprite(id, color);
            EditorUtility.SetDirty(item);
            return item;
        }

        static CraftRecipe CreateRecipe(string id, ItemDefinition a, ItemDefinition b, ItemDefinition result)
        {
            string path = $"Assets/ScriptableObjects/Recipes/Recipe_{id}.asset";
            var recipe = AssetDatabase.LoadAssetAtPath<CraftRecipe>(path);
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<CraftRecipe>();
                AssetDatabase.CreateAsset(recipe, path);
            }

            recipe.recipeId = id;
            recipe.ingredients = new List<ItemDefinition> { a, b };
            recipe.result = result;
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        static ItemDatabase CreateItemDatabase(params ItemDefinition[] items)
        {
            string path = $"{ResourcesPath}/ItemDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(path);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(db, path);
            }

            db.items = new List<ItemDefinition>(items);
            db.RebuildLookup();
            EditorUtility.SetDirty(db);
            return db;
        }

        static LevelDefinition CreateLevel01(ItemDefinition orange, ItemDefinition lemon)
        {
            string path = $"{LevelsPath}/Level01_OrangeLemon.asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelDefinition>();
                AssetDatabase.CreateAsset(level, path);
            }

            level.levelId = "level01_orange_lemon";
            level.maxSlots = 8;
            level.allowOneSidedTrade = true;
            level.hostLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { orange },
                questItems = new List<ItemDefinition> { lemon }
            };
            level.clientLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { lemon },
                questItems = new List<ItemDefinition> { orange }
            };
            level.allowedRecipes = new List<CraftRecipe>();
            EditorUtility.SetDirty(level);

            string resPath = $"{ResourcesPath}/Level01_OrangeLemon.asset";
            AssetDatabase.DeleteAsset(resPath);
            AssetDatabase.CopyAsset(path, resPath);
            return level;
        }

        static LevelDefinition CreateLevel02(
            ItemDefinition orange,
            ItemDefinition lemon,
            ItemDefinition box,
            ItemDefinition screw,
            ItemDefinition juicer,
            ItemDefinition lemonJuice,
            ItemDefinition orangeJuice)
        {
            var recipeJuicer = CreateRecipe("box_screw_juicer", box, screw, juicer);
            var recipeLemonJuice = CreateRecipe("juicer_lemon_juice", juicer, lemon, lemonJuice);
            var recipeOrangeJuice = CreateRecipe("juicer_orange_juice", juicer, orange, orangeJuice);

            string path = $"{LevelsPath}/Level02_Juicer.asset";
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelDefinition>();
                AssetDatabase.CreateAsset(level, path);
            }

            level.levelId = "level02_juicer";
            level.maxSlots = 8;
            level.allowOneSidedTrade = true;
            level.hostLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { box, orange },
                questItems = new List<ItemDefinition> { lemonJuice }
            };
            level.clientLoadout = new RoleLoadout
            {
                startingItems = new List<ItemDefinition> { screw, lemon },
                questItems = new List<ItemDefinition> { orangeJuice }
            };
            level.allowedRecipes = new List<CraftRecipe>
            {
                recipeJuicer,
                recipeLemonJuice,
                recipeOrangeJuice
            };
            EditorUtility.SetDirty(level);

            string resPath = $"{ResourcesPath}/Level02_Juicer.asset";
            AssetDatabase.DeleteAsset(resPath);
            AssetDatabase.CopyAsset(path, resPath);
            return level;
        }

        static EmojiAllowlist CreateEmojiAllowlist()
        {
            string path = $"{ChatPath}/EmojiAllowlist.asset";
            var list = AssetDatabase.LoadAssetAtPath<EmojiAllowlist>(path);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<EmojiAllowlist>();
                AssetDatabase.CreateAsset(list, path);
            }

            list.emojis = BuildLargeEmojiPool(400);
            list.Rebuild();
            EditorUtility.SetDirty(list);
            string resPath = $"{ResourcesPath}/EmojiAllowlist.asset";
            if (AssetDatabase.LoadAssetAtPath<EmojiAllowlist>(resPath) == null)
                AssetDatabase.CopyAsset(path, resPath);
            else
            {
                var res = AssetDatabase.LoadAssetAtPath<EmojiAllowlist>(resPath);
                res.emojis = new List<string>(list.emojis);
                res.Rebuild();
                EditorUtility.SetDirty(res);
                return res;
            }

            return AssetDatabase.LoadAssetAtPath<EmojiAllowlist>(resPath) ?? list;
        }

        static List<string> BuildLargeEmojiPool(int targetCount)
        {
            var pool = new List<string>(targetCount + 32)
            {
                "👍", "👎", "😀", "😮", "😢", "😡", "🍊", "🍋", "🍎", "🍌",
                "🍇", "🍉", "➡️", "⬅️", "⬆️", "⬇️", "🔄", "❓", "✅", "❌",
                "🤝", "🎁", "✋", "🙏", "1️⃣", "2️⃣", "3️⃣", "4️⃣", "5️⃣", "6️⃣",
                "7️⃣", "8️⃣", "9️⃣", "0️⃣"
            };

            void AddRange(int start, int end)
            {
                for (int cp = start; cp <= end && pool.Count < targetCount; cp++)
                {
                    string emoji = char.ConvertFromUtf32(cp);
                    if (!pool.Contains(emoji))
                        pool.Add(emoji);
                }
            }

            AddRange(0x1F600, 0x1F64F);
            AddRange(0x1F910, 0x1F92F);
            AddRange(0x1F970, 0x1F97F);
            AddRange(0x1F440, 0x1F4AF);
            AddRange(0x1F330, 0x1F37F);
            AddRange(0x1F400, 0x1F43F);
            AddRange(0x1F980, 0x1F9A0);
            AddRange(0x1F680, 0x1F6A8);
            AddRange(0x1F3A0, 0x1F3D3);
            AddRange(0x1F300, 0x1F32F);
            AddRange(0x1F4B0, 0x1F4FF);
            AddRange(0x1F500, 0x1F53D);
            AddRange(0x1F550, 0x1F567);
            AddRange(0x1F9B0, 0x1F9FF);
            AddRange(0x2600, 0x27BF);

            if (pool.Count > targetCount)
                pool.RemoveRange(targetCount, pool.Count - targetCount);
            return pool;
        }


        static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Lobby.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true)
            };
        }

        [MenuItem("TradeSim/Import TMP Essentials", false, 40)]
        public static void ImportTmpEssentials()
        {
            string packagePath = FindTmpEssentialPackage();
            if (string.IsNullOrEmpty(packagePath))
            {
                Debug.LogError("TMP Essential Resources.unitypackage not found.");
                return;
            }

            AssetDatabase.ImportPackage(packagePath, false);
            AssetDatabase.Refresh();
            Debug.Log("Imported TMP Essential Resources.");
        }

        static string FindTmpEssentialPackage()
        {
            string[] guids = AssetDatabase.FindAssets("TMP Essential Resources");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith(".unitypackage"))
                    return path;
            }

            string[] candidates =
            {
                "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage",
                Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage")
            };
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        [MenuItem("TradeSim/Setup TMP Color Emoji", false, 41)]
        public static void SetupTmpColorEmoji()
        {
            if (TMP_Settings.instance == null)
                ImportTmpEssentials();

            string[] guids = AssetDatabase.FindAssets("t:Font", new[] { "Assets/Art/Fonts" });
            if (guids.Length == 0)
            {
                Debug.LogError("No fonts in Assets/Art/Fonts. Add NotoColorEmoji.ttf first.");
                return;
            }

            string fontPath = AssetDatabase.GUIDToAssetPath(guids[0]);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path).Contains("NotoColorEmoji"))
                {
                    fontPath = path;
                    break;
                }
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogError($"Failed to load font at {fontPath}");
                return;
            }

            Selection.objects = new Object[] { font };
            EditorApplication.ExecuteMenuItem("Assets/Create/TextMeshPro/Font Asset/Color");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string folderPath = Path.GetDirectoryName(fontPath)?.Replace('\\', '/');
            string assetName = Path.GetFileNameWithoutExtension(fontPath);
            string colorAssetPath = $"{folderPath}/{assetName} Color.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(colorAssetPath);
            if (existing == null)
            {
                string[] colorGuids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { folderPath });
                foreach (string guid in colorGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.Contains("Color"))
                    {
                        existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                        colorAssetPath = path;
                        break;
                    }
                }
            }

            if (existing == null)
            {
                Debug.LogWarning(
                    "Color Font Asset not created automatically. Select NotoColorEmoji.ttf → Create → TextMeshPro → Font Asset → Color, then add it to Project Settings → TextMesh Pro → Fallback Emoji Text Assets.");
                return;
            }

            if (TMP_Settings.instance == null)
            {
                Debug.LogWarning($"Color font created at {colorAssetPath}. Import TMP Essentials, then add it to Fallback Emoji Text Assets.");
                return;
            }

            var so = new SerializedObject(TMP_Settings.instance);
            var fallback = so.FindProperty("m_FallbackEmojiTextAssets");
            if (fallback != null)
            {
                bool found = false;
                for (int i = 0; i < fallback.arraySize; i++)
                {
                    if (fallback.GetArrayElementAtIndex(i).objectReferenceValue == existing)
                        found = true;
                }

                if (!found)
                {
                    fallback.arraySize++;
                    fallback.GetArrayElementAtIndex(fallback.arraySize - 1).objectReferenceValue = existing;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorUtility.SetDirty(TMP_Settings.instance);
            AssetDatabase.SaveAssets();
            Debug.Log($"TMP Color Emoji ready: {colorAssetPath}");
        }
    }
}
#endif
