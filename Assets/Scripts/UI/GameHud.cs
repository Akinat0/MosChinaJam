using System.Collections.Generic;
using TMPro;
using TradeSim.Core;
using TradeSim.Levels;
using TradeSim.Network;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class GameHud : MonoBehaviour
    {
        [Header("Inventory")]
        [SerializeField] Transform inventoryGrid;
        [SerializeField] ItemSlotView itemSlotPrefab;

        [Header("Trade")]
        [SerializeField] Image myOfferImage;
        [SerializeField] Image partnerOfferImage;
        [SerializeField] Image myOfferSlotBg;
        [SerializeField] Image partnerOfferSlotBg;
        [SerializeField] Image myOfferConfirmHighlight;
        [SerializeField] Image partnerOfferConfirmHighlight;
        [SerializeField] Button myOfferButton;
        [SerializeField] Button clearOfferButton;
        [SerializeField] Button confirmTradeButton;
        [SerializeField] TMP_Text confirmTradeLabel;
        [SerializeField] TMP_Text tradeStatusText;

        [Header("Quest")]
        [SerializeField] Transform questIconsRoot;
        [SerializeField] TMP_Text questStatusText;
        [SerializeField] Image questIconPrefab;

        [Header("Craft")]
        [SerializeField] Image craftSlotA;
        [SerializeField] Image craftSlotB;
        [SerializeField] Image craftResult;
        [SerializeField] CraftDropTarget craftDropA;
        [SerializeField] CraftDropTarget craftDropB;
        [SerializeField] Button craftButton;
        [SerializeField] Button clearCraftButton;

        [Header("Chat")]
        [SerializeField] Transform chatContent;
        [SerializeField] ScrollRect chatScroll;
        [SerializeField] ChatBubbleView chatBubblePrefab;
        [SerializeField] Transform emojiGrid;
        [SerializeField] EmojiButtonView emojiButtonPrefab;
        [SerializeField] Transform chatComposeIcons;
        [SerializeField] ChatEmojiIconView chatEmojiIconPrefab;
        [SerializeField] Button sendChatButton;
        [SerializeField] Button chatBackspaceButton;

        [Header("Hotseat")]
        [SerializeField] Button passTurnButton;
        [SerializeField] GameObject handoffPanel;
        [SerializeField] TMP_Text handoffLabel;
        [SerializeField] Button handoffContinueButton;

        [Header("Drag")]
        [SerializeField] Canvas rootCanvas;
        [SerializeField] DragGhostView dragGhostPrefab;

        [Header("Win")]
        [SerializeField] GameObject winPanel;
        [SerializeField] TMP_Text winText;
        [SerializeField] Button nextLevelButton;

        [Header("Navigation")]
        [SerializeField] Button leaveToLobbyButton;
        [SerializeField] string lobbySceneName = "Lobby";

        readonly List<ItemSlotView> _slots = new();
        readonly List<Image> _questIcons = new();
        readonly HashSet<PlayerNetworkState> _subscribedPlayers = new();

        const int MaxPendingEmojis = 10;
        static readonly Color OfferConfirmedGreen = new(0.45f, 0.85f, 0.45f, 1f);

        string _pendingOfferId;
        string _craftA;
        string _craftB;
        int _craftIndexA = -1;
        int _craftIndexB = -1;
        readonly List<string> _pendingEmojis = new();
        bool _emojiBuilt;
        bool _wired;
        bool _confirmInFlight;
        bool _desiredConfirm;

        public void BindSerialized(
            Transform inventory,
            ItemSlotView slotPrefab,
            Image myOffer,
            Image partnerOffer,
            Image myOfferBg,
            Image partnerOfferBg,
            Image myOfferConfirm,
            Image partnerOfferConfirm,
            Button myOfferBtn,
            Button clearOffer,
            Button confirmTrade,
            TMP_Text confirmLabel,
            TMP_Text tradeStatus,
            Transform questIcons,
            TMP_Text questStatus,
            Image questIcon,
            Image craftA,
            Image craftB,
            Image craftResultImage,
            CraftDropTarget dropA,
            CraftDropTarget dropB,
            Button craft,
            Button clearCraft,
            Transform chat,
            ChatBubbleView bubblePrefab,
            Transform emoji,
            EmojiButtonView emojiPrefab,
            Transform composeIcons,
            ChatEmojiIconView emojiIconPrefab,
            Button sendChat,
            Button backspace,
            Button passTurn,
            GameObject handoff,
            TMP_Text handoffText,
            Button handoffContinue,
            Canvas canvas,
            DragGhostView ghostPrefab,
            GameObject win,
            TMP_Text winLabel,
            Button nextLevel,
            Button leaveToLobby,
            string lobbyScene)
        {
            inventoryGrid = inventory;
            itemSlotPrefab = slotPrefab;
            myOfferImage = myOffer;
            partnerOfferImage = partnerOffer;
            myOfferSlotBg = myOfferBg;
            partnerOfferSlotBg = partnerOfferBg;
            myOfferConfirmHighlight = myOfferConfirm;
            partnerOfferConfirmHighlight = partnerOfferConfirm;
            myOfferButton = myOfferBtn;
            clearOfferButton = clearOffer;
            confirmTradeButton = confirmTrade;
            confirmTradeLabel = confirmLabel;
            tradeStatusText = tradeStatus;
            questIconsRoot = questIcons;
            questStatusText = questStatus;
            questIconPrefab = questIcon;
            craftSlotA = craftA;
            craftSlotB = craftB;
            craftResult = craftResultImage;
            craftDropA = dropA;
            craftDropB = dropB;
            craftButton = craft;
            clearCraftButton = clearCraft;
            chatContent = chat;
            chatBubblePrefab = bubblePrefab;
            emojiGrid = emoji;
            emojiButtonPrefab = emojiPrefab;
            chatComposeIcons = composeIcons;
            chatEmojiIconPrefab = emojiIconPrefab;
            sendChatButton = sendChat;
            chatBackspaceButton = backspace;
            passTurnButton = passTurn;
            handoffPanel = handoff;
            handoffLabel = handoffText;
            handoffContinueButton = handoffContinue;
            rootCanvas = canvas;
            dragGhostPrefab = ghostPrefab;
            winPanel = win;
            winText = winLabel;
            nextLevelButton = nextLevel;
            leaveToLobbyButton = leaveToLobby;
            lobbySceneName = lobbyScene;
            _wired = false;
            WireButtons();
            RefreshComposePreview();
        }

        void OnEnable()
        {
            PlayerNetworkState.LocalPlayerSpawned += OnLocalPlayer;
            PlayerNetworkState.InventoryChanged += RefreshAll;
            GameSession.ChatUpdated += RefreshChat;
            GameSession.WinStateChanged += RefreshWin;
            GameSession.TradeStateChanged += OnTradeStateChanged;
            GameSession.LevelChanged += OnLevelChanged;
            GameSession.ActiveSeatChanged += OnActiveSeatChanged;
            WireButtons();
        }

        void OnDisable()
        {
            PlayerNetworkState.LocalPlayerSpawned -= OnLocalPlayer;
            PlayerNetworkState.InventoryChanged -= RefreshAll;
            GameSession.ChatUpdated -= RefreshChat;
            GameSession.WinStateChanged -= RefreshWin;
            GameSession.TradeStateChanged -= OnTradeStateChanged;
            GameSession.LevelChanged -= OnLevelChanged;
            GameSession.ActiveSeatChanged -= OnActiveSeatChanged;
        }

        void Start()
        {
            if (handoffPanel != null)
                handoffPanel.SetActive(false);
            BuildEmojiPicker();
            RefreshHotseatChrome();
            RefreshAll();
        }

        void WireButtons()
        {
            if (_wired || clearOfferButton == null)
                return;
            _wired = true;

            clearOfferButton.onClick.AddListener(ClearOffer);
            confirmTradeButton.onClick.AddListener(ConfirmTrade);
            craftButton.onClick.AddListener(DoCraft);
            clearCraftButton.onClick.AddListener(ClearCraft);
            if (myOfferButton != null)
                myOfferButton.onClick.AddListener(OnOfferSlotClicked);
            if (leaveToLobbyButton != null)
                leaveToLobbyButton.onClick.AddListener(LeaveToLobby);
            if (sendChatButton != null)
                sendChatButton.onClick.AddListener(SendPendingEmoji);
            if (chatBackspaceButton != null)
                chatBackspaceButton.onClick.AddListener(BackspaceEmoji);
            if (nextLevelButton != null)
                nextLevelButton.onClick.AddListener(RequestNextLevel);
            if (passTurnButton != null)
                passTurnButton.onClick.AddListener(PassTurn);
            if (handoffContinueButton != null)
                handoffContinueButton.onClick.AddListener(DismissHandoff);
            if (craftDropA != null)
                craftDropA.Dropped = id => OnCraftDropped(true, id);
            if (craftDropB != null)
                craftDropB.Dropped = id => OnCraftDropped(false, id);
        }

        void OnTradeStateChanged()
        {
            _confirmInFlight = false;
            RefreshTrade();
        }

        void OnActiveSeatChanged()
        {
            ClearCraft();
            _pendingOfferId = null;
            _pendingEmojis.Clear();
            RefreshComposePreview();
            RefreshHotseatChrome();
            RefreshAll();
        }

        void OnLevelChanged()
        {
            ClearCraft();
            _pendingOfferId = null;
            _confirmInFlight = false;
            RefreshAll();
        }

        void LeaveToLobby()
        {
            HotseatRuntime.Clear();
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null)
            {
                if (nm.IsListening)
                    nm.Shutdown();
                Destroy(nm.gameObject);
            }

            if (RelayBootstrap.Instance != null)
                Destroy(RelayBootstrap.Instance.gameObject);

            SceneManager.LoadScene(lobbySceneName);
        }

        void OnLocalPlayer(PlayerNetworkState player)
        {
            SubscribePlayer(player);
            RefreshHotseatChrome();
            RefreshAll();
            SubscribePartnerOffers();
        }

        void SubscribePlayer(PlayerNetworkState player)
        {
            if (player == null || !_subscribedPlayers.Add(player))
                return;
            player.QuestComplete.OnValueChanged += (_, __) => RefreshQuest();
            player.TradeConfirmed.OnValueChanged += (_, __) =>
            {
                _confirmInFlight = false;
                RefreshTrade();
            };
            player.OfferedItemId.OnValueChanged += OnLocalOfferChanged;
        }

        void OnLocalOfferChanged(FixedString64Bytes _, FixedString64Bytes __)
        {
            _pendingOfferId = null;
            RefreshTrade();
        }

        void SubscribePartnerOffers()
        {
            var partner = GameSession.Instance?.GetPartner();
            SubscribePlayer(partner);
            var local = GameSession.Instance?.GetLocalPlayer();
            SubscribePlayer(local);
        }

        void BuildEmojiPicker()
        {
            if (_emojiBuilt || emojiGrid == null || emojiButtonPrefab == null)
                return;
            var session = GameSession.Instance;
            if (session == null || session.Emojis == null)
                return;

            _emojiBuilt = true;
            foreach (string emoji in session.Emojis.All)
            {
                if (string.IsNullOrEmpty(emoji))
                    continue;
                EmojiButtonView view = Instantiate(emojiButtonPrefab, emojiGrid);
                view.gameObject.SetActive(true);
                view.Setup(emoji, SelectEmoji);
            }
        }

        void RefreshAll()
        {
            BuildEmojiPicker();
            RefreshInventory();
            RefreshTrade();
            RefreshQuest();
            RefreshCraftVisuals();
            RefreshWin();
            RefreshChat();
            RefreshHotseatChrome();
        }

        void RefreshHotseatChrome()
        {
            bool hotseat = GameSession.Instance != null && GameSession.Instance.IsHotseat;
            if (passTurnButton != null)
                passTurnButton.gameObject.SetActive(hotseat);
        }

        void PassTurn()
        {
            var session = GameSession.Instance;
            if (session == null || !session.IsHotseat)
                return;
            if (handoffPanel != null && handoffPanel.activeSelf)
                return;

            session.PassHotseatTurn();
            if (handoffLabel != null)
            {
                string name = session.ActiveSeat == 0 ? "A" : "B";
                handoffLabel.text = $"Ход игрока {name}\nПередайте устройство";
            }

            if (handoffPanel != null)
                handoffPanel.SetActive(true);
        }

        void DismissHandoff()
        {
            if (handoffPanel != null)
                handoffPanel.SetActive(false);
            RefreshAll();
        }

        void EnsureInventorySlots(int count)
        {
            while (_slots.Count < count)
            {
                ItemSlotView slot = Instantiate(itemSlotPrefab, inventoryGrid);
                slot.gameObject.SetActive(true);
                int index = _slots.Count;
                if (slot.Drag != null)
                {
                    slot.Drag.Clicked = _ => OnInventoryClicked(index);
                    slot.Drag.SetDragCanvas(rootCanvas);
                }

                _slots.Add(slot);
            }
        }

        bool IsHandoffBlocking()
        {
            return handoffPanel != null && handoffPanel.activeSelf;
        }

        bool IsLocalConfirmed()
        {
            var local = GameSession.Instance?.GetLocalPlayer();
            return local != null && local.TradeConfirmed.Value;
        }

        void OnInventoryClicked(int index)
        {
            if (IsHandoffBlocking())
                return;
            var player = GameSession.Instance?.GetLocalPlayer();
            if (player == null || index >= player.Inventory.Count)
                return;

            string itemId = ItemIds.Normalize(player.Inventory[index]);
            if (string.IsNullOrEmpty(itemId))
                return;

            if (GetLocalOfferId() == itemId)
            {
                ClearOffer();
                return;
            }

            PutInTrade(itemId);
        }

        void OnOfferSlotClicked()
        {
            if (IsHandoffBlocking())
                return;
            if (string.IsNullOrEmpty(GetLocalOfferId()))
                return;
            ClearOffer();
        }

        void PutInTrade(string itemId)
        {
            if (IsLocalConfirmed())
                return;
            var player = GameSession.Instance?.GetLocalPlayer();
            if (player == null)
                return;

            _pendingOfferId = itemId;
            player.RequestSelectOfferServerRpc(new FixedString64Bytes(itemId));
            RefreshTrade();
        }

        string GetLocalOfferId()
        {
            var local = GameSession.Instance?.GetLocalPlayer();
            string networked = local != null ? ItemIds.Normalize(local.OfferedItemId.Value) : string.Empty;
            if (!string.IsNullOrEmpty(networked))
                return networked;
            return _pendingOfferId ?? string.Empty;
        }

        void OnCraftDropped(bool isSlotA, string itemId)
        {
            if (IsHandoffBlocking())
                return;
            string id = ItemIds.Normalize(itemId);
            int index = ItemDragSource.ActiveInventoryIndex;
            if (string.IsNullOrEmpty(id) || index < 0)
                return;

            if (isSlotA && index == _craftIndexB)
                return;
            if (!isSlotA && index == _craftIndexA)
                return;

            if (isSlotA)
            {
                _craftA = id;
                _craftIndexA = index;
            }
            else
            {
                _craftB = id;
                _craftIndexB = index;
            }

            RefreshCraftVisuals();
            RefreshInventory();
        }

        void RefreshInventory()
        {
            var player = GameSession.Instance?.GetLocalPlayer();
            if (player == null || inventoryGrid == null || itemSlotPrefab == null)
                return;

            ValidateCraftAgainstInventory(player);
            EnsureInventorySlots(player.Inventory.Count);
            for (int i = 0; i < player.Inventory.Count; i++)
            {
                string id = ItemIds.Normalize(player.Inventory[i]);
                _slots[i].SetItem(id);
                if (_slots[i].Drag != null)
                {
                    _slots[i].Drag.InventoryIndex = i;
                    int captured = i;
                    _slots[i].Drag.Clicked = _ => OnInventoryClicked(captured);
                }

                bool usedInCraft = i == _craftIndexA || i == _craftIndexB;
                if (_slots[i].Drag != null)
                    _slots[i].Drag.Locked = usedInCraft;
                _slots[i].SetOccupied(usedInCraft);
            }
        }

        void ValidateCraftAgainstInventory(PlayerNetworkState player)
        {
            if (_craftIndexA >= 0)
            {
                if (_craftIndexA >= player.Inventory.Count ||
                    ItemIds.Normalize(player.Inventory[_craftIndexA]) != _craftA)
                {
                    _craftA = null;
                    _craftIndexA = -1;
                }
            }

            if (_craftIndexB >= 0)
            {
                if (_craftIndexB >= player.Inventory.Count ||
                    ItemIds.Normalize(player.Inventory[_craftIndexB]) != _craftB)
                {
                    _craftB = null;
                    _craftIndexB = -1;
                }
            }

            RefreshCraftVisuals();
        }

        void RefreshTrade()
        {
            SubscribePartnerOffers();
            var session = GameSession.Instance;
            var local = session?.GetLocalPlayer();
            var partner = session?.GetPartner();

            string localOffer = local != null ? ItemIds.Normalize(local.OfferedItemId.Value) : string.Empty;
            if (!string.IsNullOrEmpty(localOffer))
                _pendingOfferId = null;
            else if (!string.IsNullOrEmpty(_pendingOfferId))
                localOffer = _pendingOfferId;

            string partnerOffer = partner != null ? ItemIds.Normalize(partner.OfferedItemId.Value) : string.Empty;
            bool localConfirmed = local != null && local.TradeConfirmed.Value;
            bool partnerConfirmed = partner != null && partner.TradeConfirmed.Value;

            bool hasAnyOffer = !string.IsNullOrEmpty(localOffer) || !string.IsNullOrEmpty(partnerOffer);

            ItemSlotView.ApplyIcon(myOfferImage, localOffer);
            ItemSlotView.ApplyIcon(partnerOfferImage, partnerOffer);
            if (myOfferSlotBg != null)
                myOfferSlotBg.color = UiFactory.SlotTan;
            if (partnerOfferSlotBg != null)
                partnerOfferSlotBg.color = UiFactory.SlotTan;
            SetOfferConfirmHighlight(myOfferConfirmHighlight, hasAnyOffer && localConfirmed);
            SetOfferConfirmHighlight(partnerOfferConfirmHighlight, hasAnyOffer && partnerConfirmed);
            RefreshConfirmButton(localConfirmed, hasAnyOffer);

            if (clearOfferButton != null)
                clearOfferButton.interactable = hasAnyOffer && !string.IsNullOrEmpty(localOffer) && !localConfirmed;

            if (tradeStatusText != null)
            {
                tradeStatusText.text =
                    $"Ты: {(localConfirmed ? "OK" : "...")} [{localOffer}] | Партнёр: {(partnerConfirmed ? "OK" : "...")}";
            }
        }

        static void SetOfferConfirmHighlight(Image highlight, bool confirmed)
        {
            if (highlight == null)
                return;
            highlight.enabled = confirmed;
            highlight.color = confirmed ? OfferConfirmedGreen : Color.clear;
        }

        void RefreshConfirmButton(bool localConfirmed, bool hasAnyOffer)
        {
            if (confirmTradeButton == null)
                return;

            confirmTradeButton.interactable = hasAnyOffer && !_confirmInFlight && !IsHandoffBlocking();
            if (confirmTradeLabel != null)
                confirmTradeLabel.text = localConfirmed ? "Отменить" : "Подтвердить";
        }

        void RefreshQuest()
        {
            var session = GameSession.Instance;
            var local = session?.GetLocalPlayer();
            if (session?.Level == null || questIconsRoot == null || questIconPrefab == null)
                return;

            bool usesHostLoadout = local == null || local.UsesHostLoadout;
            RoleLoadout loadout = session.Level.GetLoadout(usesHostLoadout);

            while (_questIcons.Count < loadout.questItems.Count)
            {
                Image icon = Instantiate(questIconPrefab, questIconsRoot);
                icon.gameObject.SetActive(true);
                _questIcons.Add(icon);
            }

            for (int i = 0; i < _questIcons.Count; i++)
                _questIcons[i].gameObject.SetActive(i < loadout.questItems.Count);

            for (int i = 0; i < loadout.questItems.Count; i++)
            {
                ItemDefinition needed = loadout.questItems[i];
                Image image = _questIcons[i];
                if (needed == null)
                {
                    image.enabled = false;
                    continue;
                }

                image.enabled = true;
                image.sprite = needed.sprite;
                image.preserveAspect = true;

                bool has = false;
                if (local != null)
                {
                    string neededId = ItemIds.Normalize(needed.itemId);
                    for (int s = 0; s < local.Inventory.Count; s++)
                    {
                        if (ItemIds.Normalize(local.Inventory[s]) == neededId)
                        {
                            has = true;
                            break;
                        }
                    }
                }

                image.color = has ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }

            if (questStatusText != null)
                questStatusText.text = local != null && local.QuestComplete.Value ? "Задание выполнено" : "Собери нужный предмет";
        }

        void RefreshCraftVisuals()
        {
            ItemSlotView.ApplyIcon(craftSlotA, _craftA);
            ItemSlotView.ApplyIcon(craftSlotB, _craftB);

            Sprite resultSprite = null;
            var level = GameSession.Instance?.Level;
            if (level != null && !string.IsNullOrEmpty(_craftA) && !string.IsNullOrEmpty(_craftB))
            {
                foreach (CraftRecipe recipe in level.allowedRecipes)
                {
                    if (recipe?.ingredients == null || recipe.ingredients.Count < 2 || recipe.result == null)
                        continue;
                    string a = recipe.ingredients[0]?.itemId;
                    string b = recipe.ingredients[1]?.itemId;
                    if ((a == _craftA && b == _craftB) || (a == _craftB && b == _craftA))
                    {
                        resultSprite = recipe.result.sprite;
                        break;
                    }
                }
            }

            if (craftResult != null)
            {
                craftResult.sprite = resultSprite;
                craftResult.enabled = resultSprite != null;
            }

            if (craftButton != null)
                craftButton.interactable = resultSprite != null && !IsHandoffBlocking();
        }

        void RefreshChat()
        {
            var session = GameSession.Instance;
            if (session == null || chatContent == null || chatBubblePrefab == null)
                return;

            for (int i = chatContent.childCount - 1; i >= 0; i--)
                Destroy(chatContent.GetChild(i).gameObject);

            var local = session.GetLocalPlayer();
            ulong localIdentity = local != null ? local.ChatIdentity : 0;
            for (int i = 0; i < session.ChatLog.Count; i++)
            {
                string entry = ItemIds.Normalize(session.ChatLog[i]);
                int sep = entry.IndexOf(':');
                string emoji = sep >= 0 ? entry[(sep + 1)..] : entry;
                string sender = sep >= 0 ? entry[..sep] : "?";
                bool mine = ulong.TryParse(sender, out var id) && id == localIdentity;

                ChatBubbleView bubble = Instantiate(chatBubblePrefab, chatContent);
                bubble.gameObject.SetActive(true);
                bubble.SetEmoji(emoji, mine);
            }

            if (chatScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                chatScroll.verticalNormalizedPosition = 0f;
            }
        }

        void RefreshWin()
        {
            var session = GameSession.Instance;
            bool won = session != null && session.LevelComplete.Value;
            if (winPanel != null)
                winPanel.SetActive(won);
            if (winText != null && won)
                winText.text = session.HasNextLevel ? "Уровень пройден!" : "Игра пройдена!";
            if (nextLevelButton != null)
            {
                bool showNext = won && session != null && session.HasNextLevel &&
                                NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
                nextLevelButton.gameObject.SetActive(showNext);
            }
        }

        void RequestNextLevel()
        {
            GameSession.Instance?.RequestNextLevelServerRpc();
        }

        void ClearOffer()
        {
            if (IsHandoffBlocking() || IsLocalConfirmed())
                return;
            var player = GameSession.Instance?.GetLocalPlayer();
            _pendingOfferId = null;
            player?.RequestSelectOfferServerRpc(default);
            ItemSlotView.ApplyIcon(myOfferImage, null);
            RefreshTrade();
        }

        void ConfirmTrade()
        {
            if (IsHandoffBlocking())
                return;
            var session = GameSession.Instance;
            var player = session?.GetLocalPlayer();
            if (player == null || session == null)
                return;

            bool desired = !player.TradeConfirmed.Value;
            if (_confirmInFlight && desired == _desiredConfirm)
                return;
            if (player.TradeConfirmed.Value == desired)
                return;

            _confirmInFlight = true;
            _desiredConfirm = desired;
            if (confirmTradeButton != null)
                confirmTradeButton.interactable = false;
            player.RequestConfirmTradeServerRpc(desired, session.TradeEpoch.Value);
        }

        void DoCraft()
        {
            if (IsHandoffBlocking())
                return;
            var player = GameSession.Instance?.GetLocalPlayer();
            if (player == null || string.IsNullOrEmpty(_craftA) || string.IsNullOrEmpty(_craftB))
                return;
            player.RequestCraftServerRpc(new FixedString64Bytes(_craftA), new FixedString64Bytes(_craftB));
            ClearCraft();
        }

        void ClearCraft()
        {
            _craftA = null;
            _craftB = null;
            _craftIndexA = -1;
            _craftIndexB = -1;
            RefreshCraftVisuals();
            RefreshInventory();
        }

        void SelectEmoji(string emoji)
        {
            if (IsHandoffBlocking())
                return;
            if (string.IsNullOrEmpty(emoji) || _pendingEmojis.Count >= MaxPendingEmojis)
                return;
            _pendingEmojis.Add(emoji);
            RefreshComposePreview();
        }

        void BackspaceEmoji()
        {
            if (_pendingEmojis.Count == 0)
                return;
            _pendingEmojis.RemoveAt(_pendingEmojis.Count - 1);
            RefreshComposePreview();
        }

        void SendPendingEmoji()
        {
            if (IsHandoffBlocking())
                return;
            if (_pendingEmojis.Count == 0)
                return;
            string payload = string.Join("|", _pendingEmojis);
            GameSession.Instance?.GetLocalPlayer()?.RequestSendEmojiServerRpc(new FixedString512Bytes(payload));
            _pendingEmojis.Clear();
            RefreshComposePreview();
        }

        void RefreshComposePreview()
        {
            if (chatComposeIcons != null && chatEmojiIconPrefab != null)
            {
                for (int i = chatComposeIcons.childCount - 1; i >= 0; i--)
                    Destroy(chatComposeIcons.GetChild(i).gameObject);

                for (int i = 0; i < _pendingEmojis.Count; i++)
                {
                    ChatEmojiIconView view = Instantiate(chatEmojiIconPrefab, chatComposeIcons);
                    view.gameObject.SetActive(true);
                    view.SetEmoji(_pendingEmojis[i]);
                }
            }

            if (sendChatButton != null)
                sendChatButton.interactable = _pendingEmojis.Count > 0;
            if (chatBackspaceButton != null)
                chatBackspaceButton.interactable = _pendingEmojis.Count > 0;
        }
    }
}
