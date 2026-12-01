using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SampleMenuController : MonoBehaviour, INetworkRunnerCallbacks
{
    public static string MenuSceneName => GameplayLauncher.MenuSceneName;
    public const string GameplaySceneName = "Gameplay";

    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject hostPanel;
    public GameObject joinPanel;
    public GameObject player2Panel;
    public GameObject settingsPanel;
    public GameObject creditsPanel;

    [Header("Main Buttons")]
    public Button hostButton;
    public Button joinButton;
    public Button settingsButton;
    public Button creditsButton;
    public Button exitButton;

    [Header("Host Panel")]
    public Button hostStartButton;
    public Button hostReadyButton;
    public Button hostBackButton;
    public Button hostRifleButton;
    public Button hostShotgunButton;
    public TMP_Text roomCodeText;

    [Header("Join Panel")]
    public TMP_InputField joinCodeInput;
    public Button joinEnterButton;
    public Button joinBackButton;

    [Header("Player 2 Panel")]
    public Button clientReadyButton;
    public Button clientRifleButton;
    public Button clientShotgunButton;

    [Header("Other Panels")]
    public Button settingsBackButton;
    public Button creditsBackButton;

    [Header("Status")]
    public TMP_Text statusText;

    [Header("Lobby Rules")]
    public int maxPlayers = 2;
    public bool requireReadyToStart = true;
    public bool allowSoloStart = true;

    private NetworkRunner networkRunner;
    private readonly List<SessionInfo> cachedSessions = new List<SessionInfo>();

    private string currentRoomCode;
    private bool isBusy;
    private bool gameplayStarting;
    private bool localReady;
    private bool remoteReady;
    private GameRole localRole = GameRole.Rifle;
    private GameRole remoteRole = GameRole.Shotgun;

    private static readonly ReliableKey ReadyKey = ReliableKey.FromInts(0x454C5350, 1, 0, 0);
    private static readonly ReliableKey ReadyStateKey = ReliableKey.FromInts(0x454C5350, 2, 0, 0);


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!GameplayLauncher.IsMenuScene(scene.name))
            return;

        if (FindAnyObjectByType<SampleMenuController>() != null)
            return;

        GameObject controllerObject = new GameObject("SampleMenuController");
        controllerObject.AddComponent<SampleMenuController>();
    }

    private void Awake()
    {
        ResolveReferences();
        BindButtons();
        RefreshReadyLabels();
        RefreshRoleButtons();
    }

    private void OnDestroy()
    {
        if (networkRunner != null)
            networkRunner.RemoveCallbacks(this);
    }


    public void AutoAssignReferences()
    {
        ResolveReferences();
        RefreshReadyLabels();
    }

    private void ResolveReferences()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Transform root = canvas.transform;

        if (mainPanel == null) mainPanel = FindGameObject(root, "Main");
        if (hostPanel == null) hostPanel = FindGameObject(root, "Host");
        if (joinPanel == null) joinPanel = FindGameObject(root, "Join");
        if (player2Panel == null) player2Panel = FindGameObject(root, "Player2");
        if (settingsPanel == null) settingsPanel = FindGameObject(root, "Settings");
        if (creditsPanel == null) creditsPanel = FindGameObject(root, "Credits");

        if (hostButton == null) hostButton = FindButton(root, "Main/HostBTN");
        if (joinButton == null) joinButton = FindButton(root, "Main/JoinBTN");
        if (settingsButton == null) settingsButton = FindButton(root, "Main/SettingsBTN");
        if (creditsButton == null) creditsButton = FindButton(root, "Main/CreditsBTN");
        if (exitButton == null) exitButton = FindButton(root, "Main/ExitBTN");

        if (hostStartButton == null) hostStartButton = FindButton(root, "Host/STARTBTN");
        if (hostReadyButton == null) hostReadyButton = FindButton(root, "Host/ReadyBTN");
        if (joinCodeInput == null) joinCodeInput = FindComponent<TMP_InputField>(root, "Join/InputField (TMP)");
        if (joinEnterButton == null) joinEnterButton = FindButton(root, "Join/EnterBTN");
        if (joinBackButton == null) joinBackButton = FindButton(root, "Join/BackBTN");

        if (clientReadyButton == null) clientReadyButton = FindButton(root, "Player2/ReadyBTN");
        if (settingsBackButton == null) settingsBackButton = FindButton(root, "Settings/BackBTN");
        if (creditsBackButton == null) creditsBackButton = FindButton(root, "Credits/BackBTN");

        if (roomCodeText == null)
        {
            Transform roomCode = root.Find("Host/RoomCode");
            if (roomCode != null)
                roomCodeText = roomCode.GetComponentInChildren<TMP_Text>(true);
        }

        if (statusText == null)
            statusText = FindStatusText(root);

        if (statusText == null)
            statusText = CreateStatusText(root);
    }

    private static GameObject FindGameObject(Transform root, string path)
    {
        Transform found = root.Find(path);
        return found != null ? found.gameObject : null;
    }

    private static T FindComponent<T>(Transform root, string path) where T : Component
    {
        Transform found = root.Find(path);
        return found != null ? found.GetComponent<T>() : null;
    }

    private static Button FindButton(Transform root, string path)
    {
        return FindComponent<Button>(root, path);
    }

    private static TMP_Text FindStatusText(Transform root)
    {
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text text in texts)
        {
            if (text.gameObject.name == "StatusText")
                return text;
        }

        return null;
    }

    public static TMP_Text CreateStatusText(Transform parent)
    {
        GameObject statusObject = new GameObject("StatusText", typeof(RectTransform));
        statusObject.transform.SetParent(parent, false);

        RectTransform rect = statusObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 28f);
        rect.sizeDelta = new Vector2(1000f, 48f);

        TextMeshProUGUI text = statusObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        text.fontSize = 24f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.86f, 0.35f, 1f);
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }


    private void BindButtons()
    {
        if (hostButton != null) hostButton.onClick.AddListener(HostGame);
        if (joinButton != null) joinButton.onClick.AddListener(OpenJoinPanel);
        if (joinEnterButton != null) joinEnterButton.onClick.AddListener(JoinGame);
        if (joinBackButton != null) joinBackButton.onClick.AddListener(ReturnToMainMenu);
        if (hostStartButton != null) hostStartButton.onClick.AddListener(StartGameplay);
        if (exitButton != null) exitButton.onClick.AddListener(ExitGame);

        if (hostReadyButton != null) hostReadyButton.onClick.AddListener(ToggleLocalReady);
        if (hostBackButton != null) hostBackButton.onClick.AddListener(ReturnToMainMenu);
        if (clientReadyButton != null) clientReadyButton.onClick.AddListener(ToggleLocalReady);

        if (hostRifleButton != null) hostRifleButton.onClick.AddListener(() => SetLocalRole(GameRole.Rifle));
        if (hostShotgunButton != null) hostShotgunButton.onClick.AddListener(() => SetLocalRole(GameRole.Shotgun));
        if (clientRifleButton != null) clientRifleButton.onClick.AddListener(() => SetLocalRole(GameRole.Rifle));
        if (clientShotgunButton != null) clientShotgunButton.onClick.AddListener(() => SetLocalRole(GameRole.Shotgun));
    }

    private void SetLocalRole(GameRole role)
    {
        localRole = role;
        RefreshRoleButtons();
    }

    private void RefreshRoleButtons()
    {
        Highlight(hostRifleButton, localRole == GameRole.Rifle);
        Highlight(hostShotgunButton, localRole == GameRole.Shotgun);
        Highlight(clientRifleButton, localRole == GameRole.Rifle);
        Highlight(clientShotgunButton, localRole == GameRole.Shotgun);
    }

    private static void Highlight(Button button, bool selected)
    {
        if (button == null)
            return;

        Graphic graphic = button.targetGraphic;
        if (graphic != null)
            graphic.color = selected ? new Color(0.35f, 0.8f, 0.45f) : Color.white;
    }


    public async void HostGame()
    {
        if (isBusy)
            return;

        isBusy = true;
        gameplayStarting = false;
        localReady = false;
        remoteReady = false;
        RefreshReadyLabels();
        SetStatus("CREATING ROOM...");

        try
        {
            currentRoomCode = GenerateRoomCode();
            NetworkRunner runner = EnsureRunner();

            StartGameResult result = await runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Host,
                SessionName = currentRoomCode,
                PlayerCount = Mathf.Max(1, maxPlayers),
                SceneManager = EnsureSceneManager(runner)
            });

            if (!result.Ok)
            {
                SetStatus("FAILED TO HOST: " + result.ShutdownReason, true);
                ShowPanel(mainPanel);
                ShutdownRunner();
                return;
            }

            SetRoomCode(currentRoomCode);
            ShowPanel(hostPanel);
            UpdateLobbyState();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            SetStatus("FAILED TO HOST: " + exception.Message, true);
            ShowPanel(mainPanel);
            ShutdownRunner();
        }
        finally
        {
            isBusy = false;
        }
    }

    public async void OpenJoinPanel()
    {
        if (isBusy)
            return;

        isBusy = true;
        cachedSessions.Clear();
        SetStatus("CONNECTING TO LOBBY...");

        try
        {
            NetworkRunner runner = EnsureRunner();
            StartGameResult result = await runner.JoinSessionLobby(SessionLobby.ClientServer);

            if (!result.Ok)
            {
                SetStatus("COULD NOT CONNECT TO THE LOBBY", true);
                ShowPanel(joinPanel);
            }
            else
            {
                SetStatus("ENTER THE 4 LETTER ROOM CODE");
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            SetStatus("COULD NOT CONNECT TO THE LOBBY", true);
            ShowPanel(joinPanel);
        }
        finally
        {
            isBusy = false;
        }
    }

    public async void JoinGame()
    {
        if (isBusy)
            return;

        string rawCode = joinCodeInput != null ? joinCodeInput.text : string.Empty;
        string code = new string(rawCode.ToUpperInvariant().Where(char.IsLetter).ToArray());

        if (string.IsNullOrEmpty(code))
        {
            SetStatus("PLEASE ENTER A ROOM CODE", true);
            ShowPanel(joinPanel);
            return;
        }

        isBusy = true;
        localReady = false;
        remoteReady = false;
        RefreshReadyLabels();
        SetStatus("JOINING " + code + "...");

        try
        {
            NetworkRunner runner = EnsureRunner();

            StartGameResult result = await runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Client,
                SessionName = code,
                SceneManager = EnsureSceneManager(runner)
            });

            if (!result.Ok)
            {
                SetStatus("FAILED TO JOIN: " + result.ShutdownReason, true);
                ShowPanel(joinPanel);
                return;
            }

            currentRoomCode = code;
            SetRoomCode(code);
            ShowPanel(player2Panel);
            UpdateLobbyState();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            SetStatus("FAILED TO JOIN: " + exception.Message, true);
            ShowPanel(joinPanel);
        }
        finally
        {
            isBusy = false;
        }
    }

    public void StartGameplay()
    {
        if (gameplayStarting)
            return;

        if (networkRunner == null || !networkRunner.IsRunning || !networkRunner.IsServer)
            return;

        if (!CanStart(networkRunner.ActivePlayers.Count()))
        {
            UpdateLobbyState();
            return;
        }

        gameplayStarting = true;
        RoleSelection.Host = localRole;
        RoleSelection.Client = remoteRole;
        SetStatus("STARTING...");

        if (!GameplayLauncher.LoadGameplay(networkRunner))
        {
            gameplayStarting = false;
            SetStatus("FAILED TO LOAD GAMEPLAY", true);
        }
    }

    public void ReturnToMainMenu()
    {
        gameplayStarting = false;
        isBusy = false;
        localReady = false;
        remoteReady = false;
        RefreshReadyLabels();
        ShowPanel(mainPanel);
        ShutdownRunner();
        SetStatus(string.Empty);
    }

    public void ExitGame()
    {
        ShutdownRunner();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }


    private void ToggleLocalReady()
    {
        localReady = !localReady;

        if (networkRunner != null && networkRunner.IsRunning)
        {
            if (networkRunner.IsServer)
                BroadcastReadyState();
            else
                networkRunner.SendReliableDataToServer(ReadyKey, new[] { (byte)(localReady ? 1 : 0), (byte)localRole });
        }

        RefreshReadyLabels();
        UpdateLobbyState();
    }

    private void BroadcastReadyState()
    {
        if (networkRunner == null || !networkRunner.IsRunning || !networkRunner.IsServer)
            return;

        byte[] payload =
        {
            (byte)(localReady ? 1 : 0),
            (byte)(remoteReady ? 1 : 0)
        };

        foreach (PlayerRef player in networkRunner.ActivePlayers)
        {
            if (player == networkRunner.LocalPlayer)
                continue;

            networkRunner.SendReliableDataToPlayer(player, ReadyStateKey, payload);
        }
    }

    private void RefreshReadyLabels()
    {
        int ready = (localReady ? 1 : 0) + (remoteReady ? 1 : 0);
        string label = "READY (" + ready + "/" + Mathf.Max(1, maxPlayers) + ")";

        SetButtonLabel(hostReadyButton, label);
        SetButtonLabel(clientReadyButton, label);
    }

    private static void SetButtonLabel(Button button, string label)
    {
        if (button == null)
            return;

        TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
            text.text = label;
    }


    private void Update()
    {
        if (networkRunner == null || !networkRunner.IsRunning || !networkRunner.IsServer)
            return;

        if (hostStartButton == null)
            return;

        bool canStart = CanStart(networkRunner.ActivePlayers.Count());
        if (hostStartButton.interactable != canStart)
            hostStartButton.interactable = canStart;
    }

    private bool CanStart(int connectedPlayers)
    {
        if (networkRunner == null || !networkRunner.IsRunning || !networkRunner.IsServer)
            return false;

        if (connectedPlayers >= 2)
            return !requireReadyToStart || (localReady && remoteReady);

        return allowSoloStart && (!requireReadyToStart || localReady);
    }

    private void UpdateLobbyState()
    {
        RefreshReadyLabels();

        if (networkRunner == null || !networkRunner.IsRunning)
        {
            if (hostStartButton != null) hostStartButton.interactable = false;
            return;
        }

        int connected = networkRunner.ActivePlayers.Count();

        if (networkRunner.IsServer)
        {
            if (connected < 2)
                SetStatus("WAITING FOR PLAYER 2...   ROOM " + currentRoomCode);
            else if (requireReadyToStart && !localReady)
                SetStatus("PRESS READY TO START");
            else if (requireReadyToStart && !remoteReady)
                SetStatus("WAITING FOR PLAYER 2 TO READY UP");
            else
                SetStatus("READY - PRESS START");

            if (hostStartButton != null)
                hostStartButton.interactable = CanStart(connected);
        }
        else
        {
            if (requireReadyToStart && !localReady)
                SetStatus("PRESS READY WHEN YOU ARE SET");
            else if (requireReadyToStart && !remoteReady)
                SetStatus("WAITING FOR HOST TO READY UP");
            else
                SetStatus("WAITING FOR HOST TO START");

            if (hostStartButton != null)
                hostStartButton.interactable = false;
        }
    }

    private void SetStatus(string message, bool error = false)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = error
                ? new Color(1f, 0.36f, 0.32f, 1f)
                : new Color(1f, 0.86f, 0.35f, 1f);
        }

        if (error)
            Debug.LogWarning("[SampleMenu] " + message);
    }

    private void SetRoomCode(string code)
    {
        if (roomCodeText != null)
            roomCodeText.text = string.IsNullOrEmpty(code) ? "ROOM: ----" : "ROOM: " + code;
    }

    private void ShowPanel(GameObject panel)
    {
        SetPanelActive(mainPanel, panel == mainPanel);
        SetPanelActive(hostPanel, panel == hostPanel);
        SetPanelActive(joinPanel, panel == joinPanel);
        SetPanelActive(player2Panel, panel == player2Panel);
        SetPanelActive(settingsPanel, panel == settingsPanel);
        SetPanelActive(creditsPanel, panel == creditsPanel);
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null && panel.activeSelf != active)
            panel.SetActive(active);
    }


    private NetworkRunner EnsureRunner()
    {
        if (networkRunner != null)
            return networkRunner;

        GameObject runnerObject = new GameObject("FusionNetworkRunner");
        DontDestroyOnLoad(runnerObject);

        networkRunner = runnerObject.AddComponent<NetworkRunner>();
        networkRunner.ProvideInput = true;
        networkRunner.AddCallbacks(this);
        return networkRunner;
    }

    private static NetworkSceneManagerDefault EnsureSceneManager(NetworkRunner runner)
    {
        NetworkSceneManagerDefault manager = runner.GetComponent<NetworkSceneManagerDefault>();
        if (manager == null)
            manager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>();

        return manager;
    }

    private void ShutdownRunner()
    {
        if (networkRunner == null)
            return;

        NetworkRunner oldRunner = networkRunner;
        networkRunner = null;

        oldRunner.RemoveCallbacks(this);

        if (oldRunner.IsRunning)
            oldRunner.Shutdown(destroyGameObject: true);
        else if (oldRunner.gameObject != null)
            Destroy(oldRunner.gameObject);
    }

    private static string GenerateRoomCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        char[] code = new char[4];

        for (int i = 0; i < code.Length; i++)
            code[i] = chars[UnityEngine.Random.Range(0, chars.Length)];

        return new string(code);
    }


    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        cachedSessions.Clear();
        if (sessionList != null)
            cachedSessions.AddRange(sessionList);
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner != networkRunner)
            return;

        if (runner.IsServer && player != runner.LocalPlayer)
        {
            remoteReady = false;
            BroadcastReadyState();
        }

        UpdateLobbyState();
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (runner != networkRunner)
            return;

        if (runner.IsServer && player != runner.LocalPlayer)
        {
            remoteReady = false;
            BroadcastReadyState();
        }

        UpdateLobbyState();
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        if (networkRunner == runner)
            networkRunner = null;

        localReady = false;
        remoteReady = false;
        gameplayStarting = false;
        RefreshReadyLabels();

        if (mainPanel != null)
        {
            ShowPanel(mainPanel);
            SetStatus(string.Empty);
        }
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
    {
        if (key.Equals(ReadyKey))
        {
            if (runner == null || !runner.IsServer)
                return;

            remoteReady = data.Length > 0 && data[0] != 0;
            if (data.Length > 1 && data[1] < 2)
                remoteRole = (GameRole)data[1];

            BroadcastReadyState();
            UpdateLobbyState();
            return;
        }

        if (key.Equals(ReadyStateKey))
        {
            if (runner == null || runner.IsServer)
                return;

            if (data.Length > 0)
                remoteReady = data[0] != 0;

            UpdateLobbyState();
        }
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}
