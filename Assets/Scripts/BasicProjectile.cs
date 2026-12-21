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
                    ownerCollider
                );
            }
        }

        // Launch the bullet.
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = direction.normalized * speed;
#else
        rb.velocity = direction.normalized * speed;
#endif

        // Destroy the bullet after its lifetime expires.
        Destroy(gameObject, lifeTime);
    }


    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit)
            return;

        hasHit = true;

        Health targetHealth =
            collision.collider.GetComponentInParent<Health>();

        if (targetHealth != null)
        {
            targetHealth.TakeDamage(damage);
        }

        Destroy(gameObject);
    }
}