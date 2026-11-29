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
        public NetworkVariable<bool> QuestComplete = new();
        public NetworkVariable<bool> TradeConfirmed = new();
        public NetworkVariable<FixedString64Bytes> OfferedItemId = new();
        public NetworkVariable<byte> SeatIndex = new();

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

            if (IsServer)
                ServerAssignSeatIfNeeded();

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
            GameSession.Instance?.UnregisterPlayer(this);
        }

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
            bool complete = true;
            foreach (ItemDefinition needed in loadout.questItems)
            {
                if (needed == null || !ServerHasItem(needed.itemId))
                {
                    complete = false;
                    break;
                }
            }

            QuestComplete.Value = complete;
            session.ServerCheckWin();
        }

        [ServerRpc]
        public void RequestSelectOfferServerRpc(FixedString64Bytes itemId)
        {
            if (TradeConfirmed.Value)
                return;

            string id = ItemIds.Normalize(itemId);
            if (!string.IsNullOrEmpty(id) && !ServerHasItem(id))
                return;

            OfferedItemId.Value = string.IsNullOrEmpty(id) ? default : new FixedString64Bytes(id);
            GameSession.Instance?.ServerClearTradeConfirmations();
            GameSession.Instance?.ServerOnOfferChanged();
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
        public void RequestCraftServerRpc(FixedString64Bytes ingredientA, FixedString64Bytes ingredientB)
        {
            GameSession.Instance?.ServerTryCraft(this, ingredientA.ToString(), ingredientB.ToString());
        }

        [ServerRpc]
        public void RequestSendEmojiServerRpc(FixedString512Bytes emoji)
        {
            GameSession.Instance?.ServerReceiveEmoji(ChatIdentity, emoji.ToString());
        }
    }
}
