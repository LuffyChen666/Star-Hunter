
using UnityEngine;

[RequireComponent(typeof(EnemyStats))]
public class WindCasterAttack : MonoBehaviour
{
    [Header("Projectile References")]
    [SerializeField]
    private EnemyWindProjectile projectilePrefab;

    [SerializeField]
    private Transform firePoint;

    [Header("Attack Chance")]
    [SerializeField, Range(0f, 1f)]
    private float triggerChance = 0.5f;

    [Header("Projectile Settings")]
    [SerializeField, Min(0.1f)]
    private float projectileSpeed = 10f;

    [SerializeField, Min(0.1f)]
    private float projectileLifetime = 2f;

    [Header("Knockback Settings")]
    [SerializeField, Min(0f)]
    private float knockbackSpeed = 12f;

    [SerializeField, Min(0.1f)]
    private float knockbackDuration = 0.8f;

    private EnemyStats stats;

    private void Awake()
    {
        stats = GetComponent<EnemyStats>();
    }

    public void TryAttack(Transform target)
    {
        if (target == null || projectilePrefab == null)
            return;

        // Randomly determine whether an attack is triggered.
        if (Random.value > triggerChance)
        {
            Debug.Log(
                gameObject.name +
                " failed its random attack check."
            );

            return;
        }

        Vector3 spawnPosition = firePoint != null
            ? firePoint.position
            : transform.position + Vector3.up * 0.5f;

        Vector3 direction = target.position - spawnPosition;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        direction.Normalize();

        EnemyWindProjectile projectile = Instantiate(
            projectilePrefab,
            spawnPosition,
            Quaternion.identity
        );

        projectile.Initialize(
            direction,
            gameObject,
            stats.AttackDamage,
            projectileSpeed,
            projectileLifetime,
            knockbackSpeed,
            knockbackDuration
        );

        Debug.Log(gameObject.name + " launched a wind attack.");
    }
}
