using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
[DisallowMultipleComponent]
public class ReboundBoard : MonoBehaviour
{
    [Header("Direction")]

    [Tooltip("Yaw angle from the board's outward local Z axis.")]
    [SerializeField, Range(-80f, 80f)]
    private float reboundAngle = 45f;

    [Header("Player Rebound")]

    [SerializeField, Min(0.1f)]
    private float playerReboundSpeed = 16f;

    [SerializeField, Min(0.1f)]
    private float playerReboundDistance = 5f;

    [SerializeField, Min(0f)]
    private float playerReboundCooldown = 0.25f;

    [Header("Projectile Rebound")]

    [SerializeField, Min(0.1f)]
    private float projectileSpeedMultiplier = 1f;

    private float nextPlayerReboundTime;

    public float ProjectileSpeedMultiplier =>
        projectileSpeedMultiplier;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = false;
    }

    public Vector3 GetOutwardDirection()
    {
        Vector3 outward = transform.forward;

        outward.y = 0f;

        return outward.sqrMagnitude > 0.0001f
            ? outward.normalized
            : Vector3.zero;
    }

    public Vector3 GetReboundDirection()
    {
        Vector3 outward = GetOutwardDirection();

        return Quaternion.AngleAxis(
            reboundAngle,
            Vector3.up
        ) * outward;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Time.time < nextPlayerReboundTime)
            return;

        GravityMovement player =
            collision.collider
                .GetComponentInParent<GravityMovement>();

        if (player == null)
            return;

        Health health = player.GetComponent<Health>();

        if (health != null && health.IsDead)
            return;

        Vector3 direction = GetReboundDirection();

        if (direction.sqrMagnitude < 0.0001f)
            return;

        float duration =
            playerReboundDistance /
            Mathf.Max(0.1f, playerReboundSpeed);

        if (player.TryStartReboundWind(
            direction,
            playerReboundSpeed,
            duration))
        {
            nextPlayerReboundTime =
                Time.time + playerReboundCooldown;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 direction = GetReboundDirection();

        if (direction.sqrMagnitude < 0.0001f)
            return;

        Vector3 start = transform.position;

        Vector3 end =
            start + direction * playerReboundDistance;

        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(start, end);

        Vector3 side =
            Vector3.Cross(
                Vector3.up,
                direction
            ).normalized;

        Gizmos.DrawLine(
            end,
            end - direction * 0.35f +
            side * 0.18f
        );

        Gizmos.DrawLine(
            end,
            end - direction * 0.35f -
            side * 0.18f
        );
    }
}