using System;
using System.Collections.Generic;
using TradeSim.Chat;
using TradeSim.Core;
using TradeSim.Levels;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TradeSim.Network
{
    public class GameSession : NetworkBehaviour
    {
        public static GameSession Instance { get; private set; }

        [SerializeField] LevelDefinition level;
        [SerializeField] ItemDatabase itemDatabase;
        [SerializeField] EmojiAllowlist emojiAllowlist;

        public NetworkVariable<bool> LevelComplete = new();
        public NetworkVariable<int> LevelIndex = new();
        public NetworkList<FixedString128Bytes> ChatLog = new();

        public LevelDefinition Level => level;
        public ItemDatabase Items => itemDatabase;
        public EmojiAllowlist Emojis => emojiAllowlist;
        public int CurrentLevelIndex => LevelIndex.Value;

        public static event Action ChatUpdated;
        public static event Action WinStateChanged;
        public static event Action TradeStateChanged;
        public static event Action LevelChanged;

        readonly Dictionary<ulong, PlayerNetworkState> _players = new();

        void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (level == null || itemDatabase == null || emojiAllowlist == null)
                Configure(GameContent.Level01, GameContent.Items, GameContent.Emojis);
            else
                GameContent.Build();

            ChatLog.OnListChanged += _ => ChatUpdated?.Invoke();
            LevelComplete.OnValueChanged += (_, __) => WinStateChanged?.Invoke();
            LevelIndex.OnValueChanged += (_, next) =>
            {
                ApplyLevelIndex(next);
                LevelChanged?.Invoke();
            };

            if (itemDatabase != null)
                itemDatabase.RebuildLookup();
            if (emojiAllowlist != null)
                emojiAllowlist.Rebuild();

            ApplyLevelIndex(LevelIndex.Value);

            if (IsServer)
            {
                foreach (PlayerNetworkState player in EnumerateConnectedPlayers())
                {
                    RegisterPlayer(player);
                    player.ServerEnsureInventoryInitialized();
                }
            }

            ChatUpdated?.Invoke();
            WinStateChanged?.Invoke();
            TradeStateChanged?.Invoke();
            LevelChanged?.Invoke();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        public void Configure(LevelDefinition levelDef, ItemDatabase database, EmojiAllowlist allowlist)
        {
            level = levelDef;
            itemDatabase = database;
            emojiAllowlist = allowlist;
        }

        void ApplyLevelIndex(int index)
        {
            LevelDefinition def = GameContent.GetLevel(index);
            if (def != null)
                level = def;
        }

        public bool HasNextLevel => GameContent.GetLevel(LevelIndex.Value + 1) != null;

        public void ServerAdvanceLevel()
        {
            if (!IsServer)
                return;

            int next = LevelIndex.Value + 1;
            LevelDefinition def = GameContent.GetLevel(next);
            if (def == null)
                return;

            LevelComplete.Value = false;
            level = def;
            LevelIndex.Value = next;

            foreach (PlayerNetworkState player in AllPlayers())
                player.ServerResetForLevel();

            NotifyTradeClientsClientRpc();
            LevelChanged?.Invoke();
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestNextLevelServerRpc(ServerRpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId)
                return;
            if (!LevelComplete.Value)
                return;
            ServerAdvanceLevel();
        }

        public void RegisterPlayer(PlayerNetworkState player)
        {
            _players[player.OwnerClientId] = player;
        }

        public void UnregisterPlayer(PlayerNetworkState player)
        {
            _players.Remove(player.OwnerClientId);
        }

        public PlayerNetworkState GetLocalPlayer()
        {
            if (NetworkManager.Singleton == null)
                return null;
            return FindPlayer(NetworkManager.Singleton.LocalClientId);
        }

        public PlayerNetworkState GetPartner()
        {
            if (NetworkManager.Singleton == null)
                return null;
            ulong localId = NetworkManager.Singleton.LocalClientId;
            foreach (var player in AllPlayers())
            {
                if (player.OwnerClientId != localId)
                    return player;
            }

            return null;
        }

        public PlayerNetworkState FindPlayer(ulong clientId)
        {
            if (_players.TryGetValue(clientId, out var cached) && cached != null)
                return cached;

            foreach (PlayerNetworkState player in EnumerateConnectedPlayers())
            {
                _players[player.OwnerClientId] = player;
                if (player.OwnerClientId == clientId)
                    return player;
            }

            return null;
        }

        IEnumerable<PlayerNetworkState> AllPlayers()
        {
            foreach (PlayerNetworkState player in EnumerateConnectedPlayers())
            {
                _players[player.OwnerClientId] = player;
                yield return player;
            }
        }

        static IEnumerable<PlayerNetworkState> EnumerateConnectedPlayers()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
                yield break;

            foreach (NetworkClient client in nm.ConnectedClientsList)
            {
                if (client.PlayerObject == null)
                    continue;
                if (!client.PlayerObject.TryGetComponent(out PlayerNetworkState player))
                    continue;
                yield return player;
            }
        }

        public void ServerOnOfferChanged()
        {
            NotifyTradeClientsClientRpc();
        }

        public void ServerClearTradeConfirmations()
        {
            if (!IsServer)
                return;
            foreach (PlayerNetworkState player in AllPlayers())
                player.TradeConfirmed.Value = false;
        }

        public void ServerTryExecuteTrade()
        {
            if (!IsServer || level == null)
                return;

            PlayerNetworkState host = FindPlayer(NetworkManager.ServerClientId);
            PlayerNetworkState client = null;
            foreach (var player in AllPlayers())
            {
                if (player.OwnerClientId != NetworkManager.ServerClientId)
                {
                    client = player;
                    break;
                }
            }

            if (host == null || client == null)
                return;

            string hostOffer = ItemIds.Normalize(host.OfferedItemId.Value);
            string clientOffer = ItemIds.Normalize(client.OfferedItemId.Value);
            bool hostGives = !string.IsNullOrEmpty(hostOffer);
            bool clientGives = !string.IsNullOrEmpty(clientOffer);

            if (!hostGives && !clientGives)
                return;

            bool oneSided = hostGives ^ clientGives;
            if (oneSided && !level.allowOneSidedTrade)
                return;

            if (!host.TradeConfirmed.Value || !client.TradeConfirmed.Value)
                return;

            if (hostGives && !host.ServerHasItem(hostOffer))
                return;
            if (clientGives && !client.ServerHasItem(clientOffer))
                return;

            if (hostGives && !clientGives && client.ServerFindEmptySlot() < 0)
                return;
            if (clientGives && !hostGives && host.ServerFindEmptySlot() < 0)
                return;

            if (hostGives)
                host.ServerRemoveItem(hostOffer);
            if (clientGives)
                client.ServerRemoveItem(clientOffer);

            bool ok = true;
            if (hostGives)
                ok &= client.ServerTryAddItem(hostOffer);
            if (ok && clientGives)
                ok &= host.ServerTryAddItem(clientOffer);

            if (!ok)
            {
                if (hostGives)
                    host.ServerTryAddItem(hostOffer);
                if (clientGives)
                    client.ServerTryAddItem(clientOffer);
                if (hostGives)
                    client.ServerRemoveItem(hostOffer);
                if (clientGives)
                    host.ServerRemoveItem(clientOffer);
                return;
            }

            host.OfferedItemId.Value = default;
            client.OfferedItemId.Value = default;
            host.TradeConfirmed.Value = false;
            client.TradeConfirmed.Value = false;
            host.RefreshQuestServer();
            client.RefreshQuestServer();
            NotifyTradeClientsClientRpc();
        }

        public void ServerTryCraft(PlayerNetworkState player, string ingredientA, string ingredientB)
        {
            if (!IsServer || level == null || player == null)
                return;
            Gameplay.CraftSystem.TryCraft(player, level, ingredientA, ingredientB);
        }

        public void ServerReceiveEmoji(ulong senderId, string emojiPayload)
        {
            if (!IsServer || emojiAllowlist == null)
                return;
            if (string.IsNullOrEmpty(emojiPayload))
                return;

            string[] parts = emojiPayload.Split('|');
            var valid = new System.Collections.Generic.List<string>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                string emoji = parts[i];
                if (string.IsNullOrEmpty(emoji))
                    continue;
                if (!emojiAllowlist.IsAllowed(emoji))
                    return;
                valid.Add(emoji);
            }

            if (valid.Count == 0)
                return;

            string payload = string.Join("|", valid);
            ChatLog.Add(new FixedString128Bytes($"{senderId}:{payload}"));
            while (ChatLog.Count > 50)
                ChatLog.RemoveAt(0);
        }

        public void ServerCheckWin()
        {
            if (!IsServer)
                return;

            int count = 0;
            bool allComplete = true;
            foreach (var player in AllPlayers())
            {
                count++;
                if (!player.QuestComplete.Value)
                    allComplete = false;
            }

            if (count >= 2 && allComplete)
                LevelComplete.Value = true;
        }

        [ClientRpc]
        void NotifyTradeClientsClientRpc()
        {
            TradeStateChanged?.Invoke();
        }
    }
}
