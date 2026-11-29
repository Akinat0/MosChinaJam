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
        public NetworkVariable<bool> HotseatMode = new();
        public NetworkVariable<ushort> TradeEpoch = new();
        public NetworkList<FixedString512Bytes> ChatLog = new();

        public LevelDefinition Level => level;
        public ItemDatabase Items => itemDatabase;
        public EmojiAllowlist Emojis => emojiAllowlist;
        public int CurrentLevelIndex => LevelIndex.Value;
        public bool IsHotseat => HotseatMode.Value;
        public int ActiveSeat { get; private set; }

        public static event Action ChatUpdated;
        public static event Action WinStateChanged;
        public static event Action TradeStateChanged;
        public static event Action LevelChanged;
        public static event Action ActiveSeatChanged;

        readonly List<PlayerNetworkState> _players = new();
        PlayerNetworkState _hotseatSeatB;
        bool _hotseatSeatBSpawned;

        public const int MaxChatEmojis = 10;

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
                if (HotseatRuntime.Enabled)
                    HotseatMode.Value = true;

                foreach (PlayerNetworkState player in EnumerateConnectedPlayers())
                {
                    if (IsHotseat)
                        player.ServerSetSeat(0);
                    RegisterPlayer(player);
                    player.ServerEnsureInventoryInitialized();
                }

                if (IsHotseat)
                    ServerEnsureHotseatSeatB();
            }

            ActiveSeat = 0;
            ChatUpdated?.Invoke();
            WinStateChanged?.Invoke();
            TradeStateChanged?.Invoke();
            LevelChanged?.Invoke();
            ActiveSeatChanged?.Invoke();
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

        public void ServerBumpTradeEpoch()
        {
            if (!IsServer)
                return;
            TradeEpoch.Value++;
        }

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
            ServerBumpTradeEpoch();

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

        public void ServerEnsureHotseatSeatB()
        {
            if (!IsServer || !IsHotseat || _hotseatSeatBSpawned)
                return;

            GameObject prefab = NetworkPrefabCatalog.PlayerPrefab;
            if (prefab == null)
            {
                Debug.LogError("Hotseat: PlayerNetwork prefab missing");
                return;
            }

            NetworkPrefabCatalog.RegisterAll(NetworkManager.Singleton);
            GameObject instance = Instantiate(prefab);
            instance.name = "PlayerNetwork_SeatB";
            var net = instance.GetComponent<NetworkObject>();
            net.SpawnWithOwnership(NetworkManager.ServerClientId);
            var state = instance.GetComponent<PlayerNetworkState>();
            state.ServerSetSeat(1);
            state.ServerResetForLevel();
            _hotseatSeatB = state;
            _hotseatSeatBSpawned = true;
            RegisterPlayer(state);
        }

        public void SetActiveSeat(int seat)
        {
            int next = seat < 0 ? 0 : seat > 1 ? 1 : seat;
            if (ActiveSeat == next)
                return;
            ActiveSeat = next;
            ActiveSeatChanged?.Invoke();
            TradeStateChanged?.Invoke();
        }

        public void PassHotseatTurn()
        {
            if (!IsHotseat)
                return;
            SetActiveSeat(1 - ActiveSeat);
        }

        public void RegisterPlayer(PlayerNetworkState player)
        {
            if (player == null)
                return;
            if (!_players.Contains(player))
                _players.Add(player);
        }

        public void UnregisterPlayer(PlayerNetworkState player)
        {
            _players.Remove(player);
            if (_hotseatSeatB == player)
            {
                _hotseatSeatB = null;
                _hotseatSeatBSpawned = false;
            }
        }

        public PlayerNetworkState GetLocalPlayer()
        {
            if (IsHotseat)
                return GetPlayerBySeat((byte)ActiveSeat);

            if (NetworkManager.Singleton == null)
                return null;
            return FindPlayerByClientId(NetworkManager.Singleton.LocalClientId);
        }

        public PlayerNetworkState GetPartner()
        {
            if (IsHotseat)
                return GetPlayerBySeat((byte)(1 - ActiveSeat));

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

        public PlayerNetworkState GetPlayerBySeat(byte seat)
        {
            foreach (PlayerNetworkState player in AllPlayers())
            {
                if (player.SeatIndex.Value == seat)
                    return player;
            }

            return null;
        }

        public PlayerNetworkState FindPlayerByClientId(ulong clientId)
        {
            foreach (PlayerNetworkState player in AllPlayers())
            {
                if (player.OwnerClientId == clientId)
                    return player;
            }

            return null;
        }

        IEnumerable<PlayerNetworkState> AllPlayers()
        {
            var seen = new HashSet<PlayerNetworkState>();
            foreach (PlayerNetworkState player in EnumerateConnectedPlayers())
            {
                if (seen.Add(player))
                    yield return player;
            }

            for (int i = 0; i < _players.Count; i++)
            {
                PlayerNetworkState player = _players[i];
                if (player != null && seen.Add(player))
                    yield return player;
            }

            if (_hotseatSeatB != null && seen.Add(_hotseatSeatB))
                yield return _hotseatSeatB;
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

        public bool ServerHasAnyOffer()
        {
            foreach (PlayerNetworkState player in AllPlayers())
            {
                if (!string.IsNullOrEmpty(ItemIds.Normalize(player.OfferedItemId.Value)))
                    return true;
            }

            return false;
        }

        public void ServerTryExecuteTrade()
        {
            if (!IsServer || level == null)
                return;

            PlayerNetworkState seatA = GetPlayerBySeat(0);
            PlayerNetworkState seatB = GetPlayerBySeat(1);

            if (seatA == null || seatB == null)
                return;

            string offerA = ItemIds.Normalize(seatA.OfferedItemId.Value);
            string offerB = ItemIds.Normalize(seatB.OfferedItemId.Value);
            bool aGives = !string.IsNullOrEmpty(offerA);
            bool bGives = !string.IsNullOrEmpty(offerB);

            if (!aGives && !bGives)
                return;

            bool oneSided = aGives ^ bGives;
            if (oneSided && !level.allowOneSidedTrade)
                return;

            if (!seatA.TradeConfirmed.Value || !seatB.TradeConfirmed.Value)
                return;

            if (aGives && !seatA.ServerHasItem(offerA))
                return;
            if (bGives && !seatB.ServerHasItem(offerB))
                return;

            if (aGives && !bGives && seatB.ServerFindEmptySlot() < 0)
                return;
            if (bGives && !aGives && seatA.ServerFindEmptySlot() < 0)
                return;

            if (aGives)
                seatA.ServerRemoveItem(offerA);
            if (bGives)
                seatB.ServerRemoveItem(offerB);

            bool ok = true;
            if (aGives)
                ok &= seatB.ServerTryAddItem(offerA);
            if (ok && bGives)
                ok &= seatA.ServerTryAddItem(offerB);

            if (!ok)
            {
                if (aGives)
                    seatA.ServerTryAddItem(offerA);
                if (bGives)
                    seatB.ServerTryAddItem(offerB);
                if (aGives)
                    seatB.ServerRemoveItem(offerA);
                if (bGives)
                    seatA.ServerRemoveItem(offerB);
                return;
            }

            seatA.OfferedItemId.Value = default;
            seatB.OfferedItemId.Value = default;
            seatA.TradeConfirmed.Value = false;
            seatB.TradeConfirmed.Value = false;
            ServerBumpTradeEpoch();
            seatA.RefreshQuestServer();
            seatB.RefreshQuestServer();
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
            var valid = new List<string>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                if (valid.Count >= MaxChatEmojis)
                    break;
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
            ChatLog.Add(new FixedString512Bytes($"{senderId}:{payload}"));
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
