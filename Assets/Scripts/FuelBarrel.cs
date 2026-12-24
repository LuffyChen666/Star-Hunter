
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FuelBarrel : MonoBehaviour
{
    [Header("Barrel Durability")]
    [Tooltip("Number of projectile hits required to destroy the barrel.")]
    [SerializeField, Min(1)]
    private int maxHitPoints = 3;

    private int currentHitPoints;
    private bool hasExploded;

    public int CurrentHitPoints => currentHitPoints;
    public int MaxHitPoints => maxHitPoints;
    public bool HasExploded => hasExploded;

    [Header("Explosion Damage")]
    [Tooltip("Damage dealt to the player and enemies.")]
    [SerializeField, Min(0)]
    private int explosionDamage = 35;

    [Tooltip("Maximum explosion damage radius.")]
    [SerializeField, Min(0.1f)]
    private float explosionRadius = 3f;

    [Header("Explosion Knockback")]
    [Tooltip("Knockback force applied to enemies.")]
    [SerializeField, Min(0f)]
    private float explosionForce = 6f;

    [Tooltip("Additional upward force.")]
    [SerializeField, Min(0f)]
    private float upwardForce = 0f;

    [Tooltip("Duration of player knockback.")]
    [SerializeField, Min(0.01f)]
    private float playerKnockbackDuration = 0.25f;

    [Header("Chain Explosion")]
    [Tooltip("Radius used to trigger nearby fuel barrels.")]
    [SerializeField, Min(0.1f)]
    private float chainExplosionRadius = 4f;

    [Tooltip("Additional delay before a chained barrel explodes.")]
    [SerializeField, Min(0f)]
    private float chainExplosionDelay = 0.1f;

    [Header("Explosion Timing")]
    [Tooltip("Delay between being hit and exploding.")]
    [SerializeField, Min(0f)]
    private float explosionDelay = 0.1f;

    [Tooltip("Delay before destroying the barrel after explosion.")]
    [SerializeField, Min(0f)]
    private float destroyDelay = 0.2f;

    [Header("Detection Settings")]
    [Tooltip("Layers that can receive explosion damage.")]
    [SerializeField]
    private LayerMask targetLayers = ~0;

    [Tooltip("Layers containing other fuel barrels.")]
    [SerializeField]
    private LayerMask fuelBarrelLayers = ~0;

    [Header("Explosion Effect")]
    [Tooltip("Optional explosion visual effect prefab.")]
    [SerializeField]
    private GameObject explosionEffectPrefab;

    [Tooltip("Vertical offset for the explosion effect.")]
    [SerializeField]
    private float effectHeight = 0.5f;

    private void Awake()
    {
        currentHitPoints = maxHitPoints;
    }

    // =========================
    // Barrel Durability
    // =========================

    public void TakeHit()
    {
        if (hasExploded)
            return;

        currentHitPoints = Mathf.Max(
            0,
            currentHitPoints - 1
        );

        Debug.Log(
            gameObject.name +
            " was hit. Barrel HP: " +
            currentHitPoints +
            "/" +
            maxHitPoints
        );

        if (currentHitPoints <= 0)
        {
            TriggerExplosion();
        }
    }

    // =========================
    // Explosion Trigger
    // =========================

    public void TriggerExplosion()
    {
        if (hasExploded)
            return;

        hasExploded = true;

        Debug.Log(
            gameObject.name +
            " explosion triggered."
        );

        StartCoroutine(ExplosionRoutine());
    }

    private IEnumerator ExplosionRoutine()
    {
        if (explosionDelay > 0f)
        {
            yield return new WaitForSeconds(explosionDelay);
        }

        Explode();
    }

    // =========================
    // Main Explosion
    // =========================

    private void Explode()
    {
        Vector3 explosionPosition = transform.position;

        Debug.Log(
            gameObject.name +
            " exploded. Radius: " +
            explosionRadius
        );

        // Spawn explosion visual effect.
        // The effect is independent of the barrel.
        if (explosionEffectPrefab != null)
        {
            Vector3 effectPosition =
                explosionPosition +
                Vector3.up * effectHeight;

            GameObject effect = Instantiate(
                explosionEffectPrefab,
                effectPosition,
                Quaternion.identity
            );

            ParticleSystem particles =
                effect.GetComponent<ParticleSystem>();

            if (particles != null)
            {
                Destroy(
                    effect,
                    particles.main.duration +
                    particles.main.startLifetime.constantMax
                );
            }
        }

        // Disable barrel colliders immediately.
        Collider[] barrelColliders =
            GetComponentsInChildren<Collider>();

        foreach (Collider barrelCollider in barrelColliders)
        {
            barrelCollider.enabled = false;
        }

        // Hide barrel visuals immediately.
        Renderer[] barrelRenderers =
            GetComponentsInChildren<Renderer>();

        foreach (Renderer barrelRenderer in barrelRenderers)
        {
            barrelRenderer.enabled = false;
        }

        // Trigger nearby fuel barrels.
        TriggerNearbyFuelBarrels(explosionPosition);

        // Apply explosion damage.
        ApplyExplosionDamage(explosionPosition);

        // Destroy the barrel object.
        Destroy(gameObject);
    }

    // =========================
    // Chain Explosion
    // =========================

    private void TriggerNearbyFuelBarrels(
        Vector3 explosionPosition)
    {
        Collider[] nearbyColliders = Physics.OverlapSphere(
            explosionPosition,
            chainExplosionRadius,
            fuelBarrelLayers,
            QueryTriggerInteraction.Collide
        );

        HashSet<int> processedBarrels = new HashSet<int>();

        foreach (Collider nearbyCollider in nearbyColliders)
        {
            if (nearbyCollider == null)
                continue;

            FuelBarrel nearbyBarrel =
                nearbyCollider.GetComponentInParent<FuelBarrel>();

            if (nearbyBarrel == null)
                continue;

            if (nearbyBarrel == this)
                continue;

            int barrelID =
                nearbyBarrel.gameObject.GetInstanceID();

            if (!processedBarrels.Add(barrelID))
                continue;

            if (nearbyBarrel.HasExploded)
                continue;

            Debug.Log(
                gameObject.name +
                " triggered chain explosion on " +
                nearbyBarrel.gameObject.name
            );

            nearbyBarrel.StartChainExplosion(
                chainExplosionDelay
            );
        }
    }

    private void StartChainExplosion(float delay)
    {
        if (hasExploded)
            return;

        hasExploded = true;

        Debug.Log(
            gameObject.name +
            " received chain explosion."
        );

        StartCoroutine(ChainExplosionRoutine(delay));
    }

    private IEnumerator ChainExplosionRoutine(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        Explode();
    }

    // =========================
    // Explosion Damage Detection
    // =========================

    private void ApplyExplosionDamage(
        Vector3 explosionPosition)
    {
        Collider[] hitColliders = Physics.OverlapSphere(
            explosionPosition,
            explosionRadius,
            targetLayers,
            QueryTriggerInteraction.Ignore
        );

        HashSet<int> processedTargets = new HashSet<int>();

        foreach (Collider hitCollider in hitColliders)
        {
            if (hitCollider == null)
                continue;

            // Check player.
            Health playerHealth =
                hitCollider.GetComponentInParent<Health>();

            if (playerHealth != null)
            {
                int playerID =
                    playerHealth.gameObject.GetInstanceID();

                if (!processedTargets.Add(playerID))
                    continue;

                if (playerHealth.IsDead)
                    continue;

                ApplyPlayerExplosion(
                    playerHealth,
                    explosionPosition
                );

                continue;
            }

            // Check enemy.
            EnemyHealth enemyHealth =
                hitCollider.GetComponentInParent<EnemyHealth>();

            if (enemyHealth != null)
            {
                int enemyID =
                    enemyHealth.gameObject.GetInstanceID();

                if (!processedTargets.Add(enemyID))
                    continue;

                if (enemyHealth.IsDead)
                    continue;

                ApplyEnemyExplosion(
                    enemyHealth,
                    explosionPosition
                );
            }
        }
    }

    // =========================
    // Player Explosion Damage
    // =========================

    private void ApplyPlayerExplosion(
        Health playerHealth,
        Vector3 explosionPosition)
    {
        Debug.Log(
            "Fuel barrel explosion hit player: " +
            playerHealth.gameObject.name
        );

        playerHealth.TakeDamage(explosionDamage);

        if (playerHealth.IsDead)
            return;

        GravityMovement playerMovement =
            playerHealth.GetComponent<GravityMovement>();

        if (playerMovement == null)
            return;

        Vector3 direction =
            playerHealth.transform.position -
            explosionPosition;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector3.forward;
        }

        playerMovement.ApplyEnemyWindKnockback(
            direction.normalized,
            explosionForce,
            playerKnockbackDuration
        );
    }

    // =========================
    // Enemy Explosion Damage
    // =========================

    private void ApplyEnemyExplosion(
        EnemyHealth enemyHealth,
        Vector3 explosionPosition)
    {
        Debug.Log(
            "Fuel barrel explosion hit enemy: " +
            enemyHealth.gameObject.name
        );

        Rigidbody enemyRigidbody =
            enemyHealth.GetComponent<Rigidbody>();

        // Apply damage.
        enemyHealth.TakeDamage(explosionDamage);

        if (enemyHealth.IsDead)
            return;

        if (enemyRigidbody == null)
            return;

        Vector3 direction =
            enemyRigidbody.worldCenterOfMass -
            explosionPosition;

        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector3.forward;
        }

        direction.Normalize();

        // Apply moderate explosion knockback.
        enemyRigidbody.AddForce(
            direction * explosionForce +
            Vector3.up * upwardForce,
            ForceMode.Impulse
        );
    }

    // =========================
    // Scene View Debugging
    // =========================

    private void OnDrawGizmosSelected()
    {
        // Explosion damage radius.
        Gizmos.color = new Color(1f, 0.3f, 0f, 0.8f);

        Gizmos.DrawWireSphere(
            transform.position,
            explosionRadius
        );

        // Chain explosion radius.
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            chainExplosionRadius
        );
    }
}
