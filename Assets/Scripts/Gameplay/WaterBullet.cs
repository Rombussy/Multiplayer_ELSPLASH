using Fusion;
using UnityEngine;

public class WaterBullet : NetworkBehaviour
{
    public float speed = 60f;
    public float maxDistance = 120f;
    public float damage = 10f;
    public LayerMask hitLayers = ~0;

    private float traveled;

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        float step = speed * Runner.DeltaTime;
        Vector3 direction = transform.forward;

        RaycastHit[] hits = Physics.RaycastAll(
            transform.position,
            direction,
            step,
            hitLayers,
            QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<PlayerHealth>() != null)
                continue;

            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                target.TakeDamage(damage);
                VFXManager.Instance.Play(VFXType.EnemyHit,hit.point,Quaternion.LookRotation(hit.normal));
            }
            else
            {
                VFXManager.Instance.Play(VFXType.EnemyHit,hit.point,Quaternion.LookRotation(hit.normal));
            }
            

            Runner.Despawn(Object);
            return;
        }

        transform.position += direction * step;
        traveled += step;

        if (traveled >= maxDistance)
            Runner.Despawn(Object);
    }
}
