using System.Collections.Generic;
using System.Text;
using TMPro;
using TradeSim.Chat;
using TradeSim.Core;
using TradeSim.Levels;
using TradeSim.Network;
using TradeSim.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TradeSim.EditorTools
{
    public static class PrefabSceneBuilder
    {
        const string UiPrefabFolder = "Assets/Prefabs/UI";
        const string SceneLobby = "Assets/Scenes/Lobby.unity";
        const string SceneGame = "Assets/Scenes/Game.unity";

        [MenuItem("TradeSim/Build Prefabs And Wire Scenes", false, 14)]
        public static void BuildAll()
        {
            EnsureFolders();
            WireGameSessionPrefab();
            ChatEmojiIconView emojiIcon = BuildChatEmojiIconPrefab();
            DragGhostView dragGhost = BuildDragGhostPrefab();
            ItemSlotView itemSlot = BuildItemSlotPrefab(dragGhost);
            ChatBubbleView chatBubble = BuildChatBubblePrefab(emojiIcon);
            EmojiButtonView emojiButton = BuildEmojiButtonPrefab();
            Image questIcon = BuildQuestIconPrefab();

            if (itemSlot == null || chatBubble == null || emojiButton == null)
                throw new System.Exception($"UI prefab build failed. itemSlot={itemSlot!=null} chatBubble={chatBubble!=null} emojiButton={emojiButton!=null}");

            GameObject lobbyCanvas = BuildLobbyCanvasPrefab();
            GameObject gameCanvas = BuildGameCanvasPrefab(itemSlot, chatBubble, emojiButton, questIcon, emojiIcon, dragGhost);

            WireLobbyScene(lobbyCanvas);
            WireGameScene(gameCanvas);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ItemSlotPrefabUpgrade.Apply();
            string report = ValidateAll();
            Debug.Log(report);
            if (report.Contains("MISSING:"))
                throw new System.Exception(report);
        }

        static void WireGameSessionPrefab()
        {
            const string path = "Assets/Resources/Network/GameSession.prefab";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
                return;

            var session = go.GetComponent<GameSession>();
            if (session == null)
                return;

            var so = new SerializedObject(session);
            so.FindProperty("level").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/Resources/Level01_OrangeLemon.asset");
            so.FindProperty("itemDatabase").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Resources/ItemDatabase.asset");
            so.FindProperty("emojiAllowlist").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<EmojiAllowlist>("Assets/Resources/EmojiAllowlist.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(session);
            PrefabUtility.SavePrefabAsset(go);
        }

        [MenuItem("TradeSim/Validate Prefab References", false, 15)]
        public static void ValidateMenu()
        {
            EditorUtility.DisplayDialog("TradeSim Validate", ValidateAll(), "OK");
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(UiPrefabFolder))
                AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Network"))
                AssetDatabase.CreateFolder("Assets/Resources", "Network");
        }

        static RelayBootstrap EnsureRelayBootstrapPrefab()
        {
            const string path = "Assets/Resources/Network/RelayBootstrap.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<RelayBootstrap>(path);
            if (existing != null)
                return existing;

            var root = new GameObject("RelayBootstrap", typeof(RelayBootstrap));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<RelayBootstrap>();
        }

        static ChatEmojiIconView BuildChatEmojiIconPrefab()
        {
            var root = new GameObject("ChatEmojiIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(ChatEmojiIconView));
            var image = root.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = false;
            var le = root.GetComponent<LayoutElement>();
            le.preferredWidth = ChatBubbleView.EmojiSize;
            le.preferredHeight = ChatBubbleView.EmojiSize;
            le.minWidth = ChatBubbleView.EmojiSize;
            le.minHeight = ChatBubbleView.EmojiSize;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;

            var textGo = new GameObject("Fallback", typeof(RectTransform));
            textGo.transform.SetParent(root.transform, false);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = ChatBubbleView.EmojiSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.emojiFallbackSupport = true;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;
            tmp.gameObject.SetActive(false);
            UiFactory.Stretch(tmp.rectTransform);

            var view = root.GetComponent<ChatEmojiIconView>();
            view.Bind(image, tmp);
            root.SetActive(false);

            string path = $"{UiPrefabFolder}/ChatEmojiIcon.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ChatEmojiIconView>();
        }

        static DragGhostView BuildDragGhostPrefab()
        {
            var root = new GameObject("DragGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(DragGhostView));
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(72, 72);
            var image = root.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            var group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0.9f;
            var view = root.GetComponent<DragGhostView>();
            view.Bind(image, group);
            root.SetActive(false);

            string path = $"{UiPrefabFolder}/DragGhost.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<DragGhostView>();
        }

        static ItemSlotView BuildItemSlotPrefab(DragGhostView ghostPrefab)
        {
            var root = new GameObject("ItemSlot", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(ItemDragSource), typeof(ItemSlotView));
            var bg = root.GetComponent<Image>();
            bg.color = UiFactory.SlotTan;
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(90, 90);
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(root.transform, false);
            var icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.enabled = false;
            icon.raycastTarget = false;
            UiFactory.Stretch(icon.rectTransform, 8f);

            var drag = root.GetComponent<ItemDragSource>();
            var dragSo = new SerializedObject(drag);
            dragSo.FindProperty("icon").objectReferenceValue = icon;
            dragSo.FindProperty("ghostPrefab").objectReferenceValue = ghostPrefab;
            dragSo.FindProperty("dragThreshold").floatValue = 12f;
            dragSo.ApplyModifiedPropertiesWithoutUndo();

            var view = root.GetComponent<ItemSlotView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("icon").objectReferenceValue = icon;
            viewSo.FindProperty("drag").objectReferenceValue = drag;
            viewSo.FindProperty("canvasGroup").objectReferenceValue = group;
            viewSo.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);

            string path = $"{UiPrefabFolder}/ItemSlot.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            var viewResult = prefab.GetComponent<ItemSlotView>();
            if (viewResult == null)
                throw new System.Exception("ItemSlot prefab missing ItemSlotView after save");
            return viewResult;
        }

        static ChatBubbleView BuildChatBubblePrefab(ChatEmojiIconView emojiIconPrefab)
        {
            var root = new GameObject("ChatBubble", typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(HorizontalLayoutGroup), typeof(ChatBubbleView));
            var bg = root.GetComponent<Image>();
            bg.color = new Color(0.95f, 0.9f, 0.75f);
            root.GetComponent<LayoutElement>().preferredHeight = 48f;
            root.GetComponent<LayoutElement>().minHeight = 48f;
            var rootLayout = root.GetComponent<HorizontalLayoutGroup>();
            rootLayout.childAlignment = TextAnchor.MiddleLeft;
            rootLayout.padding = new RectOffset(8, 8, 4, 4);
            rootLayout.spacing = 4f;
            rootLayout.childForceExpandWidth = false;
            rootLayout.childForceExpandHeight = false;

            var iconsGo = new GameObject("Icons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            iconsGo.transform.SetParent(root.transform, false);
            var iconsLayout = iconsGo.GetComponent<HorizontalLayoutGroup>();
            iconsLayout.childAlignment = TextAnchor.MiddleLeft;
            iconsLayout.spacing = 2f;
            iconsLayout.childForceExpandWidth = false;
            iconsLayout.childForceExpandHeight = false;
            iconsLayout.childControlWidth = true;
            iconsLayout.childControlHeight = true;
            var iconsLe = iconsGo.GetComponent<LayoutElement>();
            iconsLe.flexibleWidth = 1f;
            iconsLe.minHeight = ChatBubbleView.EmojiSize;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(LayoutElement));
            textGo.transform.SetParent(root.transform, false);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "";
            tmp.fontSize = ChatBubbleView.EmojiSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.emojiFallbackSupport = true;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;
            var textLe = textGo.GetComponent<LayoutElement>();
            textLe.flexibleWidth = 1f;
            textLe.minHeight = ChatBubbleView.EmojiSize;

            var view = root.GetComponent<ChatBubbleView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("background").objectReferenceValue = bg;
            viewSo.FindProperty("iconsRoot").objectReferenceValue = iconsGo.transform;
            viewSo.FindProperty("label").objectReferenceValue = tmp;
            viewSo.FindProperty("emojiIconPrefab").objectReferenceValue = emojiIconPrefab;
            viewSo.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);

            string path = $"{UiPrefabFolder}/ChatBubble.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            var viewResult = prefab.GetComponent<ChatBubbleView>();
            if (viewResult == null)
                throw new System.Exception("ChatBubble prefab missing ChatBubbleView after save");
            return viewResult;
        }

        static EmojiButtonView BuildEmojiButtonPrefab()
        {
            var root = new GameObject("EmojiButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(EmojiButtonView));
            root.GetComponent<Image>().color = UiFactory.SlotTan;
            var le = root.GetComponent<LayoutElement>();
            le.preferredWidth = 44;
            le.preferredHeight = 44;
            le.minWidth = 44;
            le.minHeight = 44;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(root.transform, false);
            var icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.enabled = false;
            icon.raycastTarget = false;
            UiFactory.Stretch(icon.rectTransform, 6f);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(root.transform, false);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "";
            tmp.fontSize = 32;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.emojiFallbackSupport = true;
            tmp.raycastTarget = false;
            UiFactory.Stretch(tmp.rectTransform);

            var button = root.GetComponent<Button>();
            var view = root.GetComponent<EmojiButtonView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("icon").objectReferenceValue = icon;
            viewSo.FindProperty("label").objectReferenceValue = tmp;
            viewSo.FindProperty("button").objectReferenceValue = button;
            viewSo.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);

            string path = $"{UiPrefabFolder}/EmojiButton.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            var viewResult = prefab.GetComponent<EmojiButtonView>();
            if (viewResult == null)
                throw new System.Exception("EmojiButton prefab missing EmojiButtonView after save");
            return viewResult;
        }

        static Image BuildQuestIconPrefab()
        {
            var root = new GameObject("QuestIcon", typeof(RectTransform), typeof(Image));
            var image = root.GetComponent<Image>();
            image.preserveAspect = true;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(64, 64);
            root.SetActive(false);
            string path = $"{UiPrefabFolder}/QuestIcon.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Image>();
        }

        static GameObject BuildLobbyCanvasPrefab()
        {
            var canvasGo = new GameObject("LobbyCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(LobbyUI), typeof(LobbySceneInstaller));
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
            UiFactory.SetAnchors(hostBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.72f), new Vector2(0.65f, 0.80f), Vector2.zero, Vector2.zero);

            var hotseatBtn = UiFactory.CreateButton("HotseatButton", canvasGo.transform, "Вдвоём на одном ПК");
            UiFactory.SetAnchors(hotseatBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.63f), new Vector2(0.65f, 0.71f), Vector2.zero, Vector2.zero);

            var localHostBtn = UiFactory.CreateButton("LocalHostButton", canvasGo.transform, "Local Host");
            UiFactory.SetAnchors(localHostBtn.GetComponent<RectTransform>(), new Vector2(0.18f, 0.54f), new Vector2(0.48f, 0.61f), Vector2.zero, Vector2.zero);
            var localJoinBtn = UiFactory.CreateButton("LocalJoinButton", canvasGo.transform, "Local Join");
            UiFactory.SetAnchors(localJoinBtn.GetComponent<RectTransform>(), new Vector2(0.52f, 0.54f), new Vector2(0.82f, 0.61f), Vector2.zero, Vector2.zero);

            var inputGo = UiFactory.CreatePanel("JoinInput", canvasGo.transform, Color.white);
            UiFactory.SetAnchors(inputGo.rectTransform, new Vector2(0.35f, 0.45f), new Vector2(0.65f, 0.53f), Vector2.zero, Vector2.zero);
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
            UiFactory.SetAnchors(joinBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.36f), new Vector2(0.65f, 0.44f), Vector2.zero, Vector2.zero);

            var startBtn = UiFactory.CreateButton("StartButton", canvasGo.transform, "Старт игры");
            UiFactory.SetAnchors(startBtn.GetComponent<RectTransform>(), new Vector2(0.35f, 0.27f), new Vector2(0.65f, 0.35f), Vector2.zero, Vector2.zero);

            var codeBg = UiFactory.CreatePanel("JoinCodeDisplay", canvasGo.transform, UiFactory.SlotTan);
            UiFactory.SetAnchors(codeBg.rectTransform, new Vector2(0.2f, 0.18f), new Vector2(0.8f, 0.26f), Vector2.zero, Vector2.zero);
            var copyCodeBtn = codeBg.gameObject.AddComponent<Button>();
            copyCodeBtn.targetGraphic = codeBg;
            copyCodeBtn.transition = Selectable.Transition.None;
            var codeDisplay = UiFactory.CreateText("CodeLabel", codeBg.transform, "CODE: ----", 36f);
            codeDisplay.raycastTarget = false;
            UiFactory.Stretch(codeDisplay.rectTransform, 4f);

            var latencyLabel = UiFactory.CreateText("LatencyLabel", canvasGo.transform, "Ping sim: 0 ms", 18f);
            UiFactory.SetAnchors(latencyLabel.rectTransform, new Vector2(0.1f, 0.12f), new Vector2(0.4f, 0.17f), Vector2.zero, Vector2.zero);
            var latency0 = UiFactory.CreateButton("Latency0", canvasGo.transform, "0");
            UiFactory.SetAnchors(latency0.GetComponent<RectTransform>(), new Vector2(0.42f, 0.12f), new Vector2(0.52f, 0.17f), Vector2.zero, Vector2.zero);
            var latency100 = UiFactory.CreateButton("Latency100", canvasGo.transform, "100");
            UiFactory.SetAnchors(latency100.GetComponent<RectTransform>(), new Vector2(0.54f, 0.12f), new Vector2(0.66f, 0.17f), Vector2.zero, Vector2.zero);
            var latency250 = UiFactory.CreateButton("Latency250", canvasGo.transform, "250");
            UiFactory.SetAnchors(latency250.GetComponent<RectTransform>(), new Vector2(0.68f, 0.12f), new Vector2(0.80f, 0.17f), Vector2.zero, Vector2.zero);

            var status = UiFactory.CreateText("Status", canvasGo.transform, "", 22f);
            UiFactory.SetAnchors(status.rectTransform, new Vector2(0.1f, 0.02f), new Vector2(0.9f, 0.11f), Vector2.zero, Vector2.zero);

            var lobby = canvasGo.GetComponent<LobbyUI>();
            var lobbySo = new SerializedObject(lobby);
            lobbySo.FindProperty("joinCodeInput").objectReferenceValue = input;
            lobbySo.FindProperty("statusText").objectReferenceValue = status;
            lobbySo.FindProperty("joinCodeDisplay").objectReferenceValue = codeDisplay;
            lobbySo.FindProperty("copyCodeButton").objectReferenceValue = copyCodeBtn;
            lobbySo.FindProperty("hostButton").objectReferenceValue = hostBtn;
            lobbySo.FindProperty("joinButton").objectReferenceValue = joinBtn;
            lobbySo.FindProperty("startGameButton").objectReferenceValue = startBtn;
            lobbySo.FindProperty("hotseatButton").objectReferenceValue = hotseatBtn;
            lobbySo.FindProperty("localHostButton").objectReferenceValue = localHostBtn;
            lobbySo.FindProperty("localJoinButton").objectReferenceValue = localJoinBtn;
            lobbySo.FindProperty("latency0Button").objectReferenceValue = latency0;
            lobbySo.FindProperty("latency100Button").objectReferenceValue = latency100;
            lobbySo.FindProperty("latency250Button").objectReferenceValue = latency250;
            lobbySo.FindProperty("latencyLabel").objectReferenceValue = latencyLabel;
            lobbySo.FindProperty("gameSceneName").stringValue = "Game";
            lobbySo.ApplyModifiedPropertiesWithoutUndo();

            var relayPrefab = EnsureRelayBootstrapPrefab();
            var installer = canvasGo.GetComponent<LobbySceneInstaller>();
            var installerSo = new SerializedObject(installer);
            installerSo.FindProperty("lobbyUi").objectReferenceValue = lobby;
            installerSo.FindProperty("relayBootstrapPrefab").objectReferenceValue = relayPrefab;
            installerSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{UiPrefabFolder}/LobbyCanvas.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, path);
            Object.DestroyImmediate(canvasGo);
            return prefab;
        }

        static GameObject BuildGameCanvasPrefab(
            ItemSlotView itemSlot,
            ChatBubbleView chatBubble,
            EmojiButtonView emojiButton,
            Image questIcon,
            ChatEmojiIconView emojiIcon,
            DragGhostView dragGhost)
        {
            var canvasGo = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(GameHud), typeof(GameSceneInstaller));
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

            UiFactory.CreateText("CraftLabel", left.transform, "[  ] + [  ] = [  ]", 28f);
            var craftA = CreateOfferSlot("CraftA", left.transform, new Vector2(0.08f, 0.72f), new Vector2(0.30f, 0.86f), out var craftABg);
            var craftB = CreateOfferSlot("CraftB", left.transform, new Vector2(0.38f, 0.72f), new Vector2(0.60f, 0.86f), out var craftBBg);
            var craftResult = CreateOfferSlot("CraftResult", left.transform, new Vector2(0.70f, 0.72f), new Vector2(0.92f, 0.86f), out _);
            var dropA = craftABg.gameObject.AddComponent<CraftDropTarget>();
            dropA.Bind(craftABg, UiFactory.SlotTan);
            var dropB = craftBBg.gameObject.AddComponent<CraftDropTarget>();
            dropB.Bind(craftBBg, UiFactory.SlotTan);

            var craftBtn = UiFactory.CreateButton("CraftButton", left.transform, "Крафт");
            UiFactory.SetAnchors(craftBtn.GetComponent<RectTransform>(), new Vector2(0.1f, 0.62f), new Vector2(0.45f, 0.70f), Vector2.zero, Vector2.zero);
            var clearCraftBtn = UiFactory.CreateButton("ClearCraftButton", left.transform, "Сброс");
            UiFactory.SetAnchors(clearCraftBtn.GetComponent<RectTransform>(), new Vector2(0.55f, 0.62f), new Vector2(0.9f, 0.70f), Vector2.zero, Vector2.zero);
            var leftHint = UiFactory.CreatePanel("CraftPoolHint", left.transform, new Color(1, 1, 1, 0.1f));
            UiFactory.SetAnchors(leftHint.rectTransform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.58f), Vector2.zero, Vector2.zero);
            UiFactory.CreateText("Hint", leftHint.transform, "Клик: в обмен\nDrag: в крафт\nКлик по обмену: вернуть", 18f);

            var inventoryRoot = UiFactory.CreatePanel("InventoryGrid", center.transform, new Color(1, 1, 1, 0.08f));
            UiFactory.SetAnchors(inventoryRoot.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero);
            var grid = inventoryRoot.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(90, 90);
            grid.spacing = new Vector2(12, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.padding = new RectOffset(12, 12, 12, 12);

            var myOffer = CreateOfferSlot("MyOffer", center.transform, new Vector2(0.15f, 0.22f), new Vector2(0.35f, 0.36f), out var myOfferBg, out var myOfferConfirm);
            var partnerOffer = CreateOfferSlot("PartnerOffer", center.transform, new Vector2(0.65f, 0.22f), new Vector2(0.85f, 0.36f), out var partnerOfferBg, out var partnerOfferConfirm);
            var clickGo = new GameObject("OfferClick", typeof(RectTransform), typeof(Image));
            clickGo.transform.SetParent(myOfferBg.transform, false);
            var clickImg = clickGo.GetComponent<Image>();
            clickImg.color = Color.clear;
            UiFactory.Stretch(clickGo.GetComponent<RectTransform>(), 0f);
            var myOfferBtn = clickGo.AddComponent<Button>();
            myOfferBtn.targetGraphic = clickImg;
            myOfferBtn.transition = Selectable.Transition.None;

            var clearOffer = UiFactory.CreateButton("ClearOffer", center.transform, "Убрать");
            UiFactory.SetAnchors(clearOffer.GetComponent<RectTransform>(), new Vector2(0.1f, 0.10f), new Vector2(0.4f, 0.18f), Vector2.zero, Vector2.zero);
            var confirm = UiFactory.CreateButton("ConfirmTrade", center.transform, "Подтвердить");
            UiFactory.SetAnchors(confirm.GetComponent<RectTransform>(), new Vector2(0.6f, 0.10f), new Vector2(0.9f, 0.18f), Vector2.zero, Vector2.zero);
            var confirmLabel = confirm.GetComponentInChildren<TMP_Text>();
            var tradeStatus = UiFactory.CreateText("TradeStatus", center.transform, "", 20f);
            UiFactory.SetAnchors(tradeStatus.rectTransform, new Vector2(0.1f, 0.02f), new Vector2(0.9f, 0.09f), Vector2.zero, Vector2.zero);

            var questStatus = UiFactory.CreateText("QuestStatus", right.transform, "Задание", 24f);
            UiFactory.SetAnchors(questStatus.rectTransform, new Vector2(0.05f, 0.90f), new Vector2(0.95f, 0.98f), Vector2.zero, Vector2.zero);
            var questIcons = UiFactory.CreatePanel("QuestIcons", right.transform, new Color(1, 1, 1, 0.08f));
            UiFactory.SetAnchors(questIcons.rectTransform, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.90f), Vector2.zero, Vector2.zero);
            questIcons.gameObject.AddComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            var chatScroll = UiFactory.CreateScroll("ChatScroll", right.transform, out var chatContent);
            UiFactory.SetAnchors(chatScroll.GetComponent<RectTransform>(), new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.76f), Vector2.zero, Vector2.zero);
            chatScroll.vertical = true;
            chatScroll.horizontal = false;
            chatScroll.movementType = ScrollRect.MovementType.Clamped;
            chatScroll.scrollSensitivity = 30f;

            var composeBg = UiFactory.CreatePanel("ChatCompose", right.transform, new Color(1f, 1f, 1f, 0.12f));
            UiFactory.SetAnchors(composeBg.rectTransform, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.40f), Vector2.zero, Vector2.zero);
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
            composeIconsLe.minHeight = 40f;
            composeIconsLe.preferredHeight = 40f;
            var composeIconsLayout = composeIconsPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            composeIconsLayout.padding = new RectOffset(4, 4, 4, 4);
            composeIconsLayout.spacing = 2f;
            composeIconsLayout.childAlignment = TextAnchor.MiddleLeft;
            composeIconsLayout.childForceExpandWidth = false;
            composeIconsLayout.childForceExpandHeight = false;
            composeIconsLayout.childControlWidth = true;
            composeIconsLayout.childControlHeight = true;

            var composeButtons = new GameObject("ComposeButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            composeButtons.transform.SetParent(composeBg.transform, false);
            var composeButtonsLe = composeButtons.GetComponent<LayoutElement>();
            composeButtonsLe.flexibleWidth = 1f;
            composeButtonsLe.preferredHeight = 40f;
            composeButtonsLe.minHeight = 40f;
            var composeButtonsLayout = composeButtons.GetComponent<HorizontalLayoutGroup>();
            composeButtonsLayout.spacing = 8f;
            composeButtonsLayout.childForceExpandWidth = true;
            composeButtonsLayout.childForceExpandHeight = true;
            composeButtonsLayout.childControlWidth = true;
            composeButtonsLayout.childControlHeight = true;

            var backspaceBtn = UiFactory.CreateButton("ChatBackspace", composeButtons.transform, "←");
            var backspaceLe = backspaceBtn.gameObject.AddComponent<LayoutElement>();
            backspaceLe.flexibleWidth = 0.35f;
            backspaceLe.preferredHeight = 40f;
            var sendChatBtn = UiFactory.CreateButton("SendChatButton", composeButtons.transform, "Отправить");
            var sendLe = sendChatBtn.gameObject.AddComponent<LayoutElement>();
            sendLe.flexibleWidth = 0.65f;
            sendLe.preferredHeight = 40f;

            var emojiScroll = UiFactory.CreateScroll("EmojiScroll", right.transform, out var emojiContent, verticalLayout: false);
            UiFactory.SetAnchors(emojiScroll.GetComponent<RectTransform>(), new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.26f), Vector2.zero, Vector2.zero);
            emojiScroll.vertical = true;
            emojiScroll.horizontal = false;
            emojiScroll.movementType = ScrollRect.MovementType.Clamped;
            emojiScroll.scrollSensitivity = 30f;
            var emojiGrid = emojiContent.gameObject.AddComponent<GridLayoutGroup>();
            emojiGrid.cellSize = new Vector2(44, 44);
            emojiGrid.spacing = new Vector2(4, 4);
            emojiGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            emojiGrid.constraintCount = 7;
            emojiGrid.padding = new RectOffset(6, 6, 6, 6);
            emojiGrid.childAlignment = TextAnchor.UpperLeft;
            emojiGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            emojiGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            emojiContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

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

            var passTurnBtn = UiFactory.CreateButton("PassTurn", canvasGo.transform, "Передать ход");
            UiFactory.SetAnchors(passTurnBtn.GetComponent<RectTransform>(), new Vector2(0.36f, 0.94f), new Vector2(0.64f, 0.99f), Vector2.zero, Vector2.zero);
            passTurnBtn.gameObject.SetActive(false);

            var handoffPanel = UiFactory.CreatePanel("HandoffPanel", canvasGo.transform, new Color(0f, 0f, 0f, 0.82f));
            UiFactory.Stretch(handoffPanel.rectTransform);
            handoffPanel.gameObject.SetActive(false);
            var handoffLabel = UiFactory.CreateText("HandoffLabel", handoffPanel.transform, "Ход игрока B\nПередайте устройство", 42f);
            UiFactory.SetAnchors(handoffLabel.rectTransform, new Vector2(0.1f, 0.45f), new Vector2(0.9f, 0.75f), Vector2.zero, Vector2.zero);
            var handoffContinue = UiFactory.CreateButton("HandoffContinue", handoffPanel.transform, "Продолжить");
            UiFactory.SetAnchors(handoffContinue.GetComponent<RectTransform>(), new Vector2(0.35f, 0.28f), new Vector2(0.65f, 0.40f), Vector2.zero, Vector2.zero);

            var hud = canvasGo.GetComponent<GameHud>();
            hud.BindSerialized(
                inventoryRoot.transform,
                itemSlot,
                myOffer,
                partnerOffer,
                myOfferBg,
                partnerOfferBg,
                myOfferConfirm,
                partnerOfferConfirm,
                myOfferBtn,
                clearOffer,
                confirm,
                confirmLabel,
                tradeStatus,
                questIcons.transform,
                questStatus,
                questIcon,
                craftA,
                craftB,
                craftResult,
                dropA,
                dropB,
                craftBtn,
                clearCraftBtn,
                chatContent,
                chatBubble,
                emojiContent,
                emojiButton,
                composeIconsPanel.transform,
                emojiIcon,
                sendChatBtn,
                backspaceBtn,
                passTurnBtn,
                handoffPanel.gameObject,
                handoffLabel,
                handoffContinue,
                canvas,
                dragGhost,
                winPanel.gameObject,
                winText,
                nextLevelBtn,
                leaveBtn,
                "Lobby");

            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("chatScroll").objectReferenceValue = chatScroll;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var sessionGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Network/GameSession.prefab");
            var sessionPrefab = sessionGo != null ? sessionGo.GetComponent<GameSession>() : null;
            var installer = canvasGo.GetComponent<GameSceneInstaller>();
            var installerSo = new SerializedObject(installer);
            installerSo.FindProperty("gameHud").objectReferenceValue = hud;
            installerSo.FindProperty("gameSessionPrefab").objectReferenceValue = sessionPrefab;
            installerSo.ApplyModifiedPropertiesWithoutUndo();
            if (sessionPrefab == null)
                Debug.LogError("GameSession prefab component missing while building GameCanvas");

            string path = $"{UiPrefabFolder}/GameCanvas.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, path);
            Object.DestroyImmediate(canvasGo);
            return prefab;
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

        static Image CreateOfferSlot(string name, Transform parent, Vector2 min, Vector2 max, out Image background)
        {
            return CreateOfferSlot(name, parent, min, max, out background, out _);
        }

        static Image CreateOfferSlot(string name, Transform parent, Vector2 min, Vector2 max, out Image background, out Image confirmHighlight)
        {
            background = UiFactory.CreatePanel(name + "Bg", parent, UiFactory.SlotTan);
            UiFactory.SetAnchors(background.rectTransform, min, max, Vector2.zero, Vector2.zero);

            var highlightGo = new GameObject("ConfirmHighlight", typeof(RectTransform), typeof(Image));
            highlightGo.transform.SetParent(background.transform, false);
            confirmHighlight = highlightGo.GetComponent<Image>();
            confirmHighlight.raycastTarget = false;
            confirmHighlight.enabled = false;
            confirmHighlight.color = Color.clear;
            UiFactory.Stretch(confirmHighlight.rectTransform, 0f);

            var iconGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(background.transform, false);
            var icon = iconGo.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.enabled = false;
            icon.raycastTarget = false;
            UiFactory.Stretch(icon.rectTransform, 6f);
            return icon;
        }

        static void WireLobbyScene(GameObject lobbyCanvasPrefab)
        {
            var scene = EditorSceneManager.OpenScene(SceneLobby, OpenSceneMode.Single);
            ClearSceneRootsExceptCameras();
            EnsureEventSystem();
            EnsureRelay();
            PrefabUtility.InstantiatePrefab(lobbyCanvasPrefab);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void WireGameScene(GameObject gameCanvasPrefab)
        {
            var scene = EditorSceneManager.OpenScene(SceneGame, OpenSceneMode.Single);
            ClearSceneRootsExceptCameras();
            EnsureEventSystem();
            PrefabUtility.InstantiatePrefab(gameCanvasPrefab);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void ClearSceneRootsExceptCameras()
        {
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root.GetComponent<Camera>() != null)
                    continue;
                Object.DestroyImmediate(root);
            }
        }

        static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
                return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        static void EnsureRelay()
        {
            if (Object.FindAnyObjectByType<RelayBootstrap>() != null)
                return;
            new GameObject("RelayBootstrap").AddComponent<RelayBootstrap>();
        }

        public static string ValidateAll()
        {
            var sb = new StringBuilder();
            int errors = 0;

            void Check(string label, Object obj)
            {
                if (obj != null)
                    return;
                errors++;
                sb.AppendLine($"MISSING: {label}");
            }

            var itemSlot = AssetDatabase.LoadAssetAtPath<ItemSlotView>($"{UiPrefabFolder}/ItemSlot.prefab");
            var chatBubble = AssetDatabase.LoadAssetAtPath<ChatBubbleView>($"{UiPrefabFolder}/ChatBubble.prefab");
            var emojiButton = AssetDatabase.LoadAssetAtPath<EmojiButtonView>($"{UiPrefabFolder}/EmojiButton.prefab");
            var emojiIcon = AssetDatabase.LoadAssetAtPath<ChatEmojiIconView>($"{UiPrefabFolder}/ChatEmojiIcon.prefab");
            var dragGhost = AssetDatabase.LoadAssetAtPath<DragGhostView>($"{UiPrefabFolder}/DragGhost.prefab");
            var questIcon = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiPrefabFolder}/QuestIcon.prefab");
            var lobbyCanvas = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiPrefabFolder}/LobbyCanvas.prefab");
            var gameCanvas = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiPrefabFolder}/GameCanvas.prefab");
            var session = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Network/GameSession.prefab");
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Network/PlayerNetwork.prefab");

            Check("ItemSlot", itemSlot);
            Check("CraftRecipeList", AssetDatabase.LoadAssetAtPath<CraftRecipeListView>("Assets/Prefabs/UI/CraftRecipeList.prefab"));
            Check("CraftRecipeRow", AssetDatabase.LoadAssetAtPath<CraftRecipeRowView>("Assets/Prefabs/UI/CraftRecipeRow.prefab"));
            Check("ChatBubble", chatBubble);
            Check("EmojiButton", emojiButton);
            Check("ChatEmojiIcon", emojiIcon);
            Check("DragGhost", dragGhost);
            Check("QuestIcon", questIcon);
            Check("LobbyCanvas", lobbyCanvas);
            Check("GameCanvas", gameCanvas);
            Check("GameSession", session);
            Check("PlayerNetwork", player);

            if (lobbyCanvas != null)
            {
                var lobbyUi = lobbyCanvas.GetComponent<LobbyUI>();
                var lobbyInstaller = lobbyCanvas.GetComponent<LobbySceneInstaller>();
                Check("LobbyCanvas.LobbyUI", lobbyUi);
                Check("LobbyCanvas.LobbySceneInstaller", lobbyInstaller);
                if (lobbyInstaller != null)
                {
                    var so = new SerializedObject(lobbyInstaller);
                    Check("LobbySceneInstaller.lobbyUi", so.FindProperty("lobbyUi").objectReferenceValue);
                    Check("LobbySceneInstaller.relayBootstrapPrefab", so.FindProperty("relayBootstrapPrefab").objectReferenceValue);
                }

                if (lobbyUi != null)
                {
                    var so = new SerializedObject(lobbyUi);
                    Check("LobbyUI.joinCodeInput", so.FindProperty("joinCodeInput").objectReferenceValue);
                    Check("LobbyUI.statusText", so.FindProperty("statusText").objectReferenceValue);
                    Check("LobbyUI.joinCodeDisplay", so.FindProperty("joinCodeDisplay").objectReferenceValue);
                    Check("LobbyUI.copyCodeButton", so.FindProperty("copyCodeButton").objectReferenceValue);
                    Check("LobbyUI.hostButton", so.FindProperty("hostButton").objectReferenceValue);
                    Check("LobbyUI.joinButton", so.FindProperty("joinButton").objectReferenceValue);
                    Check("LobbyUI.startGameButton", so.FindProperty("startGameButton").objectReferenceValue);
                    Check("LobbyUI.hotseatButton", so.FindProperty("hotseatButton").objectReferenceValue);
                }
            }

            if (gameCanvas != null)
            {
                var hud = gameCanvas.GetComponent<GameHud>();
                var installer = gameCanvas.GetComponent<GameSceneInstaller>();
                Check("GameCanvas.GameHud", hud);
                Check("GameCanvas.GameSceneInstaller", installer);
                if (installer != null)
                {
                    var so = new SerializedObject(installer);
                    Check("GameSceneInstaller.gameHud", so.FindProperty("gameHud").objectReferenceValue);
                    Check("GameSceneInstaller.gameSessionPrefab", so.FindProperty("gameSessionPrefab").objectReferenceValue);
                }

                if (hud != null)
                {
                    var so = new SerializedObject(hud);
                    string[] required =
                    {
                        "inventoryGrid", "itemSlotPrefab", "myOfferImage", "partnerOfferImage", "myOfferSlotBg",
                        "partnerOfferSlotBg", "myOfferConfirmHighlight", "partnerOfferConfirmHighlight",
                        "clearOfferButton", "confirmTradeButton",
                        "confirmTradeLabel", "tradeStatusText", "questIconsRoot", "questStatusText",
                        "questIconPrefab", "craftSlotA", "craftSlotB", "craftResult",
                        "tooltip", "recipeList", "clearCraftButton", "chatContent", "chatScroll", "chatBubblePrefab", "emojiGrid",
                        "emojiButtonPrefab", "chatComposeIcons", "chatEmojiIconPrefab", "sendChatButton",
                        "chatBackspaceButton", "passTurnButton", "handoffPanel", "handoffLabel", "handoffContinueButton",
                        "rootCanvas", "dragGhostPrefab", "winPanel", "winText", "nextLevelButton", "leaveToLobbyButton"
                    };
                    foreach (string name in required)
                        Check($"GameHud.{name}", so.FindProperty(name).objectReferenceValue);
                }
            }

            if (session != null)
            {
                var so = new SerializedObject(session.GetComponent<GameSession>());
                Check("GameSession.level", so.FindProperty("level").objectReferenceValue);
                Check("GameSession.itemDatabase", so.FindProperty("itemDatabase").objectReferenceValue);
                Check("GameSession.emojiAllowlist", so.FindProperty("emojiAllowlist").objectReferenceValue);
            }

            EditorSceneManager.OpenScene(SceneLobby, OpenSceneMode.Single);
            Check("Lobby scene LobbyCanvas", Object.FindAnyObjectByType<LobbyUI>());
            Check("Lobby scene EventSystem", Object.FindAnyObjectByType<EventSystem>());

            EditorSceneManager.OpenScene(SceneGame, OpenSceneMode.Single);
            Check("Game scene GameHud", Object.FindAnyObjectByType<GameHud>());
            Check("Game scene EventSystem", Object.FindAnyObjectByType<EventSystem>());

            if (errors == 0)
                sb.AppendLine("OK: все ключевые ссылки на месте.");
            sb.Insert(0, $"Validation errors: {errors}\n");
            return sb.ToString();
        }
    }
}
