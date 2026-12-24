
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(EnemyStats))]
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(SelfDestructAttack))]
public class SelfDestructEnemyAI : MonoBehaviour
{
    [Header("Target Settings")]
    [SerializeField]
    private Transform target;

    [SerializeField, Min(0.1f)]
    private float targetSearchInterval = 1f;

    [Header("Self Destruct Settings")]
    [SerializeField, Min(0.1f)]
    private float explosionTriggerDistance = 1.5f;

    [SerializeField, Min(0f)]
    private float explosionDelay = 0.5f;

    private Rigidbody rb;
    private EnemyStats stats;
    private EnemyHealth enemyHealth;
    private SelfDestructAttack selfDestructAttack;

    private float nextSearchTime;
    private bool isDetonating;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        stats = GetComponent<EnemyStats>();
        enemyHealth = GetComponent<EnemyHealth>();
        selfDestructAttack = GetComponent<SelfDestructAttack>();

        rb.freezeRotation = true;
    }

    private void Start()
    {
        FindTarget();
    }

    private void FixedUpdate()
    {
        if (enemyHealth.IsDead || isDetonating)
            return;

        if (target == null)
        {
            if (Time.time >= nextSearchTime)
            {
                FindTarget();
            }

            return;
        }

        Vector3 offset = target.position - transform.position;
        offset.y = 0f;

        float distance = offset.magnitude;

        if (distance <= explosionTriggerDistance)
        {
            StartCoroutine(ExplosionCountdown());
            return;
        }

        MoveTowardsTarget();
    }

    private void FindTarget()
    {
        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            target = player.transform;
        }

        nextSearchTime =
            Time.time + Mathf.Max(0.1f, targetSearchInterval);
    }

    private void MoveTowardsTarget()
    {
        Vector3 direction =
            target.position - rb.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        Vector3 nextPosition =
            rb.position +
            direction *
            stats.MoveSpeed *
            Time.fixedDeltaTime;

        rb.MovePosition(nextPosition);
    }

    private IEnumerator ExplosionCountdown()
    {
        if (isDetonating)
            yield break;

        isDetonating = true;

        // Stop enemy movement.
        Vector3 velocity = GetVelocity();
        velocity.x = 0f;
        velocity.z = 0f;
        SetVelocity(velocity);

        // Wait before detonating.
        yield return new WaitForSeconds(explosionDelay);

        if (enemyHealth.IsDead)
            yield break;

        // Detonate and check the player's actual position.
        selfDestructAttack.Detonate(target);
    }

    private Vector3 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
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

