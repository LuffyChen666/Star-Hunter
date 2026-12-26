using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
public class EnemyPathfinding : MonoBehaviour
{
    [Header("Navigation")]
    [SerializeField, Min(0)]
    private int agentTypeIndex = 0;

    [SerializeField, Min(0.05f)]
    private float repathInterval = 0.15f;

    [SerializeField, Min(0.1f)]
    private float selfSampleDistance = 1.5f;

    [SerializeField, Min(0.1f)]
    private float targetSampleDistance = 2f;


    [Header("Corner Handling")]
    [SerializeField, Min(0.01f)]
    private float cornerReachDistance = 0.06f;

    [SerializeField, Min(0.1f)]
    private float cornerLookAhead = 0.6f;


    [Header("Stuck Recovery")]
    [SerializeField, Min(0.1f)]
    private float progressCheckInterval = 0.45f;

    [SerializeField, Min(0.01f)]
    private float minimumProgress = 0.08f;

    [SerializeField, Min(0.1f)]
    private float externalDisplacementThreshold = 0.5f;


    [Header("Physical Obstacle Protection")]
    [SerializeField]
    private LayerMask movementBlockingLayers;

    [SerializeField, Min(0.005f)]
    private float wallClearance = 0.025f;


    [Header("Attack Obstruction")]
    [SerializeField]
    private bool blockAttacksThroughWalls = true;

    [SerializeField]
    private LayerMask attackBlockingLayers;


    [Header("Debug")]
    [SerializeField]
    private bool showDebugPath = true;


    private Rigidbody rb;
    private Collider solidCollider;
    private Collider[] bodyColliders;

    private readonly RaycastHit[] sweepHits =
        new RaycastHit[24];

    private NavMeshPath path;
    private NavMeshQueryFilter filter;

    private Vector3[] corners =
        System.Array.Empty<Vector3>();

    private int cornerIndex;

    private float nextRepathTime;
    private float nextProgressCheck;

    private Vector3 progressPosition;
    private Vector3 lastPosition;

    private bool following;
    private bool warnedMissingNavMesh;


    private void Reset()
    {
        attackBlockingLayers =
            LayerMask.GetMask("Building");

        movementBlockingLayers =
            LayerMask.GetMask("Building");
    }


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        path = new NavMeshPath();

        bodyColliders =
            GetComponentsInChildren<Collider>();

        foreach (Collider candidate in bodyColliders)
        {
            if (candidate.attachedRigidbody == rb &&
                !candidate.isTrigger &&
                candidate.enabled)
            {
                solidCollider = candidate;
                break;
            }
        }

        int count = NavMesh.GetSettingsCount();

        int index = count > 0
            ? Mathf.Clamp(agentTypeIndex, 0, count - 1)
            : 0;

        filter = new NavMeshQueryFilter
        {
            agentTypeID = count > 0
                ? NavMesh.GetSettingsByIndex(index).agentTypeID
                : 0,

            areaMask = NavMesh.AllAreas
        };

        if (attackBlockingLayers.value == 0)
        {
            attackBlockingLayers =
                LayerMask.GetMask("Building");
        }

        if (movementBlockingLayers.value == 0)
        {
            movementBlockingLayers =
                LayerMask.GetMask("Building");
        }

