using System;
using TradeSim.Core;
using TradeSim.Levels;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TradeSim.Network
{
    public class PlayerNetworkState : NetworkBehaviour
    {
        public NetworkList<FixedString64Bytes> Inventory = new();
        public NetworkList<FixedString64Bytes> CraftSlots = new();
        public NetworkList<bool> QuestSubmitted = new();
        public bool OperationPending { get; private set; }
        public NetworkVariable<bool> QuestComplete = new();
        public NetworkVariable<bool> TradeConfirmed = new();
        public NetworkVariable<FixedString64Bytes> OfferedItemId = new();
        public NetworkVariable<byte> SeatIndex = new();
        public NetworkVariable<PlayerActivityZone> ActivityZone = new();

        public static event Action<PlayerNetworkState> LocalPlayerSpawned;
        public static event Action InventoryChanged;

        public bool UsesHostLoadout => SeatIndex.Value == 0;

        public ulong ChatIdentity =>
            GameSession.Instance != null && GameSession.Instance.IsHotseat
                ? SeatIndex.Value
                : OwnerClientId;

        public override void OnNetworkSpawn()
        {
            Inventory.OnListChanged += OnInventoryChanged;
            CraftSlots.OnListChanged += OnInventoryChanged;
            QuestSubmitted.OnListChanged += OnQuestChanged;
            OfferedItemId.OnValueChanged += OnOfferChanged;
            QuestComplete.OnValueChanged += OnFlagChanged;
            TradeConfirmed.OnValueChanged += OnFlagChanged;
            if (IsServer) ServerAssignSeatIfNeeded();
            GameSession.Instance?.RegisterPlayer(this);
            if (IsOwner)
                LocalPlayerSpawned?.Invoke(this);

            if (IsServer && GameSession.Instance != null && GameSession.Instance.Level != null)
                ServerEnsureInventoryInitialized();

            InventoryChanged?.Invoke();
        }

        void ServerAssignSeatIfNeeded()
        {
            if (!IsServer)
                return;

            var session = GameSession.Instance;
            if (session != null && session.IsHotseat)
                return;

            SeatIndex.Value = (byte)(OwnerClientId == NetworkManager.ServerClientId ? 0 : 1);
        }

        public void ServerSetSeat(byte seat)
        {
            if (!IsServer)
                return;
            SeatIndex.Value = seat;
            GameSession.Instance?.RegisterPlayer(this);
        }

        public void ServerEnsureInventoryInitialized()
        {
            if (!IsServer)
                return;
            if (HasAnyInventoryItem())
                return;
            ServerInitInventory();
        }

        bool HasAnyInventoryItem()
        {
            for (int i = 0; i < Inventory.Count; i++)
            {
                if (!string.IsNullOrEmpty(ItemIds.Normalize(Inventory[i])))
                    return true;
            }

            return false;
        }

        public void ServerResetForLevel()
        {
            if (!IsServer)
                return;
            OfferedItemId.Value = default;
            TradeConfirmed.Value = false;
            QuestComplete.Value = false;
            ServerInitInventory();
        }

        public override void OnNetworkDespawn()
        {
            Inventory.OnListChanged -= OnInventoryChanged;
            CraftSlots.OnListChanged -= OnInventoryChanged;
            QuestSubmitted.OnListChanged -= OnQuestChanged;
            OfferedItemId.OnValueChanged -= OnOfferChanged;
            QuestComplete.OnValueChanged -= OnFlagChanged;
            TradeConfirmed.OnValueChanged -= OnFlagChanged;
            OperationPending = false;
            GameSession.Instance?.UnregisterPlayer(this);
        }

        void OnFlagChanged(bool previous, bool current) => InventoryChanged?.Invoke();
        void OnQuestChanged(NetworkListEvent<bool> change) => InventoryChanged?.Invoke();
        void OnOfferChanged(FixedString64Bytes oldValue, FixedString64Bytes newValue) => InventoryChanged?.Invoke();

        void OnInventoryChanged(NetworkListEvent<FixedString64Bytes> changeEvent)
        {
            InventoryChanged?.Invoke();
        }

        void ServerInitInventory()
        {
            var session = GameSession.Instance;
            if (session == null || session.Level == null)
                return;

            RoleLoadout loadout = session.Level.GetLoadout(UsesHostLoadout);
            OperationPending = false;
            OfferedItemId.Value = default;
            CraftSlots.Clear();
            CraftSlots.Add(default);
            CraftSlots.Add(default);
            QuestSubmitted.Clear();
            foreach (var needed in loadout.questItems) QuestSubmitted.Add(false);
            Inventory.Clear();

            int slots = session.Level.maxSlots;
            for (int i = 0; i < slots; i++)
                Inventory.Add(default);

            for (int i = 0; i < loadout.startingItems.Count && i < slots; i++)
            {
                ItemDefinition item = loadout.startingItems[i];
                if (item != null && !string.IsNullOrEmpty(item.itemId))
                    Inventory[i] = new FixedString64Bytes(ItemIds.Normalize(item.itemId));
            }

            RefreshQuestServer();
            InventoryChanged?.Invoke();
        }

        public bool ServerHasItem(string itemId)
        {
            return ServerCountItem(itemId) > 0;
        }

        public int ServerCountItem(string itemId)
        {
            string id = ItemIds.Normalize(itemId);
            int count = 0;
            for (int i = 0; i < Inventory.Count; i++)
            {
                if (ItemIds.Normalize(Inventory[i]) == id)
                    count++;
            }

            return count;
        }

        public int ServerFindItemSlot(string itemId)
        {
            string id = ItemIds.Normalize(itemId);
            for (int i = 0; i < Inventory.Count; i++)
            {
                if (ItemIds.Normalize(Inventory[i]) == id)
                    return i;
            }

            return -1;
        }

        public int ServerFindEmptySlot()
        {
            for (int i = 0; i < Inventory.Count; i++)
            {
                if (string.IsNullOrEmpty(ItemIds.Normalize(Inventory[i])))
                    return i;
            }

            return -1;
        }

        public void ServerSetSlot(int index, string itemId)
        {
            if (index < 0 || index >= Inventory.Count)
                return;
            string id = ItemIds.Normalize(itemId);
            Inventory[index] = string.IsNullOrEmpty(id)
                ? default
                : new FixedString64Bytes(id);
            RefreshQuestServer();
        }

        public void ServerRemoveItem(string itemId)
        {
            int slot = ServerFindItemSlot(itemId);
            if (slot >= 0)
                ServerSetSlot(slot, null);
        }

        public bool ServerTryAddItem(string itemId)
        {
            int empty = ServerFindEmptySlot();
            if (empty < 0)
                return false;
            ServerSetSlot(empty, itemId);
            return true;
        }

        public void RefreshQuestServer()
        {
            var session = GameSession.Instance;
            if (session == null || session.Level == null)
                return;

            RoleLoadout loadout = session.Level.GetLoadout(UsesHostLoadout);
            bool complete = QuestSubmitted.Count == loadout.questItems.Count;
            for (int i = 0; i < QuestSubmitted.Count; i++)
                complete &= QuestSubmitted[i];

            QuestComplete.Value = complete;
            session.ServerCheckWin();
        }

        // Inventory addresses are their indices; other containers have stable reserved addresses.
        public const int CraftA = 100, CraftB = 101, Offer = 200, Quest = 300, Result = 400, PartnerOffer = 500;

        public bool IsWritableSlot(int address) =>
            (address >= 0 && address < Inventory.Count) ||
            ((address == CraftA || address == CraftB) && CraftSlots.Count == 2) || address == Offer;

        public string ReadSlot(int address)
        {
            if (address >= 0 && address < Inventory.Count) return ItemIds.Normalize(Inventory[address]);
            if ((address == CraftA || address == CraftB) && CraftSlots.Count == 2)
                return ItemIds.Normalize(CraftSlots[address - CraftA]);
            return address == Offer ? ItemIds.Normalize(OfferedItemId.Value) : string.Empty;
        }

        void WriteSlot(int address, string id)
        {
            FixedString64Bytes value = string.IsNullOrEmpty(id) ? default : new FixedString64Bytes(id);
            if (address < Inventory.Count) Inventory[address] = value;
            else if (address == Offer) OfferedItemId.Value = value;
            else CraftSlots[address - CraftA] = value;
        }

        public void RequestMove(int source, int target)
        {
            if (!IsOwner || OperationPending) return;
            OperationPending = true;
            RequestMoveServerRpc(source, target, new FixedString64Bytes(
                source == Result ? CraftPreview()?.result.itemId ?? "" : ReadSlot(source)),
                new FixedString64Bytes(ReadSlot(target)));
        }

        public TradeSim.Core.CraftRecipe CraftPreview() => CraftSlots.Count == 2
            ? TradeSim.Gameplay.CraftSystem.FindRecipe(GameSession.Instance?.Level, ReadSlot(CraftA), ReadSlot(CraftB)) : null;

        public bool ServerMove(int source, int target, string expectedSource, string expectedTarget)
        {
            if (!IsServer || GameSession.Instance == null || GameSession.Instance.LevelComplete.Value || source == target)
                return false;
            if ((source == Offer || target == Offer) && TradeConfirmed.Value) return false;
            if (source == Result)
                return ServerTakeCraft(target, expectedSource);
            if (!IsWritableSlot(source)) return false;
            string item = ReadSlot(source);
            if (string.IsNullOrEmpty(item) || item != expectedSource) return false;
            var loadout = GameSession.Instance.Level.GetLoadout(UsesHostLoadout);
            int questIndex = target - Quest;
            if (questIndex >= 0 && questIndex < loadout.questItems.Count)
            {
                if (questIndex >= QuestSubmitted.Count || QuestSubmitted[questIndex] ||
                    loadout.questItems[questIndex]?.itemId != item) return false;
                WriteSlot(source, null);
                QuestSubmitted[questIndex] = true;
                FinishMove(source, target);
                return true;
            }
            if (!IsWritableSlot(target) || ReadSlot(target) != expectedTarget) return false;
            string other = ReadSlot(target);
            WriteSlot(source, other);
            WriteSlot(target, item);
            FinishMove(source, target);
            return true;
        }

        bool ServerTakeCraft(int target, string expectedResult)
        {
            var recipe = CraftPreview();
            if (recipe == null || recipe.result.itemId != expectedResult) return false;

            bool toInventory = target >= 0 && target < Inventory.Count;
            var loadout = GameSession.Instance.Level.GetLoadout(UsesHostLoadout);
            int questIndex = target - Quest;
            bool toQuest = questIndex >= 0 && questIndex < loadout.questItems.Count && questIndex < QuestSubmitted.Count;
            if (!toInventory && !toQuest) return false;
            if (toInventory && !string.IsNullOrEmpty(ReadSlot(target))) return false;
            if (toQuest && (QuestSubmitted[questIndex] || loadout.questItems[questIndex]?.itemId != recipe.result.itemId)) return false;

            for (int i = 0; i < 2; i++)
            {
                GameContent.TryGetItem(ReadSlot(CraftA + i), out var ingredient);
                if (ingredient == null || ingredient.tag != "tool") WriteSlot(CraftA + i, null);
            }
            if (toQuest)
                QuestSubmitted[questIndex] = true;
            else
                WriteSlot(target, recipe.result.itemId);
            FinishMove(Result, target);
            return true;
        }

        void FinishMove(int source, int target)
        {
            if (source == Offer || target == Offer)
            {
                GameSession.Instance.ServerBumpTradeEpoch();
                GameSession.Instance.ServerClearTradeConfirmations();
                GameSession.Instance.ServerOnOfferChanged();
            }
            RefreshQuestServer();
        }

        [ServerRpc]
        void RequestMoveServerRpc(int source, int target, FixedString64Bytes expectedSource, FixedString64Bytes expectedTarget)
        {
            ServerMove(source, target, expectedSource.ToString(), expectedTarget.ToString());
            MoveFinishedClientRpc(new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } } });
        }

        [ClientRpc]
        void MoveFinishedClientRpc(ClientRpcParams clientRpcParams = default)
        {
            OperationPending = false;
            InventoryChanged?.Invoke();
        }

        [ServerRpc]
        public void RequestConfirmTradeServerRpc(bool confirmed, ushort epoch)
        {
            var session = GameSession.Instance;
            if (session == null)
                return;
            if (epoch != session.TradeEpoch.Value)
                return;
            if (confirmed && !session.ServerHasAnyOffer())
                return;

            TradeConfirmed.Value = confirmed;
            session.ServerOnOfferChanged();
            session.ServerTryExecuteTrade();
        }

        [ServerRpc]
        public void RequestActivityServerRpc(PlayerActivityZone zone)
        {
            if (zone < PlayerActivityZone.None || zone > PlayerActivityZone.EmojiChat || ActivityZone.Value == zone) return;
            ActivityZone.Value = zone;
        }

        [ServerRpc]
        public void RequestSendEmojiServerRpc(FixedString512Bytes emoji)
        {
            GameSession.Instance?.ServerReceiveEmoji(ChatIdentity, emoji.ToString());
        }
    }
}
