using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace TradeSim.Network
{
    public static class NetworkPrefabCatalog
    {
        const string PlayerResourcePath = "Network/PlayerNetwork";
        const string SessionResourcePath = "Network/GameSession";

        static GameObject _playerPrefab;
        static GameObject _sessionPrefab;
        static NetworkManager _registeredFor;

        public static GameObject PlayerPrefab
        {
            get
            {
                if (_playerPrefab == null)
                    _playerPrefab = Resources.Load<GameObject>(PlayerResourcePath);
                return _playerPrefab;
            }
        }

        public static GameObject SessionPrefab
        {
            get
            {
                if (_sessionPrefab == null)
                    _sessionPrefab = Resources.Load<GameObject>(SessionResourcePath);
                return _sessionPrefab;
            }
        }

        public static void EnsureNetworkManager()
        {
            if (NetworkManager.Singleton != null)
            {
                WireTransport(NetworkManager.Singleton);
                RegisterAll(NetworkManager.Singleton);
                return;
            }

            var go = new GameObject("NetworkManager");
            Object.DontDestroyOnLoad(go);
            var transport = go.AddComponent<UnityTransport>();
            var nm = go.AddComponent<NetworkManager>();
            go.AddComponent<NetworkStartup>();

            if (nm.NetworkConfig == null)
                nm.NetworkConfig = new NetworkConfig();

            nm.NetworkConfig.NetworkTransport = transport;
            NetworkStartup.Apply(nm);
            RegisterAll(nm);
        }

        public static void WireTransport(NetworkManager nm)
        {
            if (nm == null)
                return;

            if (nm.NetworkConfig == null)
                nm.NetworkConfig = new NetworkConfig();

            var transport = nm.GetComponent<UnityTransport>();
            if (transport == null)
                transport = nm.gameObject.AddComponent<UnityTransport>();

            if (nm.NetworkConfig.NetworkTransport == null)
                nm.NetworkConfig.NetworkTransport = transport;

#if UNITY_WEBGL
            transport.UseWebSockets = true;
#endif
        }

        public static void RegisterAll(NetworkManager nm)
        {
            if (nm == null)
                return;

            if (nm.NetworkConfig == null)
                nm.NetworkConfig = new NetworkConfig();

            WireTransport(nm);

            if (_registeredFor == nm)
                return;

            GameObject player = PlayerPrefab;
            GameObject session = SessionPrefab;

            if (player == null)
            {
                Debug.LogError($"Missing Resources/{PlayerResourcePath}.prefab — run TradeSim/Rebuild Network Prefabs");
                return;
            }

            if (session == null)
            {
                Debug.LogError($"Missing Resources/{SessionResourcePath}.prefab — run TradeSim/Rebuild Network Prefabs");
                return;
            }

            nm.NetworkConfig.PlayerPrefab = player;
            nm.NetworkConfig.EnableSceneManagement = true;
            nm.NetworkConfig.ConnectionApproval = false;

            if (!IsPrefabRegistered(nm, player))
                TryAddPrefab(nm, player);
            if (!IsPrefabRegistered(nm, session))
                TryAddPrefab(nm, session);

            _registeredFor = nm;
        }

        static bool IsPrefabRegistered(NetworkManager nm, GameObject prefab)
        {
            if (prefab == null || nm.NetworkConfig?.Prefabs == null)
                return false;

            foreach (NetworkPrefab entry in nm.NetworkConfig.Prefabs.Prefabs)
            {
                if (entry != null && entry.Prefab == prefab)
                    return true;
            }

            return false;
        }

        static void TryAddPrefab(NetworkManager nm, GameObject prefab)
        {
            if (prefab == null || IsPrefabRegistered(nm, prefab))
                return;

            try
            {
                nm.AddNetworkPrefab(prefab);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"AddNetworkPrefab({prefab.name}): {ex.Message}");
            }
        }
    }
}