        if (solidCollider == null ||
            movementBlockingLayers.value == 0)
        {
            Debug.LogWarning(
                "Physical obstacle protection requires solid enemy colliders " +
                "and valid movement blocking layers.",
                this
            );
        }
    }


    // =========================
    // Attack Obstruction
    // =========================

    public bool HasClearAttackPath(Transform target)
    {
        if (target == null)
            return false;

        if (!blockAttacksThroughWalls ||
            attackBlockingLayers.value == 0)
        {
            return true;
        }

        Vector3 start = rb.position;
        Vector3 end = target.position;

        // Test the horizontal attack path.
        end.y = start.y;

        return !Physics.Linecast(
            start,
            end,
            attackBlockingLayers,
            QueryTriggerInteraction.Ignore
        );
    }


    // =========================
    // Enemy Movement
    // =========================

    public void MoveTowardsTarget(
        Transform target,
        float moveSpeed)
    {
        if (target == null ||
            moveSpeed <= 0.001f ||
            GravityFieldLock.IsMovementLocked(gameObject))
        {
            StopNavigation();
            return;
        }

        Vector3 position = rb.position;

        if (!following)
        {
            following = true;

            nextRepathTime = 0f;

            progressPosition = position;
            lastPosition = position;

            nextProgressCheck =
                Time.time + progressCheckInterval;
        }

        float expectedStep =
            moveSpeed * Time.fixedDeltaTime;


        // Recalculate after an external displacement,
        // such as an explosion or knockback.

        if (PlanarDistance(position, lastPosition) >
            expectedStep + externalDisplacementThreshold)
        {
            nextRepathTime = 0f;
        }

        lastPosition = position;


        // Detect enemies that are stuck.

        if (Time.time >= nextProgressCheck)
        {
            float requiredProgress = Mathf.Min(
                minimumProgress,
                moveSpeed * progressCheckInterval * 0.5f
            );

            if (cornerIndex < corners.Length &&
                PlanarDistance(
                    position,
                    progressPosition
                ) < requiredProgress)
            {
                nextRepathTime = 0f;
            }

            progressPosition = position;

            nextProgressCheck =
                Time.time + progressCheckInterval;
        }


        // Refresh the navigation path.

        if (Time.time >= nextRepathTime)
        {
            RecalculatePath(target);
        }

        AdvanceCorners(position);

        if (cornerIndex >= corners.Length)
            return;


        // Calculate the next movement position.

        Vector3 waypoint = corners[cornerIndex];
        waypoint.y = position.y;

        Vector3 nextPosition = Vector3.MoveTowards(
            position,
            waypoint,
            expectedStep
        );


        // Check physical obstacles before moving.

        Vector3 displacement =
            nextPosition - position;

        float requestedDistance =
            displacement.magnitude;

        if (requestedDistance <= 0.0001f)
            return;

        Vector3 direction =
            displacement / requestedDistance;

        float safeDistance = GetSafeMovementDistance(
            direction,
            requestedDistance,
            out Vector3 blockingNormal
        );


        // Recalculate the path after detecting a wall.

        if (safeDistance <
            requestedDistance - 0.0001f)
        {
            nextRepathTime = Mathf.Min(
                nextRepathTime,
                Time.time + 0.05f
            );

            RemoveInwardVelocity(blockingNormal);
        }


        // Only move the enemy through a safe distance.

        if (safeDistance > 0.0001f)
        {
            rb.MovePosition(
                position + direction * safeDistance
            );
        }
    }


    // =========================
    // Navigation Path
    // =========================

    private void RecalculatePath(Transform target)
    {
        // Spread path queries across multiple enemies.

        float stagger = 1f +
            (Mathf.Abs(GetInstanceID() % 11) - 5)
            * 0.025f;

        nextRepathTime =
            Time.time +
            Mathf.Max(0.05f, repathInterval) * stagger;

        corners = System.Array.Empty<Vector3>();
        cornerIndex = 0;

        Vector3 footPosition = GetFootPosition();


        // Find the enemy's position on the NavMesh.

        if (!NavMesh.SamplePosition(
            footPosition,
            out NavMeshHit sourceHit,
            selfSampleDistance,
            filter))
        {
            if (!warnedMissingNavMesh)
            {
                Debug.LogWarning(
                    "Enemy could not find a nearby baked NavMesh.",
                    this
                );

                warnedMissingNavMesh = true;
            }

            return;
        }

        warnedMissingNavMesh = false;


        // Project a hovering player onto the ground.

        Vector3 targetPosition = target.position;

        targetPosition.y =
            sourceHit.position.y;

        if (!NavMesh.SamplePosition(
            targetPosition,
            out NavMeshHit targetHit,
            targetSampleDistance,
            filter))
        {
            return;
        }


        // Calculate a path around obstacles.

        if (!NavMesh.CalculatePath(
            sourceHit.position,
            targetHit.position,
            filter,
            path))
        {
            return;
        }

        if (path.status == NavMeshPathStatus.PathInvalid)
            return;

        // Follow partial paths only as far as reachable.
        corners = path.corners;
    }


    // =========================
    // Corner Handling
    // =========================

    private void AdvanceCorners(Vector3 position)
    {
        while (cornerIndex < corners.Length &&
            PlanarDistance(
                position,
                corners[cornerIndex]
            ) <= cornerReachDistance)
        {
            cornerIndex++;
        }

        if (cornerIndex + 1 >= corners.Length ||
            PlanarDistance(
                position,
                corners[cornerIndex]
            ) > cornerLookAhead)
        {
            return;
        }

        if (!NavMesh.SamplePosition(
            GetFootPosition(),
            out NavMeshHit sourceHit,
            selfSampleDistance,
            filter))
        {
            return;
        }


        // Return to the navigation surface before
        // attempting to skip corners.

        if (PlanarDistance(
            position,
            sourceHit.position
        ) > cornerReachDistance)
        {
            return;
        }


        // A shortcut must be clear on both the NavMesh
        // and the physical colliders.

        while (cornerIndex + 1 < corners.Length &&
            !NavMesh.Raycast(
                sourceHit.position,
                corners[cornerIndex + 1],
                out _,
                filter))
        {
            Vector3 shortcut =
                corners[cornerIndex + 1] - position;

            shortcut.y = 0f;

            float distance = shortcut.magnitude;

            if (distance > 0.0001f &&
                GetSafeMovementDistance(
                    shortcut / distance,
                    distance,
                    out _
                ) < distance - 0.0001f)
            {
                break;
            }

            cornerIndex++;
        }
    }


    // =========================
    // Physical Obstacle Protection
    // =========================

    private float GetSafeMovementDistance(
        Vector3 direction,
        float requestedDistance,
        out Vector3 blockingNormal)
    {
        blockingNormal = Vector3.zero;

        float safeDistance = requestedDistance;

        if (movementBlockingLayers.value == 0)
            return safeDistance;

        const float castInset = 0.005f;

        float clearance =
            Mathf.Max(0.005f, wallClearance);

        float castDistance =
            requestedDistance + clearance + castInset;


        // Check all solid colliders attached to the enemy.

        foreach (Collider bodyCollider in bodyColliders)
        {
            if (bodyCollider == null ||
                !bodyCollider.enabled ||
                bodyCollider.isTrigger ||
                bodyCollider.attachedRigidbody != rb)
            {
                continue;
            }

            GetCastBox(
                bodyCollider,
                castInset,
                out Vector3 center,
                out Vector3 halfExtents,
                out Quaternion orientation
            );


            // Check whether the enemy would hit a
            // physical obstacle during movement.

            int hitCount = Physics.BoxCastNonAlloc(
                center,
                halfExtents,
                direction,
                sweepHits,
                orientation,
                castDistance,
                movementBlockingLayers,
                QueryTriggerInteraction.Ignore
            );

            RaycastHit[] hits = sweepHits;


            // Use all hits if the reusable buffer is full.

            if (hitCount == sweepHits.Length)
            {
                hits = Physics.BoxCastAll(
                    center,
                    halfExtents,
                    direction,
                    orientation,
                    castDistance,
                    movementBlockingLayers,
                    QueryTriggerInteraction.Ignore
                );

                hitCount = hits.Length;
            }


            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = hits[i];

                if (hit.collider == null ||
                    hit.collider.attachedRigidbody == rb ||
                    hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                Vector3 normal = hit.normal;


                // Allow enemies already touching a wall
                // to move away from it.

                if (hit.distance <= 0.0001f)
                {
                    Vector3 poseOffset =
                        rb.position - rb.transform.position;

                    if (Physics.ComputePenetration(
                        bodyCollider,
                        bodyCollider.transform.position + poseOffset,
                        bodyCollider.transform.rotation,
                        hit.collider,
                        hit.collider.transform.position,
                        hit.collider.transform.rotation,
                        out Vector3 separationDirection,
                        out _))
                    {
                        normal = separationDirection;
                    }

                    if (Vector3.Dot(
                        direction,
                        normal
                    ) >= -0.001f)
                    {
                        continue;
                    }
                }


                // Restrict movement before reaching the wall.

                float permittedDistance = Mathf.Max(
                    0f,
                    hit.distance - clearance - castInset
                );

                if (permittedDistance < safeDistance)
                {
                    safeDistance = permittedDistance;
                    blockingNormal = normal;
                }
            }
        }

        return safeDistance;
    }


    // =========================
    // Collider Shape Detection
    // =========================

    private void GetCastBox(
        Collider bodyCollider,
        float inset,
        out Vector3 center,
        out Vector3 halfExtents,
        out Quaternion orientation)
    {
        if (bodyCollider is BoxCollider box)
        {
            Vector3 scale = box.transform.lossyScale;

            center =
                box.transform.TransformPoint(box.center);

            halfExtents = Vector3.Scale(
                box.size * 0.5f,
                new Vector3(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z)
                )
            );

            orientation = box.transform.rotation;
        }
        else
        {
            // Conservative bounds for non-box colliders.

            Bounds bounds = bodyCollider.bounds;

            center = bounds.center;
            halfExtents = bounds.extents;

            orientation = Quaternion.identity;
        }


        // Use the current physics body position.

        center +=
            rb.position - rb.transform.position;

        halfExtents.x = Mathf.Max(
            0.005f,
            halfExtents.x - inset
        );

        halfExtents.y = Mathf.Max(
            0.005f,
            halfExtents.y - inset
        );

        halfExtents.z = Mathf.Max(
            0.005f,
            halfExtents.z - inset
        );
    }


    // =========================
    // Wall Contact Recovery
    // =========================

    private void RemoveInwardVelocity(Vector3 normal)
    {
        if (rb.isKinematic)
            return;

        normal.y = 0f;

        if (normal.sqrMagnitude < 0.0001f)
            return;

        normal.Normalize();

#if UNITY_6000_0_OR_NEWER
        Vector3 velocity = rb.linearVelocity;
#else
        Vector3 velocity = rb.velocity;
#endif

        float intoWall =
            Vector3.Dot(velocity, normal);

        if (intoWall >= 0f)
            return;


        // Remove only the velocity pushing into the wall.

        velocity -= normal * intoWall;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }


    private Vector3 GetFootPosition()
    {
        Vector3 position = rb.position;

        if (solidCollider != null &&
            solidCollider.enabled)
        {
            position.y =
                solidCollider.bounds.min.y + 0.05f;
        }

        return position;
    }


    private static float PlanarDistance(
        Vector3 a,
        Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b);
    }


    // =========================
    // Stop Navigation
    // =========================

    public void StopNavigation()
    {
        following = false;

        corners = System.Array.Empty<Vector3>();

        cornerIndex = 0;
        nextRepathTime = 0f;
    }


    private void OnDisable()
    {
        StopNavigation();
    }


    // =========================
    // Debug Visualization
    // =========================

    private void OnDrawGizmosSelected()
    {
        if (!showDebugPath || corners == null)
            return;

        Gizmos.color = Color.cyan;

        for (int i = cornerIndex;
            i + 1 < corners.Length;
            i++)
        {
            Gizmos.DrawLine(
                corners[i],
                corners[i + 1]
            );

            Gizmos.DrawSphere(
                corners[i],
                0.06f
            );
        }

        if (cornerIndex < corners.Length)
        {
            Gizmos.DrawLine(
                transform.position,
                corners[cornerIndex]
            );
        }
    }
}