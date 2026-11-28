using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace TradeSim.Network
{
    public class RelayBootstrap : MonoBehaviour
    {
        public static RelayBootstrap Instance { get; private set; }

        public string JoinCode { get; private set; } = string.Empty;
        public bool IsReady { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public async Task EnsureServicesAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            IsReady = true;
        }

        public async Task<string> StartHostAsync(int maxConnections = 1)
        {
            await EnsureServicesAsync();
            NetworkPrefabCatalog.EnsureNetworkManager();

            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
            JoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
                throw new InvalidOperationException("NetworkManager.Singleton is null");

            NetworkPrefabCatalog.WireTransport(nm);

            ConfigureTransportForRelay(nm, allocation);

            if (!nm.StartHost())
                throw new InvalidOperationException("Failed to StartHost");

            return JoinCode;
        }

        public async Task StartClientAsync(string joinCode)
        {
            await EnsureServicesAsync();
            NetworkPrefabCatalog.EnsureNetworkManager();

            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
            JoinCode = joinCode;

            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
                throw new InvalidOperationException("NetworkManager.Singleton is null");

            ConfigureTransportForRelay(nm, allocation);

            if (!nm.StartClient())
                throw new InvalidOperationException("Failed to StartClient");
        }

        static void ConfigureTransportForRelay(NetworkManager nm, Allocation allocation)
        {
            NetworkPrefabCatalog.WireTransport(nm);
            var transport = RequireTransport(nm);
            transport.UseWebSockets = RelayConnectionType == "wss";
            transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayConnectionType));
        }

        static void ConfigureTransportForRelay(NetworkManager nm, JoinAllocation allocation)
        {
            NetworkPrefabCatalog.WireTransport(nm);
            var transport = RequireTransport(nm);
            transport.UseWebSockets = RelayConnectionType == "wss";
            transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayConnectionType));
        }

        static UnityTransport RequireTransport(NetworkManager nm)
        {
            var transport = nm.GetComponent<UnityTransport>();
            if (transport == null)
                throw new InvalidOperationException("UnityTransport missing on NetworkManager");
            return transport;
        }

        static string RelayConnectionType
        {
            get
            {
#if UNITY_WEBGL
                return "wss";
#else
                return "dtls";
#endif
            }
        }
    }
}
