using Fusion;
using UnityEngine;

public class EnemyHealth : NetworkBehaviour, IDamageable
{
    [Header("Health")]
    public float maxHealth = 30f;
    public float despawnDelay = 0.8f;

    [Header("References")]
    public EnemyAI ai;

    [Header("Hit Flash")]
    public Color flashColor = Color.red;
    public float flashDuration = 0.12f;

    [Networked] public float Health { get; set; }
    [Networked] public float MaxHealth { get; set; }
    [Networked] public NetworkBool IsDead { get; set; }
    [Networked] private TickTimer DespawnTimer { get; set; }

    private bool deathVisualPlayed;
    private Renderer[] flashRenderers;
    private MaterialPropertyBlock flashBlock;
    private bool flashing;
    private float flashUntil;

    public override void Spawned()
    {
        if (ai == null)
            ai = GetComponent<EnemyAI>();

        if (Object.HasStateAuthority)
        {
            MaxHealth = maxHealth;
            Health = maxHealth;
            IsDead = false;
        }

        deathVisualPlayed = false;
        flashing = false;
        flashUntil = 0f;
        flashRenderers = GetComponentsInChildren<Renderer>(true);
        flashBlock = new MaterialPropertyBlock();
    }

    public void Initialize(float healthMultiplier)
    {
        if (!Object.HasStateAuthority)
            return;

        MaxHealth = maxHealth * Mathf.Max(0.1f, healthMultiplier);
        Health = MaxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (!Object.HasStateAuthority || IsDead || amount <= 0f)
            return;

        Health = Mathf.Max(0f, Health - amount);
        Rpc_PlayFlash();

        if (Health <= 0f)
            Die();
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        Health = 0f;
        DespawnTimer = TickTimer.CreateFromSeconds(Runner, despawnDelay);

        Rpc_PlayDeath();

        // Death VFX: offset up so it spawns at the body center, not the feet
        VFXManager.Instance?.Play(VFXType.EnemyDeath, transform.position + Vector3.up, Quaternion.identity);

        if (WaveManager.Instance != null)
            WaveManager.Instance.NotifyEnemyKilled(Object);
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority || !IsDead)
            return;

        if (DespawnTimer.Expired(Runner))
            Runner.Despawn(Object);
    }

    public override void Render()
    {
        if (IsDead && !deathVisualPlayed)
        {
            deathVisualPlayed = true;
            if (ai != null)
                ai.PlayDeath();
        }

        bool flash = !IsDead && Time.time < flashUntil;

        if (flash == flashing || flashRenderers == null)
            return;

        flashing = flash;

        foreach (Renderer renderer in flashRenderers)
        {
            if (renderer == null)
                continue;

            if (!flash)
            {
                renderer.SetPropertyBlock(null);
                continue;
            }

            renderer.GetPropertyBlock(flashBlock);
            flashBlock.SetColor("_BaseColor", flashColor);
            flashBlock.SetColor("_Color", flashColor);
            renderer.SetPropertyBlock(flashBlock);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void Rpc_PlayFlash()
    {
        flashUntil = Time.time + Mathf.Max(0.01f, flashDuration);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void Rpc_PlayDeath()
    {
        if (ai != null)
            ai.PlayDeath();
    }
}
