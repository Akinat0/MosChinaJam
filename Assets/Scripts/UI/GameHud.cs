using System.Collections.Generic;
using TMPro;
using TradeSim.Audio;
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
        [Header("Character")]
        [SerializeField] Image characterImage;
        [SerializeField] Sprite russiaSprite;
        [SerializeField] Sprite chinaSprite;

        [Header("Inventory")]
        [SerializeField] Transform inventoryGrid;
        [SerializeField] ItemSlotView itemSlotPrefab;

        [Header("Trade")]
        [SerializeField] Image myOfferImage;
        [SerializeField] Image partnerOfferImage;
        [SerializeField] Image myOfferConfirmHighlight;
        [SerializeField] Image partnerOfferConfirmHighlight;
        [SerializeField] Button confirmTradeButton;
        [SerializeField] TMP_Text confirmTradeLabel;
        [SerializeField] TMP_Text tradeStatusText;

        [Header("Quest")]
        [SerializeField] Transform questIconsRoot;
        [SerializeField] TMP_Text questStatusText;

        [Header("Craft")]
        [SerializeField] Image craftSlotA;
        [SerializeField] Image craftSlotB;
        [SerializeField] Image craftResult;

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
        [Header("State appearance")]
        [SerializeField] Color offerConfirmedColor = new(0.45f, 0.85f, 0.45f, 1f);
        [SerializeField] Color questSubmittedColor = Color.white;
        [SerializeField] Color questPendingColor = new(1,1,1,0.35f);
        [Header("State text")]
        [SerializeField] string confirmText = "Подтвердить";
        [SerializeField] string cancelConfirmText = "Отменить";
        [SerializeField] string questCompleteText = "Задание выполнено";
        [SerializeField] string questPendingText = "Перетащи нужный предмет в задание";
        [SerializeField] string levelCompleteText = "Уровень пройден!";
        [SerializeField] string gameCompleteText = "Игра пройдена!";
        [SerializeField, TextArea] string handoffTextFormat = "Ход игрока {0}\nПередайте устройство";
        [SerializeField] string tradeStatusFormat = "Ты: {0} [{1}] | Партнёр: {2}";
        [SerializeField] string confirmedText = "OK";
        [SerializeField] string waitingText = "...";

        readonly List<string> _pendingEmojis = new();
        bool _emojiBuilt;
        bool _wired;
        bool _confirmInFlight;
        bool _desiredConfirm;
        int _knownChatCount;
        bool _hadLevelComplete;

        void OnEnable()
        {
            PlayerNetworkState.LocalPlayerSpawned += OnLocalPlayer;
            PlayerNetworkState.InventoryChanged += RefreshAll;
            GameSession.ChatUpdated += RefreshChat;
            GameSession.WinStateChanged += RefreshWin;
            GameSession.TradeStateChanged += OnTradeStateChanged;
            GameSession.TradeExecuted += OnTradeExecuted;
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
            GameSession.TradeExecuted -= OnTradeExecuted;
            GameSession.LevelChanged -= OnLevelChanged;
            GameSession.ActiveSeatChanged -= OnActiveSeatChanged;
        }

        void Start()
        {
            GameAudio.Ensure();
            GameAudio.PlayMusic();
            recipeList?.Initialize(tooltip);
            if (handoffPanel != null)
                handoffPanel.SetActive(false);
            BuildEmojiPicker();
            RefreshHotseatChrome();
            RefreshAll();
        }

        void WireButtons()
        {
            if (_wired || confirmTradeButton == null) return;
            _wired = true;
            confirmTradeButton.onClick.AddListener(() => { GameAudio.PlayButton(); ConfirmTrade(); });
            leaveToLobbyButton?.onClick.AddListener(() => { GameAudio.PlayButton(); LeaveToLobby(); });
            sendChatButton?.onClick.AddListener(SendPendingEmoji);
            nextLevelButton?.onClick.AddListener(() => { GameAudio.PlayButton(); RequestNextLevel(); });
            chatBackspaceButton?.onClick.AddListener(() => { GameAudio.PlayButton(); BackspaceEmoji(); });
            passTurnButton?.onClick.AddListener(() => { GameAudio.PlayButton(); PassTurn(); });
            handoffContinueButton?.onClick.AddListener(() => { GameAudio.PlayButton(); DismissHandoff(); });
        }

        void OnTradeExecuted()
        {
            GameAudio.PlayExchange();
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
            _pendingEmojis.Clear();
            RefreshComposePreview();
            _confirmInFlight = false;
            _knownChatCount = 0;
            _hadLevelComplete = false;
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
            player.SeatIndex.OnValueChanged += (_, __) => RefreshCharacter();
        }

        void OnLocalOfferChanged(FixedString64Bytes previous, FixedString64Bytes next)
        {
            string prevId = ItemIds.Normalize(previous);
            string nextId = ItemIds.Normalize(next);
            if (string.IsNullOrEmpty(prevId) && !string.IsNullOrEmpty(nextId))
                GameAudio.PlayPlaced();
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
            if (player == null) return;
            if (source == PlayerNetworkState.Result)
            {
                bool toInventory = target >= 0 && target < player.Inventory.Count;
                bool toQuest = target >= PlayerNetworkState.Quest && target < PlayerNetworkState.Quest + player.QuestSubmitted.Count;
                if (!toInventory && !toQuest) return;
            }
            player.RequestMove(source, target);
        }

        void RefreshAll()
        {
            RefreshCharacter();
            BuildEmojiPicker();
            RefreshInventory();
            RefreshTrade();
            RefreshQuest();
            RefreshCraftVisuals();
            RefreshWin();
            RefreshChat();
            RefreshHotseatChrome();
        }

        void RefreshCharacter()
        {
            var player = GameSession.Instance?.GetLocalPlayer();
            if (characterImage == null || player == null)
                return;

            characterImage.sprite = player.UsesHostLoadout ? russiaSprite : chinaSprite;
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
                handoffLabel.text = string.Format(handoffTextFormat, name);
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
            SetOfferConfirmHighlight(myOfferConfirmHighlight, hasAnyOffer && localConfirmed);
            SetOfferConfirmHighlight(partnerOfferConfirmHighlight, hasAnyOffer && partnerConfirmed);
            RefreshConfirmButton(localConfirmed, hasAnyOffer);

            if (tradeStatusText != null)
            {
                tradeStatusText.text =
                    string.Format(tradeStatusFormat, localConfirmed ? confirmedText : waitingText, localOffer, partnerConfirmed ? confirmedText : waitingText);
            }
        }

        void SetOfferConfirmHighlight(Image highlight, bool confirmed)
        {
            if (highlight == null)
                return;
            highlight.enabled = confirmed;
            highlight.color = offerConfirmedColor;
        }

        void RefreshConfirmButton(bool localConfirmed, bool hasAnyOffer)
        {
            if (confirmTradeButton == null)
                return;

            confirmTradeButton.interactable = true;
            confirmTradeButton.gameObject.SetActive(hasAnyOffer && !_confirmInFlight && !IsHandoffBlocking());
            if (confirmTradeLabel != null)
                confirmTradeLabel.text = localConfirmed ? cancelConfirmText : confirmText;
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
                slot.Icon.color = i < player.QuestSubmitted.Count && player.QuestSubmitted[i] ? questSubmittedColor : questPendingColor;
            }
            questStatusText.text = player.QuestComplete.Value ? questCompleteText : questPendingText;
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
            int count = session.ChatLog.Count;
            bool arrived = false;
            for (int i = 0; i < count; i++)
            {
                string entry = ItemIds.Normalize(session.ChatLog[i]);
                int sep = entry.IndexOf(':');
                string emoji = sep >= 0 ? entry[(sep + 1)..] : entry;
                string sender = sep >= 0 ? entry[..sep] : "?";
                bool mine = ulong.TryParse(sender, out var id) && id == localIdentity;

                ChatBubbleView bubble = Instantiate(chatBubblePrefab, chatContent);
                bubble.gameObject.SetActive(true);
                bubble.SetEmoji(emoji, mine);

                if (i >= _knownChatCount && !mine)
                    arrived = true;
            }

            if (arrived)
                GameAudio.PlayMessageArrived();
            _knownChatCount = count;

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
            if (won && !_hadLevelComplete)
                GameAudio.PlayLevelEnd();
            _hadLevelComplete = won;
            if (winPanel != null)
                winPanel.SetActive(won);
            if (winText != null && won)
                winText.text = session.HasNextLevel ? levelCompleteText : gameCompleteText;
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
                confirmTradeButton.gameObject.SetActive(false);
            player.RequestConfirmTradeServerRpc(desired, session.TradeEpoch.Value);
        }

        void SelectEmoji(string emoji)
        {
            if (IsHandoffBlocking())
                return;
            if (string.IsNullOrEmpty(emoji) || _pendingEmojis.Count >= MaxPendingEmojis)
                return;
            GameAudio.PlayButton();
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
            GameAudio.PlayMessageSent();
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
