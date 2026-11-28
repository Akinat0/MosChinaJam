using System;
using System.Threading.Tasks;
using TMPro;
using TradeSim.Network;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TradeSim.UI
{
    public class LobbyUI : MonoBehaviour
    {
        [SerializeField] TMP_InputField joinCodeInput;
        [SerializeField] TMP_Text statusText;
        [SerializeField] TMP_Text joinCodeDisplay;
        [SerializeField] Button copyCodeButton;
        [SerializeField] Button hostButton;
        [SerializeField] Button joinButton;
        [SerializeField] Button startGameButton;
        [SerializeField] string gameSceneName = "Game";

        bool _busy;
        bool _bound;

        public void Bind(
            TMP_InputField joinInput,
            TMP_Text status,
            TMP_Text codeDisplay,
            Button copyCode,
            Button host,
            Button join,
            Button start,
            string sceneName)
        {
            joinCodeInput = joinInput;
            statusText = status;
            joinCodeDisplay = codeDisplay;
            copyCodeButton = copyCode;
            hostButton = host;
            joinButton = join;
            startGameButton = start;
            gameSceneName = sceneName;
            Wire();
        }

        void Awake()
        {
            Wire();
        }

        void Wire()
        {
            if (_bound || hostButton == null)
                return;
            _bound = true;
            hostButton.onClick.AddListener(() => Run(HostAsync()));
            joinButton.onClick.AddListener(() => Run(JoinAsync()));
            startGameButton.onClick.AddListener(StartGame);
            startGameButton.interactable = false;
            if (copyCodeButton != null)
                copyCodeButton.onClick.AddListener(CopyJoinCode);
            SetStatus("Готово. Создай комнату или введи код.");
        }

        void CopyJoinCode()
        {
            string code = joinCodeDisplay != null ? joinCodeDisplay.text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(code) || code.Contains("----"))
            {
                SetStatus("Код комнаты ещё не создан.");
                return;
            }

            GUIUtility.systemCopyBuffer = code;
            SetStatus($"Код скопирован: {code}");
        }

        async void Run(Task task)
        {
            try
            {
                await task;
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка: {ex.Message}");
            }
        }

        void OnEnable()
        {
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        }

        void OnDisable()
        {
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }

        void OnClientConnected(ulong clientId)
        {
            RefreshStartButton();
            if (NetworkManager.Singleton.IsHost)
                SetStatus($"Игроков: {NetworkManager.Singleton.ConnectedClientsIds.Count}/2");
        }

        void RefreshStartButton()
        {
            bool canStart = NetworkManager.Singleton != null
                            && NetworkManager.Singleton.IsHost
                            && NetworkManager.Singleton.ConnectedClientsIds.Count >= 2;
            startGameButton.interactable = canStart;
        }

        async Task HostAsync()
        {
            if (_busy)
                return;
            _busy = true;
            hostButton.interactable = false;
            joinButton.interactable = false;
            try
            {
                SetStatus("Создаю Relay allocation...");
                string code = await RelayBootstrap.Instance.StartHostAsync(1);
                joinCodeDisplay.text = code;
                SetStatus($"Код комнаты: {code}. Кликни по коду, чтобы скопировать.");
                RefreshStartButton();
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка host: {ex.Message}");
                hostButton.interactable = true;
                joinButton.interactable = true;
                throw;
            }
            finally
            {
                _busy = false;
            }
        }

        async Task JoinAsync()
        {
            if (_busy)
                return;
            string code = joinCodeInput != null ? joinCodeInput.text.Trim().ToUpperInvariant() : string.Empty;
            if (string.IsNullOrEmpty(code))
            {
                SetStatus("Введи join code.");
                return;
            }

            _busy = true;
            hostButton.interactable = false;
            joinButton.interactable = false;
            try
            {
                SetStatus($"Подключаюсь к {code}...");
                await RelayBootstrap.Instance.StartClientAsync(code);
                joinCodeDisplay.text = code;
                SetStatus("Подключено. Ждём старта от хоста.");
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка join: {ex.Message}");
                hostButton.interactable = true;
                joinButton.interactable = true;
                throw;
            }
            finally
            {
                _busy = false;
            }
        }

        void StartGame()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost)
                return;
            if (NetworkManager.Singleton.ConnectedClientsIds.Count < 2)
                return;

            NetworkManager.Singleton.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
        }

        void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
            Debug.Log($"[Lobby] {message}");
        }
    }
}
