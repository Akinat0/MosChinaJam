using TradeSim.Core;
using TradeSim.Network;
using Unity.Netcode;
using UnityEngine;

namespace TradeSim.UI
{
    public class GameSceneInstaller : MonoBehaviour
    {
        [SerializeField] GameHud gameHud;
        [SerializeField] GameSession gameSessionPrefab;

        void Start()
        {
            SpawnSessionIfHost();
        }

        void SpawnSessionIfHost()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
                return;
            if (GameSession.Instance != null)
                return;

            if (gameSessionPrefab == null)
            {
                var loaded = Resources.Load<GameObject>("Network/GameSession");
                if (loaded != null)
                    gameSessionPrefab = loaded.GetComponent<GameSession>();
            }

            if (gameSessionPrefab == null)
            {
                Debug.LogError("GameSession prefab missing");
                return;
            }

            NetworkPrefabCatalog.RegisterAll(NetworkManager.Singleton);
            GameSession session = Instantiate(gameSessionPrefab);
            session.name = "GameSession";
            session.Configure(GameContent.GetLevel(0), GameContent.Items, GameContent.Emojis);
            session.NetworkObject.Spawn();
            if (HotseatRuntime.Enabled)
                session.ServerEnsureHotseatSeatB();
        }
    }
}
