using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(EnemyStats))]
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(WindCasterAttack))]
[RequireComponent(typeof(EnemyPathfinding))]
public class WindCasterEnemyAI : MonoBehaviour
{
    [Header("Target Settings")]

    [SerializeField]
    private Transform target;

    [SerializeField, Min(0.1f)]
    private float targetSearchInterval = 1f;


    [Header("Melee Attack Settings")]

    [SerializeField, Min(0.1f)]
    private float meleeAttackRange = 1.5f;

    [SerializeField, Min(0.1f)]
    private float meleeAttackCooldown = 1.5f;


    private Rigidbody rb;
    private EnemyStats stats;
    private EnemyHealth enemyHealth;
    private WindCasterAttack windCasterAttack;
    private EnemyPathfinding navigation;

    private float nextSearchTime;
    private float nextWindAttackTime;
    private float nextMeleeAttackTime;


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        stats = GetComponent<EnemyStats>();

        enemyHealth = GetComponent<EnemyHealth>();

        windCasterAttack =
            GetComponent<WindCasterAttack>();

        navigation = GetComponent<EnemyPathfinding>();

        if (navigation == null)
        {
            navigation =
                gameObject.AddComponent<EnemyPathfinding>();
        }

        rb.freezeRotation = true;
    }


    private void Start()
    {
        FindTarget();
    }


    private void FixedUpdate()
    {
        if (enemyHealth.IsDead)
            return;

        if (target == null)
        {
            if (Time.time >= nextSearchTime)
            {
                FindTarget();
            }

            StopHorizontalMovement();
            return;
        }

        Vector3 offset =
            target.position - rb.position;

        offset.y = 0f;

        float distance = offset.magnitude;

        bool clearAttackPath =
            distance <= Mathf.Max(
                meleeAttackRange,
                stats.AttackRange
            ) &&
            navigation.HasClearAttackPath(target);


        // Close-range attack has priority.

        if (distance <= meleeAttackRange &&
            clearAttackPath)
        {
            StopHorizontalMovement();

            TryMeleeAttack();

            return;
        }


        // Follow a walkable path instead of pushing through walls.

        navigation.MoveTowardsTarget(
            target,
            stats.MoveSpeed
        );


        // Attempt wind attacks when the player is in range and visible.

        if (distance <= stats.AttackRange &&
            clearAttackPath &&
            Time.time >= nextWindAttackTime)
        {
            nextWindAttackTime =
                Time.time + stats.AttackCooldown;

            windCasterAttack.TryAttack(target);
        }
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
            Time.time +
            Mathf.Max(0.1f, targetSearchInterval);
    }


    private void TryMeleeAttack()
    {
        if (Time.time < nextMeleeAttackTime)
            return;

        Health playerHealth =
            target.GetComponentInParent<Health>();

        if (playerHealth == null ||
            playerHealth.IsDead)
        {
            return;
        }

        playerHealth.TakeDamage(
            stats.AttackDamage
        );

        nextMeleeAttackTime =
            Time.time + meleeAttackCooldown;

        Debug.Log(
            gameObject.name +
            " performed a melee attack. Damage: " +
            stats.AttackDamage
        );
    }


    private void StopHorizontalMovement()
    {
        navigation.StopNavigation();

        Vector3 velocity = GetVelocity();

        velocity.x = 0f;
        velocity.z = 0f;

        SetVelocity(velocity);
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