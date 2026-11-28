#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using TradeSim.Chat;
using TradeSim.Core;
using TradeSim.Levels;
using TradeSim.Network;
using TradeSim.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        [MenuItem("TradeSim/Bootstrap Project")]
        public static void Bootstrap()
        {
            EnsureFolders();
            CreateAllContent();
            CreateEmojiAllowlist();
            RebuildNetworkPrefabs();
            PrefabSceneBuilder.BuildAll();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("TradeSim", "Bootstrap complete.\nOpen Scenes/Lobby and press Play.\n\nFor color emoji: import Noto Color Emoji TTF into Art/Fonts, then TradeSim/Setup TMP Color Emoji.", "OK");
        }

        [MenuItem("TradeSim/Create Level 02 Content")]
        public static void CreateLevel02Menu()
        {
            EnsureFolders();
            CreateAllContent();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("TradeSim", "Level 02 content created/updated.", "OK");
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

        [MenuItem("TradeSim/Rebuild Network Prefabs")]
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

        static ItemDefinition CreateItem(string id, string displayName, Color color, string tag = null)
        {
            string path = $"{ItemsPath}/Item_{id}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.itemId = id;
            item.displayName = displayName;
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

            list.emojis = new List<string>
            {
                "👍", "👎", "😀", "😮", "😢", "😡",
                "🍊", "🍋", "🍎", "🍌", "🍇", "🍉",
                "➡️", "⬅️", "⬆️", "⬇️", "🔄", "❓",
                "✅", "❌", "🤝", "🎁", "✋", "🙏",
                "1️⃣", "2️⃣", "3️⃣", "4️⃣", "5️⃣", "6️⃣"
            };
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


        static GameObject CreatePlayerPrefab()
        {
            RebuildNetworkPrefabs();
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{ResourcesPath}/Network/PlayerNetwork.prefab");
        }

        static void EnsureNetworkManager(Scene scene, GameObject playerPrefab)
        {
            NetworkManager existing = Object.FindAnyObjectByType<NetworkManager>();
            GameObject go;
            if (existing == null)
            {
                go = new GameObject("NetworkManager");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<NetworkManager>();
                go.AddComponent<UnityTransport>();
                go.AddComponent<NetworkStartup>();
            }
            else
            {
                go = existing.gameObject;
                if (go.GetComponent<UnityTransport>() == null)
                    go.AddComponent<UnityTransport>();
                if (go.GetComponent<NetworkStartup>() == null)
                    go.AddComponent<NetworkStartup>();
            }

            var nm = go.GetComponent<NetworkManager>();
            nm.NetworkConfig.PlayerPrefab = playerPrefab;
            nm.NetworkConfig.EnableSceneManagement = true;
            EditorUtility.SetDirty(nm);
        }

        static void CreateLobbyScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EnsureNetworkManager(scene, playerPrefab);

            if (Object.FindAnyObjectByType<RelayBootstrap>() == null)
            {
                var relay = new GameObject("RelayBootstrap");
                relay.AddComponent<RelayBootstrap>();
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var bg = UiFactory.CreatePanel("Background", canvasGo.transform, UiFactory.BgBlue);
            UiFactory.Stretch(bg.rectTransform);

            var title = UiFactory.CreateText("Title", canvasGo.transform, "Trade Sim Lobby", 48f);
            UiFactory.SetAnchors(title.rectTransform, new Vector2(0.2f, 0.8f), new Vector2(0.8f, 0.95f), Vector2.zero, Vector2.zero);

            var hostBtn = UiFactory.CreateButton("HostButton", canvasGo.transform, "Создать комнату");
            UiFactory.SetAnchors(hostBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.62f), new Vector2(0.65f, 0.70f), Vector2.zero, Vector2.zero);

            var inputGo = UiFactory.CreatePanel("JoinInput", canvasGo.transform, Color.white);
            UiFactory.SetAnchors(inputGo.rectTransform, new Vector2(0.35f, 0.52f), new Vector2(0.65f, 0.60f), Vector2.zero, Vector2.zero);
            var input = inputGo.gameObject.AddComponent<TMP_InputField>();
            var inputText = UiFactory.CreateText("Text", inputGo.transform, "", 28f);
            inputText.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(inputText.rectTransform, 10f);
            var placeholder = UiFactory.CreateText("Placeholder", inputGo.transform, "Join code", 28f);
            placeholder.alignment = TextAlignmentOptions.Center;
            placeholder.color = new Color(0.3f, 0.3f, 0.3f, 0.6f);
            UiFactory.Stretch(placeholder.rectTransform, 10f);
            input.textViewport = inputGo.rectTransform;
            input.textComponent = inputText;
            input.placeholder = placeholder;

            var joinBtn = UiFactory.CreateButton("JoinButton", canvasGo.transform, "Войти");
            UiFactory.SetAnchors(joinBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.42f), new Vector2(0.65f, 0.50f), Vector2.zero, Vector2.zero);

            var startBtn = UiFactory.CreateButton("StartButton", canvasGo.transform, "Старт игры");
            UiFactory.SetAnchors(startBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.30f), new Vector2(0.65f, 0.38f), Vector2.zero, Vector2.zero);

            var codeDisplay = UiFactory.CreateText("JoinCodeDisplay", canvasGo.transform, "CODE: ----", 36f);
            UiFactory.SetAnchors(codeDisplay.rectTransform, new Vector2(0.2f, 0.20f), new Vector2(0.8f, 0.28f), Vector2.zero, Vector2.zero);
            codeDisplay.raycastTarget = true;
            var copyCodeBtn = codeDisplay.gameObject.AddComponent<Button>();
            copyCodeBtn.transition = Selectable.Transition.None;

            var status = UiFactory.CreateText("Status", canvasGo.transform, "", 24f);
            UiFactory.SetAnchors(status.rectTransform, new Vector2(0.1f, 0.08f), new Vector2(0.9f, 0.18f), Vector2.zero, Vector2.zero);

            var lobby = canvasGo.AddComponent<LobbyUI>();
            var so = new SerializedObject(lobby);
            so.FindProperty("joinCodeInput").objectReferenceValue = input;
            so.FindProperty("statusText").objectReferenceValue = status;
            so.FindProperty("joinCodeDisplay").objectReferenceValue = codeDisplay;
            so.FindProperty("copyCodeButton").objectReferenceValue = copyCodeBtn;
            so.FindProperty("hostButton").objectReferenceValue = hostBtn;
            so.FindProperty("joinButton").objectReferenceValue = joinBtn;
            so.FindProperty("startGameButton").objectReferenceValue = startBtn;
            so.FindProperty("gameSceneName").stringValue = "Game";
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Lobby.unity");
        }

        static void CreateGameScene(
            LevelDefinition level,
            ItemDatabase database,
            EmojiAllowlist allowlist,
            GameObject slotPrefab,
            GameObject bubblePrefab,
            GameObject emojiPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var sessionGo = new GameObject("GameSession");
            var session = sessionGo.AddComponent<NetworkObject>();
            var gameSession = sessionGo.AddComponent<GameSession>();
            var sessionSo = new SerializedObject(gameSession);
            sessionSo.FindProperty("level").objectReferenceValue = level;
            sessionSo.FindProperty("itemDatabase").objectReferenceValue = database;
            sessionSo.FindProperty("emojiAllowlist").objectReferenceValue = allowlist;
            sessionSo.ApplyModifiedPropertiesWithoutUndo();

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var bg = UiFactory.CreatePanel("Background", canvasGo.transform, UiFactory.BgBlue);
            UiFactory.Stretch(bg.rectTransform);

            var left = CreateColumn(canvasGo.transform, "LeftColumn", new Vector2(0.02f, 0.04f), new Vector2(0.30f, 0.96f));
            var center = CreateColumn(canvasGo.transform, "CenterColumn", new Vector2(0.32f, 0.04f), new Vector2(0.68f, 0.96f));
            var right = CreateColumn(canvasGo.transform, "RightColumn", new Vector2(0.70f, 0.04f), new Vector2(0.98f, 0.96f));

            var craftLabel = UiFactory.CreateText("CraftLabel", left.transform, "[  ] + [  ] = [  ]", 28f);
            UiFactory.SetAnchors(craftLabel.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);

            var craftA = CreateOfferSlot("CraftA", left.transform, new Vector2(0.08f, 0.72f), new Vector2(0.30f, 0.86f));
            var craftB = CreateOfferSlot("CraftB", left.transform, new Vector2(0.38f, 0.72f), new Vector2(0.60f, 0.86f));
            var craftResult = CreateOfferSlot("CraftResult", left.transform, new Vector2(0.70f, 0.72f), new Vector2(0.92f, 0.86f));
            var craftBtn = UiFactory.CreateButton("CraftButton", left.transform, "Крафт");
            UiFactory.SetAnchors(craftBtn.GetComponent<RectTransform>(), new Vector2(0.1f, 0.62f), new Vector2(0.45f, 0.70f), Vector2.zero, Vector2.zero);
            var clearCraftBtn = UiFactory.CreateButton("ClearCraftButton", left.transform, "Сброс");
            UiFactory.SetAnchors(clearCraftBtn.GetComponent<RectTransform>(), new Vector2(0.55f, 0.62f), new Vector2(0.9f, 0.70f), Vector2.zero, Vector2.zero);

            var leftPool = UiFactory.CreatePanel("CraftPoolHint", left.transform, new Color(1, 1, 1, 0.1f));
            UiFactory.SetAnchors(leftPool.rectTransform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.58f), Vector2.zero, Vector2.zero);
            UiFactory.CreateText("Hint", leftPool.transform, "Выбери предметы\nиз инвентаря", 22f);

            var inventoryRoot = UiFactory.CreatePanel("InventoryGrid", center.transform, new Color(1, 1, 1, 0.08f));
            UiFactory.SetAnchors(inventoryRoot.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero);
            var grid = inventoryRoot.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(90, 90);
            grid.spacing = new Vector2(12, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(12, 12, 12, 12);

            var myOffer = CreateOfferSlot("MyOffer", center.transform, new Vector2(0.15f, 0.22f), new Vector2(0.35f, 0.36f));
            var partnerOffer = CreateOfferSlot("PartnerOffer", center.transform, new Vector2(0.65f, 0.22f), new Vector2(0.85f, 0.36f));
            UiFactory.CreateText("TradeLabel", center.transform, "Обмен", 26f);

            var clearOffer = UiFactory.CreateButton("ClearOffer", center.transform, "Убрать");
            UiFactory.SetAnchors(clearOffer.GetComponent<RectTransform>(), new Vector2(0.1f, 0.10f), new Vector2(0.4f, 0.18f), Vector2.zero, Vector2.zero);
            var confirm = UiFactory.CreateButton("ConfirmTrade", center.transform, "Подтвердить");
            UiFactory.SetAnchors(confirm.GetComponent<RectTransform>(), new Vector2(0.6f, 0.10f), new Vector2(0.9f, 0.18f), Vector2.zero, Vector2.zero);
            var tradeStatus = UiFactory.CreateText("TradeStatus", center.transform, "", 20f);
            UiFactory.SetAnchors(tradeStatus.rectTransform, new Vector2(0.1f, 0.02f), new Vector2(0.9f, 0.09f), Vector2.zero, Vector2.zero);

            var questStatus = UiFactory.CreateText("QuestStatus", right.transform, "Задание", 24f);
            UiFactory.SetAnchors(questStatus.rectTransform, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);
            var questIcons = UiFactory.CreatePanel("QuestIcons", right.transform, new Color(1, 1, 1, 0.08f));
            UiFactory.SetAnchors(questIcons.rectTransform, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.90f), Vector2.zero, Vector2.zero);
            var questLayout = questIcons.gameObject.AddComponent<HorizontalLayoutGroup>();
            questLayout.childAlignment = TextAnchor.MiddleCenter;
            questLayout.spacing = 8f;

            var chatScroll = UiFactory.CreateScroll("ChatScroll", right.transform, out var chatContent);
            UiFactory.SetAnchors(chatScroll.GetComponent<RectTransform>(), new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.76f), Vector2.zero, Vector2.zero);

            var composeBg = UiFactory.CreatePanel("ChatCompose", right.transform, new Color(1f, 1f, 1f, 0.12f));
            UiFactory.SetAnchors(composeBg.rectTransform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero);
            var composeLayout = composeBg.gameObject.AddComponent<VerticalLayoutGroup>();
            composeLayout.padding = new RectOffset(8, 8, 8, 8);
            composeLayout.spacing = 8f;
            composeLayout.childAlignment = TextAnchor.UpperCenter;
            composeLayout.childForceExpandWidth = true;
            composeLayout.childForceExpandHeight = false;
            composeLayout.childControlWidth = true;
            composeLayout.childControlHeight = true;
            var composeIconsPanel = UiFactory.CreatePanel("ComposeIcons", composeBg.transform, new Color(1f, 1f, 1f, 0.08f));
            var composeIconsLe = composeIconsPanel.gameObject.AddComponent<LayoutElement>();
            composeIconsLe.flexibleWidth = 1f;
            composeIconsLe.flexibleHeight = 1f;
            composeIconsLe.minHeight = 56f;
            var composeIconsLayout = composeIconsPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            composeIconsLayout.spacing = 4f;
            composeIconsLayout.childAlignment = TextAnchor.MiddleLeft;
            composeIconsLayout.childForceExpandWidth = false;
            var sendChatBtn = UiFactory.CreateButton("SendChatButton", composeBg.transform, "Отправить");
            var sendLe = sendChatBtn.gameObject.AddComponent<LayoutElement>();
            sendLe.flexibleWidth = 1f;
            sendLe.preferredHeight = 44f;

            var emojiScroll = UiFactory.CreateScroll("EmojiScroll", right.transform, out var emojiContent, verticalLayout: false);
            UiFactory.SetAnchors(emojiScroll.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.22f), Vector2.zero, Vector2.zero);
            var emojiGrid = emojiContent.gameObject.AddComponent<GridLayoutGroup>();
            emojiGrid.cellSize = new Vector2(64, 64);
            emojiGrid.spacing = new Vector2(8, 8);
            emojiGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            emojiGrid.constraintCount = 4;
            emojiGrid.padding = new RectOffset(8, 8, 8, 8);
            emojiContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            emojiScroll.vertical = true;

            var winPanel = UiFactory.CreatePanel("WinPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.65f));
            UiFactory.Stretch(winPanel.rectTransform);
            winPanel.gameObject.SetActive(false);
            var winText = UiFactory.CreateText("WinText", winPanel.transform, "Уровень пройден!", 54f);
            UiFactory.SetAnchors(winText.rectTransform, new Vector2(0.1f, 0.55f), new Vector2(0.9f, 0.8f), Vector2.zero, Vector2.zero);
            var nextLevelBtn = UiFactory.CreateButton("NextLevelButton", winPanel.transform, "Уровень 2");
            UiFactory.SetAnchors(nextLevelBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.35f), new Vector2(0.65f, 0.48f), Vector2.zero, Vector2.zero);
            nextLevelBtn.gameObject.SetActive(false);

            var leaveBtn = UiFactory.CreateButton("LeaveToLobby", canvasGo.transform, "В лобби");
            UiFactory.SetAnchors(leaveBtn.GetComponent<RectTransform>(), new Vector2(0.02f, 0.94f), new Vector2(0.14f, 0.99f), Vector2.zero, Vector2.zero);

            var hud = canvasGo.AddComponent<GameHud>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("inventoryGrid").objectReferenceValue = inventoryRoot.transform;
            hudSo.FindProperty("itemSlotPrefab").objectReferenceValue = slotPrefab;
            hudSo.FindProperty("myOfferImage").objectReferenceValue = myOffer;
            hudSo.FindProperty("partnerOfferImage").objectReferenceValue = partnerOffer;
            hudSo.FindProperty("clearOfferButton").objectReferenceValue = clearOffer;
            hudSo.FindProperty("confirmTradeButton").objectReferenceValue = confirm;
            hudSo.FindProperty("tradeStatusText").objectReferenceValue = tradeStatus;
            hudSo.FindProperty("questIconsRoot").objectReferenceValue = questIcons.transform;
            hudSo.FindProperty("questStatusText").objectReferenceValue = questStatus;
            hudSo.FindProperty("craftSlotA").objectReferenceValue = craftA;
            hudSo.FindProperty("craftSlotB").objectReferenceValue = craftB;
            hudSo.FindProperty("craftResult").objectReferenceValue = craftResult;
            hudSo.FindProperty("craftButton").objectReferenceValue = craftBtn;
            hudSo.FindProperty("clearCraftButton").objectReferenceValue = clearCraftBtn;
            hudSo.FindProperty("chatContent").objectReferenceValue = chatContent;
            hudSo.FindProperty("chatBubblePrefab").objectReferenceValue = bubblePrefab;
            hudSo.FindProperty("emojiGrid").objectReferenceValue = emojiContent;
            hudSo.FindProperty("emojiButtonPrefab").objectReferenceValue = emojiPrefab;
            hudSo.FindProperty("chatComposeIcons").objectReferenceValue = composeIconsPanel.transform;
            hudSo.FindProperty("sendChatButton").objectReferenceValue = sendChatBtn;
            hudSo.FindProperty("winPanel").objectReferenceValue = winPanel.gameObject;
            hudSo.FindProperty("winText").objectReferenceValue = winText;
            hudSo.FindProperty("nextLevelButton").objectReferenceValue = nextLevelBtn;
            hudSo.FindProperty("leaveToLobbyButton").objectReferenceValue = leaveBtn;
            hudSo.FindProperty("lobbySceneName").stringValue = "Lobby";
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Game.unity");
        }

        static Image CreateColumn(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var panel = UiFactory.CreatePanel(name, parent, new Color(0.2f, 0.35f, 0.7f, 0.55f));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = UiFactory.BorderRed;
            outline.effectDistance = new Vector2(4, -4);
            UiFactory.SetAnchors(panel.rectTransform, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            return panel;
        }

        static Image CreateOfferSlot(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var slot = UiFactory.CreatePanel(name + "Bg", parent, UiFactory.SlotTan);
            UiFactory.SetAnchors(slot.rectTransform, min, max, Vector2.zero, Vector2.zero);
            var iconGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(slot.transform, false);
            var icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.enabled = false;
            UiFactory.Stretch(icon.rectTransform, 6f);
            return icon;
        }

        static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Lobby.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true)
            };
        }

        [MenuItem("TradeSim/Import TMP Essentials")]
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

        [MenuItem("TradeSim/Setup TMP Color Emoji")]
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
