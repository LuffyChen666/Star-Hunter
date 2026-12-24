
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class EnemyWindProjectile : MonoBehaviour
{
    [Header("Obstacle Detection")]
    [Tooltip("Layers that destroy the wind projectile.")]
    [SerializeField]
    private LayerMask obstacleLayers;

    private Rigidbody rb;
    private SphereCollider projectileCollider;

    private Vector3 travelDirection;
    private GameObject owner;

    private int damage;
    private float speed;
    private float lifeTime;

    private float knockbackSpeed;
    private float knockbackDuration;

    private bool hasHit;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        projectileCollider = GetComponent<SphereCollider>();

        rb.useGravity = false;
        rb.isKinematic = false;

        projectileCollider.isTrigger = true;
    }

    public void Initialize(
        Vector3 direction,
        GameObject projectileOwner,
        int attackDamage,
        float projectileSpeed,
        float projectileLifeTime,
        float forceSpeed,
        float forceDuration)
    {
        if (direction.sqrMagnitude < 0.0001f)
        {
            Debug.LogError("Invalid wind projectile direction.");
            Destroy(gameObject);
            return;
        }

        travelDirection = direction.normalized;

        owner = projectileOwner;

        damage = attackDamage;
        speed = projectileSpeed;
        lifeTime = projectileLifeTime;

        knockbackSpeed = forceSpeed;
        knockbackDuration = forceDuration;

        // Ignore collision with the owner.
        if (owner != null)
        {
            Collider[] ownerColliders =
                owner.GetComponentsInChildren<Collider>();

            foreach (Collider ownerCollider in ownerColliders)
            {
                Physics.IgnoreCollision(
                    projectileCollider,
                    ownerCollider,
                    true
                );
            }
        }

        SetVelocity(travelDirection * speed);

        Debug.Log("Enemy wind projectile launched.");

        Destroy(gameObject, lifeTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit)
            return;

        // Ignore the projectile owner.
        if (owner != null &&
            (other.transform == owner.transform ||
             other.transform.IsChildOf(owner.transform)))
        {
            return;
        }

        // Player collision has the highest priority.
        Health playerHealth =
            other.GetComponentInParent<Health>();

        if (playerHealth != null)
        {
            hasHit = true;

            Debug.Log("Enemy wind projectile hit the player.");

            // Apply normal damage.
            playerHealth.TakeDamage(damage);

            // Apply enemy wind knockback.
            GravityMovement playerMovement =
                other.GetComponentInParent<GravityMovement>();

            if (playerMovement != null)
            {
                bool knockbackApplied =
                    playerMovement.ApplyEnemyWindKnockback(
                        travelDirection,
                        knockbackSpeed,
                        knockbackDuration
                    );

                Debug.Log(
                    "Enemy wind knockback result: " +
                    knockbackApplied
                );
            }

            Destroy(gameObject);
            return;
        }

        // Check whether the object belongs to an obstacle layer.
        int otherLayerMask = 1 << other.gameObject.layer;

        bool isObstacle =
            (obstacleLayers.value & otherLayerMask) != 0;

        if (isObstacle)
        {
            hasHit = true;

            Debug.Log(
                "Enemy wind projectile destroyed by obstacle: " +
                other.name
            );

            Destroy(gameObject);
            return;
        }

        // Ignore unrelated trigger objects.
        if (other.isTrigger)
            return;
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
