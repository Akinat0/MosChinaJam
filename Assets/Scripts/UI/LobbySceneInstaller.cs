using TradeSim.Network;
using UnityEngine;

namespace TradeSim.UI
{
    public class LobbySceneInstaller : MonoBehaviour
    {
        [SerializeField] LobbyUI lobbyUi;
        [SerializeField] RelayBootstrap relayBootstrapPrefab;

        void Awake()
        {
            NetworkPrefabCatalog.EnsureNetworkManager();
            if (RelayBootstrap.Instance == null && relayBootstrapPrefab != null)
                Instantiate(relayBootstrapPrefab);
        }
    }
}
