using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class WaveManager : NetworkBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Serializable]
    public class EnemySpawnEntry
    {
        public NetworkPrefabRef prefab;
        public int count = 5;
        public float healthMultiplier = 1f;
        public float speedMultiplier = 1f;
        public float damageMultiplier = 1f;
    }

    [Serializable]
    public class WaveDefinition
    {
        public string name = "Wave";
        public EnemySpawnEntry[] enemies;
        public float spawnInterval = 1f;
        public int maxAlive = 6;
        public float intermission = 5f;
        [Range(0f, 1f)] public float healPercent = 0.2f;
    }

    [Header("Waves")]
    public WaveDefinition[] waves;

    [Header("Spawn Area")]
    public Vector3 arenaCenter = Vector3.zero;
    public Vector3[] spawnOffsets = new Vector3[]
    {
        new Vector3(0f, 0f, 45f),
        new Vector3(0f, 0f, -45f),
        new Vector3(45f, 0f, 0f),
        new Vector3(-45f, 0f, 0f),
    };
    public float spawnJitter = 5f;
    public LayerMask groundLayer = ~0;
    public float spawnHeight = 0.1f;

    [Header("Timing")]
    public float firstWaveDelay = 6f;
    public float soloStartDelay = 25f;

    [Header("Networked State")]
    [Networked] public int CurrentWave { get; set; }
    [Networked] public int EnemiesAlive { get; set; }
    [Networked] public int EnemiesRemaining { get; set; }
    [Networked] public int AlivePlayers { get; set; }
    [Networked] public float Countdown { get; set; }
    [Networked] public float ArenaProgress { get; set; }
    [Networked] public NetworkBool GameOver { get; set; }
    [Networked] public NetworkBool Victory { get; set; }
    [Networked] private int phaseRaw { get; set; }
    [Networked] private TickTimer waveTimer { get; set; }
    [Networked] private TickTimer spawnTimer { get; set; }

    public WavePhase Phase => (WavePhase)phaseRaw;
    public int TotalWaves => waves != null ? waves.Length : 0;

    private readonly List<NetworkObject> aliveEnemies = new List<NetworkObject>();
    private readonly List<EnemySpawnEntry> spawnQueue = new List<EnemySpawnEntry>();

    private int spawnIndex;
    private float roleWaitTimer;
    private float aliveRefreshTimer;
    private bool waveActive;

    public override void Spawned()
    {
        Instance = this;

        if (!Object.HasStateAuthority)
            return;

        phaseRaw = (int)WavePhase.WaitingForPlayers;
        CurrentWave = 0;
        EnemiesAlive = 0;
        EnemiesRemaining = 0;
        AlivePlayers = 0;
        Countdown = 0f;
        ArenaProgress = 0f;
        GameOver = false;
        Victory = false;
        waveActive = false;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Instance == this)
            Instance = null;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        aliveRefreshTimer -= Runner.DeltaTime;
        if (aliveRefreshTimer <= 0f)
        {
            aliveRefreshTimer = 0.25f;
            RefreshAlivePlayers();
        }

        if (GameOver || Victory)
            return;

        switch (Phase)
        {
            case WavePhase.WaitingForPlayers:
                TickWaiting();
                break;
            case WavePhase.Countdown:
                TickCountdown();
                break;
            case WavePhase.Spawning:
            case WavePhase.Fighting:
                TickWave();
                break;
            case WavePhase.Intermission:
                TickIntermission();
                break;
        }
    }

    private void RefreshAlivePlayers()
    {
        int total = 0;
        int alive = 0;

        foreach (PlayerHealth player in PlayerHealth.All)
        {
            if (player == null || player.Object == null || !player.Object.IsValid)
                continue;

            total++;
            if (!player.IsDead)
                alive++;
        }

        AlivePlayers = alive;

        if (phaseRaw != (int)WavePhase.WaitingForPlayers && total > 0 && alive == 0)
        {
            GameOver = true;
            phaseRaw = (int)WavePhase.GameOver;
            Countdown = 0f;
        }
    }

    private void TickWaiting()
    {
        if (TotalWaves == 0)
            return;

        if (AlivePlayers <= 0)
        {
            roleWaitTimer = 0f;
            return;
        }

        int playerCount = 0;

        foreach (PlayerHealth player in PlayerHealth.All)
        {
            if (player == null || player.Object == null || !player.Object.IsValid)
                continue;

            playerCount++;
        }

        bool allReady = playerCount >= 2 || (playerCount == 1 && roleWaitTimer >= soloStartDelay);

        if (!allReady)
            roleWaitTimer += Runner.DeltaTime;

        if (allReady)
        {
            phaseRaw = (int)WavePhase.Countdown;
            waveTimer = TickTimer.CreateFromSeconds(Runner, firstWaveDelay);
        }
    }

    private void TickCountdown()
    {
        Countdown = waveTimer.RemainingTime(Runner) ?? 0f;

        if (!waveTimer.Expired(Runner))
            return;

        StartWave(CurrentWave + 1);
    }

    private void StartWave(int index)
    {
        if (waves == null || index < 1 || index > waves.Length)
            return;

        CurrentWave = index;
        WaveDefinition wave = waves[index - 1];

        spawnQueue.Clear();

        if (wave.enemies != null)
        {
            foreach (EnemySpawnEntry entry in wave.enemies)
            {
                if (entry == null || !entry.prefab.IsValid)
                    continue;

                for (int i = 0; i < Mathf.Max(0, entry.count); i++)
                    spawnQueue.Add(entry);
            }
        }

        spawnIndex = 0;
        waveActive = true;
        EnemiesAlive = 0;
        EnemiesRemaining = spawnQueue.Count;
        aliveEnemies.Clear();

        phaseRaw = (int)WavePhase.Spawning;
        spawnTimer = TickTimer.CreateFromSeconds(Runner, 0.4f);
        Countdown = 0f;

        if (index > 1)
        {
            float heal = wave.healPercent > 0f ? wave.healPercent : 0.2f;

            foreach (PlayerHealth player in PlayerHealth.All)
            {
                if (player == null || player.Object == null || !player.Object.IsValid || player.IsDead)
                    continue;

                player.Heal(player.MaxHealth * heal);
            }
        }
    }

    private void TickWave()
    {
        if (waves == null || CurrentWave < 1 || CurrentWave > waves.Length)
            return;

        aliveEnemies.RemoveAll(enemy => enemy == null || !enemy.IsValid);

        WaveDefinition wave = waves[CurrentWave - 1];

        if (spawnIndex < spawnQueue.Count && aliveEnemies.Count < Mathf.Max(1, wave.maxAlive))
        {
            if (spawnTimer.ExpiredOrNotRunning(Runner))
            {
                SpawnOne(spawnQueue[spawnIndex]);
                spawnIndex++;
                spawnTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.15f, wave.spawnInterval));
            }
        }

        EnemiesAlive = aliveEnemies.Count;
        EnemiesRemaining = Mathf.Max(0, (spawnQueue.Count - spawnIndex) + aliveEnemies.Count);

        if (spawnIndex >= spawnQueue.Count && aliveEnemies.Count == 0)
            CompleteWave();
    }

    private void SpawnOne(EnemySpawnEntry entry)
    {
        if (entry == null || !entry.prefab.IsValid)
            return;

        Vector3 offset = Vector3.zero;

        if (spawnOffsets != null && spawnOffsets.Length > 0)
            offset = spawnOffsets[UnityEngine.Random.Range(0, spawnOffsets.Length)];

        Vector3 position = arenaCenter + offset;
        position.x += UnityEngine.Random.Range(-spawnJitter, spawnJitter);
        position.z += UnityEngine.Random.Range(-spawnJitter, spawnJitter);
        Vector3 rayStart = position + Vector3.up * 10f;

        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 30f, groundLayer, QueryTriggerInteraction.Ignore))
            position.y = hit.point.y + spawnHeight;
        else
            position = arenaCenter + Vector3.up * spawnHeight;

        Vector3 lookDirection = arenaCenter - position;
        lookDirection.y = 0f;
        if (lookDirection.sqrMagnitude < 0.001f)
            lookDirection = Vector3.forward;

        NetworkObject enemy = Runner.Spawn(entry.prefab, position, Quaternion.LookRotation(lookDirection.normalized, Vector3.up));

        if (enemy == null)
            return;

        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
            health.Initialize(entry.healthMultiplier);

        EnemyAI ai = enemy.GetComponent<EnemyAI>();
        if (ai != null)
            ai.Initialize(entry.speedMultiplier, entry.damageMultiplier);

        aliveEnemies.Add(enemy);
    }

    public void NotifyEnemyKilled(NetworkObject enemy)
    {
        if (!Object.HasStateAuthority || enemy == null || GameOver || Victory)
            return;

        aliveEnemies.Remove(enemy);
        EnemiesAlive = aliveEnemies.Count;

        if (spawnIndex >= spawnQueue.Count && aliveEnemies.Count == 0)
            CompleteWave();
    }

    private void CompleteWave()
    {
        if (!waveActive)
            return;

        waveActive = false;
        aliveEnemies.Clear();
        EnemiesAlive = 0;
        EnemiesRemaining = 0;

        ArenaProgress = TotalWaves == 0 ? 0f : Mathf.Clamp01((float)CurrentWave / TotalWaves);

        if (CurrentWave >= TotalWaves)
        {
            Victory = true;
            phaseRaw = (int)WavePhase.Victory;
            Countdown = 0f;
            return;
        }

        phaseRaw = (int)WavePhase.Intermission;
        WaveDefinition wave = waves[CurrentWave - 1];
        waveTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(1f, wave.intermission));
    }

    private void TickIntermission()
    {
        Countdown = waveTimer.RemainingTime(Runner) ?? 0f;

        if (waveTimer.Expired(Runner))
            StartWave(CurrentWave + 1);
    }
}
