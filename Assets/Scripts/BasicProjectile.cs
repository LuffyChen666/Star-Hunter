
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class BasicProjectile : MonoBehaviour
{
    private Rigidbody rb;
    private SphereCollider bulletCollider;

    private int damage;
    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        bulletCollider = GetComponent<SphereCollider>();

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
        SetVelocity(direction.normalized * speed);

        // Destroy the bullet after its lifetime expires.
        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit)
            return;

        // =================================
        // 1. Check Fuel Barrel
        // =================================

        FuelBarrel fuelBarrel =
            collision.collider.GetComponentInParent<FuelBarrel>();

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
            collision.collider.GetComponentInParent<Health>();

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
            collision.collider.GetComponentInParent<EnemyHealth>();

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

    private void SetVelocity(Vector3 velocity)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }
}
