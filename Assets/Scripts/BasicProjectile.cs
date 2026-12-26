using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class BasicProjectile : MonoBehaviour
{
    [Header("Rebound Settings")]

    [SerializeField, Min(0)]
    private int maxRebounds = 3;

    [SerializeField, Min(0.01f)]
    private float reboundSeparationDistance = 0.08f;

    [SerializeField, Min(0.02f)]
    private float reboundIgnoreDuration = 0.08f;

    private Rigidbody rb;
    private SphereCollider bulletCollider;

    private int damage;
    private bool hasHit;

    private float projectileSpeed;
    private int reboundCount;

    private readonly HashSet<Collider> ignoredBoards =
        new HashSet<Collider>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        bulletCollider =
            GetComponent<SphereCollider>();

        rb.useGravity = false;
        bulletCollider.isTrigger = false;
    }

    public void Initialize(
        Vector3 direction,
        GameObject owner,
        int attackDamage,
        float speed,
        float lifeTime)
    {
        damage = attackDamage;

        projectileSpeed = speed;

        reboundCount = 0;

        // Prevent the bullet from hitting its owner.
        if (owner != null)
        {
            Collider[] ownerColliders =
                owner.GetComponentsInChildren<Collider>();

            foreach (Collider ownerCollider in ownerColliders)
            {
                Physics.IgnoreCollision(
                    bulletCollider,
                    ownerCollider,
                    true
                );
            }
        }

        // Launch the bullet.
        SetVelocity(
            direction.normalized * speed
        );

        // Keep the original projectile lifetime.
        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit)
            return;

        // =================================
        // 0. Check Rebound Board
        // =================================

        Collider hitCollider =
            collision.collider;

        ReboundBoard board =
            hitCollider.GetComponentInParent<ReboundBoard>();

        if (board != null &&
            board.isActiveAndEnabled)
        {
            // Ignore duplicate contact callbacks during separation.
            if (ignoredBoards.Contains(hitCollider))
                return;

            if (TryRebound(board, hitCollider))
                return;

            // The rebound limit was reached or the direction is invalid.
            hasHit = true;

            Destroy(gameObject);
            return;
        }

        // =================================
        // 1. Check Fuel Barrel
        // =================================

        FuelBarrel fuelBarrel =
            collision.collider
                .GetComponentInParent<FuelBarrel>();

        if (fuelBarrel != null)
        {
            hasHit = true;

            fuelBarrel.TakeHit();

            Debug.Log(
                "Player projectile hit fuel barrel."
            );

            Destroy(gameObject);
            return;
        }

        // =================================
        // 2. Check Player Health
        // =================================

        Health playerHealth =
            collision.collider
                .GetComponentInParent<Health>();

        if (playerHealth != null)
        {
            hasHit = true;

            playerHealth.TakeDamage(damage);

            Debug.Log(
                "Player projectile hit Health target. Damage: " +
                damage
            );

            Destroy(gameObject);
            return;
        }

        // =================================
        // 3. Check Enemy Health
        // =================================

        EnemyHealth enemyHealth =
            collision.collider
                .GetComponentInParent<EnemyHealth>();

        if (enemyHealth != null)
        {
            hasHit = true;

            enemyHealth.TakeDamage(damage);

            Debug.Log(
                "Player projectile hit enemy: " +
                enemyHealth.gameObject.name +
                ". Damage: " +
                damage +
                ". Remaining HP: " +
                enemyHealth.CurrentHealth
            );

            Destroy(gameObject);
            return;
        }

        // =================================
        // 4. Destroy projectile on other objects
        // =================================

        hasHit = true;

        Destroy(gameObject);
    }

    // =================================
    // Projectile Rebound
    // =================================

    private bool TryRebound(
        ReboundBoard board,
        Collider boardCollider)
    {
        if (reboundCount >= maxRebounds ||
            projectileSpeed <= 0f)
        {
            return false;
        }

        Vector3 direction =
            board.GetReboundDirection();

        if (direction.sqrMagnitude < 0.0001f)
            return false;

        reboundCount++;

        projectileSpeed *=
            board.ProjectileSpeedMultiplier;

        // Prevent the projectile from sticking to the board.
        ignoredBoards.Add(boardCollider);

        Physics.IgnoreCollision(
            bulletCollider,
            boardCollider,
            true
        );

        rb.position +=
            board.GetOutwardDirection() *
            reboundSeparationDistance;

        SetVelocity(
            direction * projectileSpeed
        );

        StartCoroutine(
            RestoreBoardCollision(boardCollider)
        );

        return true;
    }

    private IEnumerator RestoreBoardCollision(
        Collider boardCollider)
    {
        yield return new WaitForSeconds(
            reboundIgnoreDuration
        );

        if (bulletCollider != null &&
            bulletCollider.enabled &&
            boardCollider != null &&
            boardCollider.enabled &&
            boardCollider.gameObject.activeInHierarchy)
        {
            Physics.IgnoreCollision(
                bulletCollider,
                boardCollider,
                false
            );
        }

        ignoredBoards.Remove(boardCollider);
    }

    private void SetVelocity(Vector3 velocity)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }
}