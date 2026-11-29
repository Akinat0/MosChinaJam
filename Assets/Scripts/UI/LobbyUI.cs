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
        [SerializeField] Button hotseatButton;
        [SerializeField] Button localHostButton;
        [SerializeField] Button localJoinButton;
        [SerializeField] Button latency0Button;
        [SerializeField] Button latency100Button;
        [SerializeField] Button latency250Button;
        [SerializeField] TMP_Text latencyLabel;
        [SerializeField] string gameSceneName = "Game";

        bool _busy;
        bool _bound;
        bool _hotseatSession;
        int _latencyMs;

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
            if (hotseatButton != null)
                hotseatButton.onClick.AddListener(StartHotseat);
            if (localHostButton != null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                localHostButton.onClick.AddListener(StartLocalHost);
                localHostButton.gameObject.SetActive(true);
#else
                localHostButton.gameObject.SetActive(false);
#endif
            }

            if (localJoinButton != null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                localJoinButton.onClick.AddListener(StartLocalJoin);
                localJoinButton.gameObject.SetActive(true);
#else
                localJoinButton.gameObject.SetActive(false);
#endif
            }

            WireLatencyButtons();
            SetStatus("Готово. Создай комнату, hotseat или введи код.");
            RefreshLatencyLabel();
        }

        void WireLatencyButtons()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (latency0Button != null)
                latency0Button.onClick.AddListener(() => SetLatency(0));
            if (latency100Button != null)
                latency100Button.onClick.AddListener(() => SetLatency(100));
            if (latency250Button != null)
                latency250Button.onClick.AddListener(() => SetLatency(250));
#else
            if (latency0Button != null)
                latency0Button.gameObject.SetActive(false);
            if (latency100Button != null)
                latency100Button.gameObject.SetActive(false);
            if (latency250Button != null)
                latency250Button.gameObject.SetActive(false);
            if (latencyLabel != null)
                latencyLabel.gameObject.SetActive(false);
#endif
        }

        void SetLatency(int ms)
        {
            _latencyMs = ms;
            if (RelayBootstrap.Instance != null)
                RelayBootstrap.Instance.SimulatedLatencyMs = ms;
            RefreshLatencyLabel();
        }

        void RefreshLatencyLabel()
        {
            if (latencyLabel != null)
                latencyLabel.text = $"Ping sim: {_latencyMs} ms";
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
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost)
                SetStatus($"Игроков: {NetworkManager.Singleton.ConnectedClientsIds.Count}/2");
        }

        void RefreshStartButton()
        {
            if (startGameButton == null || NetworkManager.Singleton == null)
                return;

            bool isHost = NetworkManager.Singleton.IsHost;
            int count = NetworkManager.Singleton.ConnectedClientsIds.Count;
            bool canStart = isHost && (_hotseatSession ? count >= 1 : count >= 2);
            startGameButton.interactable = canStart;
        }

        async Task HostAsync()
        {
            if (_busy)
                return;
            _busy = true;
            _hotseatSession = false;
            HotseatRuntime.Clear();
            SetButtonsInteractable(false);
            try
            {
                ApplyLatencyToBootstrap();
                SetStatus("Создаю Relay allocation...");
                string code = await RelayBootstrap.Instance.StartHostAsync(1);
                joinCodeDisplay.text = code;
                SetStatus($"Код комнаты: {code}. Кликни по коду, чтобы скопировать.");
                RefreshStartButton();
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка host: {ex.Message}");
                SetButtonsInteractable(true);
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
            _hotseatSession = false;
            HotseatRuntime.Clear();
            SetButtonsInteractable(false);
            try
            {
                ApplyLatencyToBootstrap();
                SetStatus($"Подключаюсь к {code}...");
                await RelayBootstrap.Instance.StartClientAsync(code);
                joinCodeDisplay.text = code;
                SetStatus("Подключено. Ждём старта от хоста.");
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка join: {ex.Message}");
                SetButtonsInteractable(true);
                throw;
            }
            finally
            {
                _busy = false;
            }
        }

        void StartHotseat()
        {
            if (_busy)
                return;
            _busy = true;
            try
            {
                ApplyLatencyToBootstrap();
                SetButtonsInteractable(false);
                RelayBootstrap.Instance.StartHotseatHost();
                _hotseatSession = true;
                joinCodeDisplay.text = "HOTSEAT";
                SetStatus("Hotseat готов. Нажми «Старт игры».");
                RefreshStartButton();
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка hotseat: {ex.Message}");
                SetButtonsInteractable(true);
                HotseatRuntime.Clear();
                _hotseatSession = false;
            }
            finally
            {
                _busy = false;
            }
        }

        void StartLocalHost()
        {
            if (_busy)
                return;
            _busy = true;
            try
            {
                HotseatRuntime.Clear();
                _hotseatSession = false;
                ApplyLatencyToBootstrap();
                SetButtonsInteractable(false);
                RelayBootstrap.Instance.StartLocalHost();
                joinCodeDisplay.text = "LOCAL";
                SetStatus("Local host 127.0.0.1:7777. Ждём второго клиента.");
                RefreshStartButton();
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка local host: {ex.Message}");
                SetButtonsInteractable(true);
            }
            finally
            {
                _busy = false;
            }
        }

        void StartLocalJoin()
        {
            if (_busy)
                return;
            _busy = true;
            try
            {
                HotseatRuntime.Clear();
                _hotseatSession = false;
                ApplyLatencyToBootstrap();
                SetButtonsInteractable(false);
                RelayBootstrap.Instance.StartLocalClient();
                joinCodeDisplay.text = "LOCAL";
                SetStatus("Local client подключён. Ждём старта от хоста.");
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка local join: {ex.Message}");
                SetButtonsInteractable(true);
            }
            finally
            {
                _busy = false;
            }
        }

        void ApplyLatencyToBootstrap()
        {
            if (RelayBootstrap.Instance != null)
                RelayBootstrap.Instance.SimulatedLatencyMs = _latencyMs;
        }

        void SetButtonsInteractable(bool value)
        {
            if (hostButton != null)
                hostButton.interactable = value;
            if (joinButton != null)
                joinButton.interactable = value;
            if (hotseatButton != null)
                hotseatButton.interactable = value;
            if (localHostButton != null)
                localHostButton.interactable = value;
            if (localJoinButton != null)
                localJoinButton.interactable = value;
        }

        void StartGame()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost)
                return;

            int needed = _hotseatSession || HotseatRuntime.Enabled ? 1 : 2;
            if (NetworkManager.Singleton.ConnectedClientsIds.Count < needed)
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
