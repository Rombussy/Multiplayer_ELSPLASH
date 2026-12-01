using System.Collections.Generic;
using Fusion;
using UnityEngine;

public enum VFXType
{
    MuzzleFlash,
    EnvironmentHit,
    EnemyHit,
    EnemyDeath
}

public class VFXManager : NetworkBehaviour
{
    public static VFXManager Instance { get; private set; }

    [System.Serializable]
    public struct Entry
    {
        public VFXType type;
        public PooledVFX prefab;
        public int prewarm;

        [Header("Audio")]
        public AudioClip[] clips;                 // random pick = variety
        [Range(0f, 1f)] public float volume;
        public Vector2 pitchRange;                // e.g. (0.95, 1.05)

        /*
            On each VFX prefab:
            Add an AudioSource with Play On Awake off.
            Set Spatial Blend to 1 (3D).
            Set Max Distance to something sensible(30 to 50) so far-off hits aren't heard across the map. 
        */


    }

    [SerializeField] private Entry[] entries;

    private readonly Dictionary<VFXType, Queue<PooledVFX>> pools = new();
    private readonly Dictionary<VFXType, PooledVFX> prefabs = new();
    private readonly Dictionary<VFXType, Entry> entryLookup = new();

    public override void Spawned()
    {
        Instance = this;

        foreach (var e in entries)
        {
            prefabs[e.type] = e.prefab;
            entryLookup[e.type] = e;
            pools[e.type] = new Queue<PooledVFX>();

            for (int i = 0; i < e.prewarm; i++)
                pools[e.type].Enqueue(CreateNew(e.type));
        }
    }

    // Call this from gameplay code
    public void Play(VFXType type, Vector3 pos, Quaternion rot)
    {
        RPC_Play(type, pos, rot);
    }

    [Rpc(RpcSources.All, RpcTargets.All)]
    private void RPC_Play(VFXType type, Vector3 pos, Quaternion rot)
    {
        PlayLocal(type, pos, rot);
    }

    private void PlayLocal(VFXType type, Vector3 pos, Quaternion rot)
    {
        if (!pools.TryGetValue(type, out var pool)) return;

        Entry entry = entryLookup[type];

        AudioClip clip = null;
        if (entry.clips != null && entry.clips.Length > 0)
            clip = entry.clips[Random.Range(0, entry.clips.Length)];

        float pitch = entry.pitchRange == Vector2.zero ? 1f : Random.Range(entry.pitchRange.x, entry.pitchRange.y);

        PooledVFX fx = pool.Count > 0 ? pool.Dequeue() : CreateNew(type);
        fx.transform.SetPositionAndRotation(pos, rot);
        fx.gameObject.SetActive(true);
        fx.Play(clip, entry.volume, pitch);
    }

    private PooledVFX CreateNew(VFXType type)
    {
        PooledVFX fx = Instantiate(prefabs[type], transform);
        fx.Init(() => ReturnToPool(type, fx));
        fx.gameObject.SetActive(false);
        return fx;
    }

    private void ReturnToPool(VFXType type, PooledVFX fx)
    {
        fx.gameObject.SetActive(false);
        pools[type].Enqueue(fx);
    }
}


