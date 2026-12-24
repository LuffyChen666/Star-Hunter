
using UnityEngine;

public class SelfDestructAttack : MonoBehaviour
{
    [Header("Explosion Settings")]
    [SerializeField, Min(0)]
    private int explosionDamage = 30;

    [SerializeField, Min(0.1f)]
    private float explosionRadius = 3f;

    private bool hasDetonated;

    public bool HasDetonated => hasDetonated;

    public void Detonate(Transform target)
    {
        if (hasDetonated)
            return;

        hasDetonated = true;

        Vector3 explosionPosition = transform.position;

        Debug.Log(
            gameObject.name +
            " detonated. Damage: " +
            explosionDamage +
            ", Radius: " +
            explosionRadius
        );

        if (target != null)
        {
            Vector3 offset =
                target.position - explosionPosition;

            // Ignore vertical distance.
            offset.y = 0f;

            float distance = offset.magnitude;

            if (distance <= explosionRadius)
            {
                Health playerHealth =
                    target.GetComponentInParent<Health>();

                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(explosionDamage);
                }
            }
        }

        // Destroy the enemy after detonation.
        Destroy(gameObject);
    }
}

