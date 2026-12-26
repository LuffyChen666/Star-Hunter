using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(EnemyStats))]
[RequireComponent(typeof(EnemyAttack))]
[RequireComponent(typeof(EnemyPathfinding))]
public class BasicEnemyAI : MonoBehaviour
{
    [Header("Target Settings")]

    [SerializeField]
    private Transform target;

    [SerializeField]
    private float targetSearchInterval = 1f;

    private Rigidbody rb;
    private EnemyStats stats;
    private EnemyAttack enemyAttack;
    private EnemyPathfinding navigation;

    private float nextSearchTime;


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        stats = GetComponent<EnemyStats>();

        enemyAttack = GetComponent<EnemyAttack>();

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
        if (target == null)
        {
            if (Time.time >= nextSearchTime)
            {
                FindTarget();
            }

            StopHorizontalMovement();
            return;
        }

        if (enemyAttack.IsInAttackRange(target) &&
            navigation.HasClearAttackPath(target))
        {
            StopHorizontalMovement();

            enemyAttack.TryAttack(target);
        }
        else
        {
            navigation.MoveTowardsTarget(
                target,
                stats.MoveSpeed
            );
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


    private void StopHorizontalMovement()
    {
        navigation.StopNavigation();

        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        rb.AddForce(
            -horizontalVelocity,
            ForceMode.VelocityChange
        );
    }


    private Vector3 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }
}