
using UnityEngine;

[RequireComponent(typeof(EnemyStats))]
public class EnemyAttack : MonoBehaviour
{
    private EnemyStats stats;
    private float nextAttackTime;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
    }

    public bool IsInAttackRange(Transform target)
    {
        if (target == null)
            return false;

        Vector3 offset = target.position - transform.position;
        offset.y = 0f;

        return offset.magnitude <= stats.AttackRange;
    }

    public void TryAttack(Transform target)
    {
        if (target == null)
            return;

        if (Time.time < nextAttackTime)
            return;

        if (!IsInAttackRange(target))
            return;

        Health playerHealth =
            target.GetComponentInParent<Health>();

        if (playerHealth == null || playerHealth.IsDead)
            return;

        playerHealth.TakeDamage(stats.AttackDamage);

        nextAttackTime =
            Time.time + stats.AttackCooldown;

        Debug.Log(
            gameObject.name +
            " attacked player for " +
            stats.AttackDamage +
            " damage."
        );
    }
}
