using Fusion;
using UnityEngine;

public class EnemyAI : NetworkBehaviour
{
    [Header("References")]
    public Animator animator;
    public CharacterController controller;

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float turnSpeed = 8f;
    public float gravity = -20f;
    public bool isFlying = false;
    public float flyHeight = 3f;

    [Header("Combat")]
    public float attackRange = 2.2f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.2f;

    [Header("Animator Triggers")]
    public string attackTrigger = "Attack";
    public string deathTrigger = "Death";
    public string moveParameter = "Move";

    [Networked] private TickTimer AttackCooldown { get; set; }
    [Networked] private NetworkBool IsMoving { get; set; }

    private EnemyHealth health;
    private PlayerHealth target;
    private bool deathPlayed;
    private bool hasMoveParameter;
    private bool hasAttackParameter;
    private bool hasDeathParameter;

    public override void Spawned()
    {
        health = GetComponent<EnemyHealth>();

        if (controller == null)
            controller = GetComponent<CharacterController>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            animator.applyRootMotion = false;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.name == moveParameter)
                    hasMoveParameter = true;
                if (parameter.name == attackTrigger)
                    hasAttackParameter = true;
                if (parameter.name == deathTrigger)
                    hasDeathParameter = true;
            }
        }

        if (!Object.HasStateAuthority && controller != null)
            controller.enabled = false;

        deathPlayed = false;
    }

    public void Initialize(float speedMultiplier, float damageMultiplier)
    {
        if (!Object.HasStateAuthority)
            return;

        moveSpeed *= Mathf.Max(0.1f, speedMultiplier);
        attackDamage *= Mathf.Max(0.1f, damageMultiplier);
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        if (health == null)
            health = GetComponent<EnemyHealth>();

        if (health != null && health.IsDead)
            return;

        target = FindNearestTarget();
        if (target == null)
        {
            IsMoving = false;
            return;
        }

        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance <= attackRange)
        {
            Face(toTarget);

            if (AttackCooldown.ExpiredOrNotRunning(Runner))
            {
                AttackCooldown = TickTimer.CreateFromSeconds(Runner, attackCooldown);
                target.TakeDamage(attackDamage);
                Rpc_PlayAttack();
            }

            IsMoving = false;
            return;
        }

        Vector3 direction = toTarget.normalized;
        Face(direction);
        Move(direction);
    }

    private PlayerHealth FindNearestTarget()
    {
        PlayerHealth best = null;
        float bestDistance = float.MaxValue;

        foreach (PlayerHealth player in PlayerHealth.All)
        {
            if (player == null || player.Object == null || !player.Object.IsValid || player.IsDead)
                continue;

            float distance = (player.transform.position - transform.position).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = player;
            }
        }

        return best;
    }

    private void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Runner.DeltaTime);
    }

    private void Move(Vector3 direction)
    {
        if (controller == null || !controller.enabled)
            return;

        IsMoving = true;

        Vector3 velocity = direction * moveSpeed;

        if (isFlying)
            velocity.y = (flyHeight - transform.position.y) * 3f;
        else
            velocity.y = controller.isGrounded ? -2f : gravity;

        controller.Move(velocity * Runner.DeltaTime);
    }

    public override void Render()
    {
        if (animator != null && hasMoveParameter)
            animator.SetBool(moveParameter, IsMoving);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void Rpc_PlayAttack()
    {
        if (deathPlayed || animator == null || !hasAttackParameter)
            return;

        animator.SetTrigger(attackTrigger);
    }

    public void PlayDeath()
    {
        if (deathPlayed)
            return;

        deathPlayed = true;

        if (controller != null)
            controller.enabled = false;

        Collider collider = GetComponent<Collider>();
        if (collider != null)
            collider.enabled = false;

        if (animator != null && hasDeathParameter)
            animator.SetTrigger(deathTrigger);
    }
}
