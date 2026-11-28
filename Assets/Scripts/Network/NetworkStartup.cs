using Unity.Netcode;
using UnityEngine;

namespace TradeSim.Network
{
    [RequireComponent(typeof(NetworkManager))]
    public class NetworkStartup : MonoBehaviour
    {
        void Start()
        {
            Apply(GetComponent<NetworkManager>());
        }

        public static void Apply(NetworkManager nm)
        {
            if (nm == null)
                return;

            if (nm.NetworkConfig == null)
                nm.NetworkConfig = new NetworkConfig();

            nm.NetworkConfig.EnableSceneManagement = true;
            nm.NetworkConfig.ConnectionApproval = false;
        }
    }
}
