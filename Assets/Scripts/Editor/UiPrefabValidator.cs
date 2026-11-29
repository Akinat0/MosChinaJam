#if UNITY_EDITOR
using System.Text;
using TradeSim.UI;
using TradeSim.Network;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace TradeSim.EditorTools
{
    public static class UiPrefabValidator
    {
        const string UiPrefabFolder = "Assets/Prefabs/UI";
        [MenuItem("TradeSim/Validate Prefab References", false, 15)]
        public static void ValidateMenu() => Debug.Log(ValidateAll());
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

            foreach (string panel in new[] { "CraftPanel", "InventoryPanel", "TradePanel", "QuestPanel", "ChatPanel", "WinPanel", "HandoffPanel", "LobbyConnectionPanel", "LatencyPanel" })
                Check(panel, AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabFolder + "/Panels/" + panel + ".prefab"));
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
                        "inventoryGrid", "itemSlotPrefab", "myOfferImage", "partnerOfferImage", 
                         "myOfferConfirmHighlight", "partnerOfferConfirmHighlight",
                        "confirmTradeButton",
                        "confirmTradeLabel", "tradeStatusText", "questIconsRoot", "questStatusText",
                        "craftSlotA", "craftSlotB", "craftResult",
                        "tooltip", "recipeList", "chatContent", "chatScroll", "chatBubblePrefab", "emojiGrid",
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

            foreach (string path in new[] { "Assets/Scenes/Lobby.unity", "Assets/Scenes/Game.unity" })
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    bool hasCanvas = false, hasEvents = false;
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        hasCanvas |= root.GetComponentInChildren<Canvas>(true) != null;
                        hasEvents |= root.GetComponentInChildren<EventSystem>(true) != null;
                    }
                    if (!hasCanvas) { errors++; sb.AppendLine("MISSING: Canvas in " + path); }
                    if (!hasEvents) { errors++; sb.AppendLine("MISSING: EventSystem in " + path); }
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }

            if (errors == 0)
                sb.AppendLine("OK: все ключевые ссылки на месте.");
            sb.Insert(0, $"Validation errors: {errors}\n");
            return sb.ToString();
        }
    }
}
#endif
