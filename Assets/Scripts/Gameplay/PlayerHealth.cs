using System.Collections.Generic;
using Fusion;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour, IDamageable
{
    public static PlayerHealth Local { get; private set; }
    public static readonly List<PlayerHealth> All = new List<PlayerHealth>();

    [Header("Health")]
    public float maxHealth = 100f;

    [Networked] public float Health { get; set; }
    [Networked] public float MaxHealth { get; set; }
    [Networked] public NetworkBool IsDead { get; set; }

    public float Health01 => MaxHealth <= 0.01f ? 0f : Mathf.Clamp01(Health / MaxHealth);

    private PlayerController controller;
    private bool localDeathHandled;

    public override void Spawned()
    {
        controller = GetComponent<PlayerController>();

        if (!All.Contains(this))
            All.Add(this);

        if (Object.HasInputAuthority)
            Local = this;

        if (Object.HasStateAuthority)
        {
            MaxHealth = maxHealth;
            Health = maxHealth;
            IsDead = false;
        }

        localDeathHandled = false;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        All.Remove(this);

        if (Local == this)
            Local = null;
    }

    public override void Render()
    {
        if (!Object.HasInputAuthority)
            return;

        if (IsDead && !localDeathHandled)
        {
            localDeathHandled = true;
            HandleLocalDeath();
        }
        else if (!IsDead)
        {
            localDeathHandled = false;
        }
    }

    public void TakeDamage(float amount)
    {
        if (!Object.HasStateAuthority || IsDead || amount <= 0f)
            return;

        Health = Mathf.Max(0f, Health - amount);

        if (Health <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        if (!Object.HasStateAuthority || IsDead || amount <= 0f)
            return;

        Health = Mathf.Min(MaxHealth, Health + amount);
    }

    private void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        Health = 0f;
        Rpc_OnDied();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void Rpc_OnDied()
    {
    }

    private void HandleLocalDeath()
    {
        if (controller != null)
        {
            controller.SetSpectatorMode(true);

            if (SpectatorCamera.Instance != null && controller.playerCamera != null)
            {
                SpectatorCamera.Instance.Activate(
                    controller.playerCamera.transform.position,
                    controller.playerCamera.transform.rotation);
            }
        }
    }
}
