using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameplayBootstrap : MonoBehaviour, INetworkRunnerCallbacks
{
    public static GameplayBootstrap Instance { get; private set; }

    [Header("Networked Prefabs")]
    public NetworkPrefabRef[] playerPrefabs;
    public NetworkPrefabRef gameManagerPrefab;

    [Header("Player Spawn Points")]
    public Transform[] playerSpawnPoints;

    [Header("Standalone Testing")]
    public bool autoStartIfNoRunner = true;
    public string standaloneSessionName = "ELSPLASH_Test";
    public int maxPlayers = 2;

    private NetworkRunner runner;
    private readonly Dictionary<PlayerRef, NetworkObject> spawnedPlayers = new Dictionary<PlayerRef, NetworkObject>();

    private bool gameManagerSpawned;
    private bool sceneReady;
    private bool shuttingDown;

    private void Awake()
    {
        Instance = this;
    }

    private async void Start()
    {
        runner = FindAnyObjectByType<NetworkRunner>();

        if (runner != null && runner.IsRunning)
        {
            runner.AddCallbacks(this);
            sceneReady = true;

            if (runner.IsServer)
                SpawnServerObjects();

            return;
        }

        if (!autoStartIfNoRunner)
            return;

        GameObject runnerObject = new GameObject("GameplayRunner");
        DontDestroyOnLoad(runnerObject);
        runner = runnerObject.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;
        runner.AddCallbacks(this);

        StartGameResult result = await runner.StartGame(new StartGameArgs
        {
            GameMode = GameMode.AutoHostOrClient,
            SessionName = standaloneSessionName,
            PlayerCount = maxPlayers,
            SceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>()
        });

        if (!result.Ok)
        {
            Debug.LogError("[Gameplay] Failed to start standalone session: " + result.ShutdownReason);
            return;
        }

        sceneReady = true;

        if (runner.IsServer)
            SpawnServerObjects();
    }

    private void SpawnServerObjects()
    {
        if (!runner.IsServer)
            return;

        if (!gameManagerSpawned && gameManagerPrefab.IsValid)
        {
            runner.Spawn(gameManagerPrefab, Vector3.zero, Quaternion.identity);
            gameManagerSpawned = true;
        }

        foreach (PlayerRef player in runner.ActivePlayers)
            SpawnPlayer(player);
    }

    private void SpawnPlayer(PlayerRef player)
    {
        if (!runner.IsServer || !sceneReady)
            return;

        if (spawnedPlayers.ContainsKey(player))
            return;

        if (playerPrefabs == null || playerPrefabs.Length == 0)
            return;

        int index = spawnedPlayers.Count;
        Vector3 position = transform.position;
        Quaternion rotation = transform.rotation;

        if (playerSpawnPoints != null && playerSpawnPoints.Length > 0)
        {
            Transform spawnPoint = playerSpawnPoints[index % playerSpawnPoints.Length];

            if (spawnPoint != null)
            {
                position = spawnPoint.position;
                rotation = spawnPoint.rotation;
            }
        }
        else
        {
            Debug.LogWarning("[Gameplay] No player spawn points are assigned on GameplayBootstrap.");
        }

        GameRole role = player == runner.LocalPlayer ? RoleSelection.Host : RoleSelection.Client;
        int prefabIndex = role == GameRole.Rifle ? 0 : 1;
        if (prefabIndex >= playerPrefabs.Length)
            prefabIndex = 0;

        NetworkPrefabRef prefab = playerPrefabs[prefabIndex];
        if (!prefab.IsValid)
            return;

        NetworkObject playerObject = runner.Spawn(prefab, position, rotation, player);

        if (playerObject != null)
            spawnedPlayers[player] = playerObject;
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner.IsServer)
            SpawnPlayer(player);
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (spawnedPlayers.TryGetValue(player, out NetworkObject playerObject))
        {
            spawnedPlayers.Remove(player);

            if (playerObject != null && runner.IsServer)
                runner.Despawn(playerObject);
        }
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        NetworkInputData data = new NetworkInputData();

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            data.move = new Vector2(x, y);
        }

        PlayerController localController = PlayerController.FindForRunnerLocalPlayer(runner);
        if (localController != null)
        {
            data.yaw = localController.CurrentYaw;
            data.pitch = localController.CurrentPitch;
        }

        if (Mouse.current != null)
            data.fire = Mouse.current.leftButton.isPressed;

        if (Keyboard.current != null)
            data.reload = Keyboard.current.rKey.isPressed;

        input.Set(data);
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        spawnedPlayers.Clear();
        gameManagerSpawned = false;

        if (shuttingDown)
            return;

        shuttingDown = true;

        if (SceneManager.GetActiveScene().name == GameplayLauncher.GameplaySceneName)
            SceneManager.LoadScene(GameplayLauncher.MenuSceneName);
    }

    public void ReturnToMenu()
    {
        shuttingDown = true;

        if (runner != null)
            runner.Shutdown(destroyGameObject: true);

        SceneManager.LoadScene(GameplayLauncher.MenuSceneName);
        // SceneManager.LoadScene("MainMenu");

    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (runner != null)
            runner.RemoveCallbacks(this);
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        sceneReady = true;

        if (runner.IsServer)
            SpawnServerObjects();
    }


    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}
