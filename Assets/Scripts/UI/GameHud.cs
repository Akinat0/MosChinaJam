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

        [SerializeField] ItemTooltipView tooltip;
        [SerializeField] CraftRecipeListView recipeList;
        readonly List<ItemSlotView> _slots = new();
        readonly List<Image> _questIcons = new();
        readonly HashSet<PlayerNetworkState> _subscribedPlayers = new();

        const int MaxPendingEmojis = 10;
        static readonly Color OfferConfirmedGreen = new(0.45f, 0.85f, 0.45f, 1f);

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
            tooltip?.Hide();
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
            recipeList?.Initialize(tooltip);
            if (handoffPanel != null)
                handoffPanel.SetActive(false);
            BuildEmojiPicker();
            RefreshHotseatChrome();
            RefreshAll();
        }

        void WireButtons()
        {
            if (_wired || clearOfferButton == null) return;
            _wired = true;
            clearOfferButton.onClick.AddListener(ClearOffer);
            confirmTradeButton.onClick.AddListener(ConfirmTrade);
            clearCraftButton.onClick.AddListener(ClearCraft);
            if (craftButton != null) craftButton.gameObject.SetActive(false);
            if (myOfferButton != null) myOfferButton.gameObject.SetActive(false);
            leaveToLobbyButton?.onClick.AddListener(LeaveToLobby);
            sendChatButton?.onClick.AddListener(SendPendingEmoji);
            nextLevelButton?.onClick.AddListener(RequestNextLevel);
            chatBackspaceButton?.onClick.AddListener(BackspaceEmoji);
            passTurnButton?.onClick.AddListener(PassTurn);
            handoffContinueButton?.onClick.AddListener(DismissHandoff);
        }

        void OnTradeStateChanged()
        {
            _confirmInFlight = false;
            RefreshTrade();
        }

        void OnActiveSeatChanged()
        {
            ItemSlotView.CancelActiveDrag();
            tooltip?.Hide();
            _confirmInFlight = false;
            _pendingEmojis.Clear();
            RefreshComposePreview();
            RefreshHotseatChrome();
            RefreshAll();
        }

        void OnLevelChanged()
        {
            _confirmInFlight = false;
            ItemSlotView.CancelActiveDrag();
            tooltip?.Hide();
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

        void SetupImageSlot(Image image, int address, string id, bool canDrag)
        {
            var slot = image != null ? image.GetComponentInParent<ItemSlotView>() : null;
            if (slot != null) SetupSlot(slot, address, id, canDrag);
        }
        void SetupSlot(ItemSlotView slot, int address, string id, bool canDrag)
        {
            slot.Configure(address, canDrag, rootCanvas, dragGhostPrefab, tooltip, OnSlotDrop);
            slot.SetItem(id);
        }
        void OnSlotDrop(int source, int target)
        {
            if (IsHandoffBlocking()) return;
            if (target == PlayerNetworkState.PartnerOffer || target == PlayerNetworkState.Result) return;
            var player = GameSession.Instance?.GetLocalPlayer();
            if (source == PlayerNetworkState.Result && (target < 0 || player == null || target >= player.Inventory.Count)) return;
            player?.RequestMove(source, target);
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
                var slot = Instantiate(itemSlotPrefab, inventoryGrid);
                slot.gameObject.SetActive(true);
                _slots.Add(slot);
            }
        }

        bool IsHandoffBlocking() => handoffPanel != null && handoffPanel.activeSelf;
        bool IsLocalConfirmed() => GameSession.Instance?.GetLocalPlayer()?.TradeConfirmed.Value == true;

        void RefreshInventory()
        {
            var player = GameSession.Instance?.GetLocalPlayer();
            if (player == null) return;
            EnsureInventorySlots(player.Inventory.Count);
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].gameObject.SetActive(i < player.Inventory.Count);
                if (i < player.Inventory.Count) SetupSlot(_slots[i], i, player.ReadSlot(i), true);
            }
        }

        void RefreshTrade()
        {
            SubscribePartnerOffers();
            var session = GameSession.Instance;
            var local = session?.GetLocalPlayer();
            var partner = session?.GetPartner();

            string localOffer = local != null ? ItemIds.Normalize(local.OfferedItemId.Value) : string.Empty;
            string partnerOffer = partner != null ? ItemIds.Normalize(partner.OfferedItemId.Value) : string.Empty;
            bool localConfirmed = local != null && local.TradeConfirmed.Value;
            bool partnerConfirmed = partner != null && partner.TradeConfirmed.Value;

            bool hasAnyOffer = !string.IsNullOrEmpty(localOffer) || !string.IsNullOrEmpty(partnerOffer);

            SetupImageSlot(myOfferImage, PlayerNetworkState.Offer, localOffer, true);
            SetupImageSlot(partnerOfferImage, PlayerNetworkState.PartnerOffer, partnerOffer, false);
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
            var player = GameSession.Instance?.GetLocalPlayer();
            var level = GameSession.Instance?.Level;
            if (player == null || level == null) return;
            var loadout = level.GetLoadout(player.UsesHostLoadout);
            while (_questIcons.Count < loadout.questItems.Count)
            {
                var slot = Instantiate(itemSlotPrefab, questIconsRoot);
                slot.gameObject.SetActive(true);
                _questIcons.Add(slot.Icon);
            }
            for (int i = 0; i < _questIcons.Count; i++)
            {
                var slot = _questIcons[i].GetComponentInParent<ItemSlotView>();
                slot.gameObject.SetActive(i < loadout.questItems.Count);
                if (i >= loadout.questItems.Count) continue;
                SetupSlot(slot, PlayerNetworkState.Quest + i, loadout.questItems[i]?.itemId, false);
                slot.Icon.color = i < player.QuestSubmitted.Count && player.QuestSubmitted[i] ? Color.white : new Color(1,1,1,0.35f);
            }
            questStatusText.text = player.QuestComplete.Value ? "Задание выполнено" : "Перетащи нужный предмет в задание";
        }

        void RefreshCraftVisuals()
        {
            var player = GameSession.Instance?.GetLocalPlayer();
            if (player == null) return;
            SetupImageSlot(craftSlotA, PlayerNetworkState.CraftA, player.ReadSlot(PlayerNetworkState.CraftA), true);
            SetupImageSlot(craftSlotB, PlayerNetworkState.CraftB, player.ReadSlot(PlayerNetworkState.CraftB), true);
            SetupImageSlot(craftResult, PlayerNetworkState.Result, player.CraftPreview()?.result.itemId, true);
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
            if (IsHandoffBlocking() || IsLocalConfirmed()) return;
            GameSession.Instance?.GetLocalPlayer()?.RequestReturnSlots(false);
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

        void ClearCraft()
        {
            if (IsHandoffBlocking()) return;
            GameSession.Instance?.GetLocalPlayer()?.RequestReturnSlots(true);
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
