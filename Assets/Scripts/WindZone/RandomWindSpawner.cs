using System.Collections;
using UnityEngine;

public class RandomWindSpawner : MonoBehaviour
{
    [Header("Wind Prefab")]
    [SerializeField] private WindZone windPrefab;

    [Header("Ground Settings")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float heightAboveGround = 1.5f;
    [SerializeField] private float groundEdgePadding = 0.2f;
    [SerializeField] private float groundHeightTolerance = 0.3f;

    [Header("Spawn Settings")]
    [Min(1)]
    [SerializeField] private int windCount = 3;

    [SerializeField] private float minRespawnDistance = 3f;
    [SerializeField] private int maxSpawnAttempts = 100;
    [SerializeField] private float retryDelay = 1f;

    [Header("Respawn Settings")]
    [SerializeField] private float respawnDelay = 4f;

    [Header("Random Wind Speed")]
    [SerializeField] private float minWindSpeed = 8f;
    [SerializeField] private float maxWindSpeed = 14f;

    [Header("Random Carry Duration")]
    [SerializeField] private float minCarryDuration = 0.6f;
    [SerializeField] private float maxCarryDuration = 1.2f;

    [Header("Direction Settings")]
    [Min(1)]
    [SerializeField] private int directionCount = 8;

    private Bounds groundBounds;
    private BoxCollider windBox;

    private void Start()
    {
        if (windPrefab == null)
        {
            Debug.LogError("Wind prefab is missing.");
            return;
        }

        windBox = windPrefab.GetComponent<BoxCollider>();

        if (windBox == null)
        {
            Debug.LogError("Wind prefab requires a BoxCollider.");
            return;
        }

        if (!CalculateGroundBounds())
        {
            Debug.LogError("No valid Ground colliders found.");
            return;
        }

        // Each wind has an independent respawn routine.
        for (int i = 0; i < windCount; i++)
        {
            StartCoroutine(WindRoutine(i));
        }
    }

    private bool CalculateGroundBounds()
    {
#if UNITY_2022_2_OR_NEWER
        Collider[] colliders =
            FindObjectsByType<Collider>(
                FindObjectsSortMode.None
            );
#else
        Collider[] colliders =
            FindObjectsOfType<Collider>();
#endif

        bool foundGround = false;

        foreach (Collider col in colliders)
        {
            if (!col.enabled || col.isTrigger)
                continue;

            int layerBit = 1 << col.gameObject.layer;

            if ((groundLayer.value & layerBit) == 0)
                continue;

            if (!foundGround)
            {
                groundBounds = col.bounds;
                foundGround = true;
            }
            else
            {
                groundBounds.Encapsulate(col.bounds);
            }
        }

        return foundGround;
    }

    private IEnumerator WindRoutine(int windIndex)
    {
        Vector3 lastPosition = Vector3.zero;
        bool hasPreviousPosition = false;
        bool warningShown = false;

        while (true)
        {
            if (TrySpawnWind(
                hasPreviousPosition,
                lastPosition,
                out WindZone newWind))
            {
                warningShown = false;

                lastPosition = newWind.transform.position;
                hasPreviousPosition = true;

                Debug.Log(
                    "Random wind " + (windIndex + 1) +
                    " spawned."
                );

                // Wait until this specific wind is consumed.
                while (newWind != null)
                {
                    yield return null;
                }

                yield return new WaitForSeconds(respawnDelay);
            }
            else
            {
                if (!warningShown)
                {
                    Debug.LogWarning(
                        "No valid position for random wind " +
                        (windIndex + 1)
                    );

                    warningShown = true;
                }

                yield return new WaitForSeconds(retryDelay);
            }
        }
    }

    private bool TrySpawnWind(
        bool hasPreviousPosition,
        Vector3 lastPosition,
        out WindZone spawnedWind)
    {
        spawnedWind = null;

        Physics.SyncTransforms();

        for (int i = 0; i < maxSpawnAttempts; i++)
        {
            float randomX = Random.Range(
                groundBounds.min.x,
                groundBounds.max.x
            );

            float randomZ = Random.Range(
                groundBounds.min.z,
                groundBounds.max.z
            );

            // Find the actual ground surface.
            if (!TryGetGround(
                randomX,
                randomZ,
                out RaycastHit groundHit))
            {
                continue;
            }

            Vector3 spawnPosition =
                groundHit.point +
                Vector3.up * heightAboveGround;

            // Prevent respawning too close to the last position.
            if (hasPreviousPosition)
            {
                Vector2 difference = new Vector2(
                    spawnPosition.x - lastPosition.x,
                    spawnPosition.z - lastPosition.z
                );

                if (difference.magnitude < minRespawnDistance)
                    continue;
            }

            int count = Mathf.Max(1, directionCount);

            float randomAngle =
                Random.Range(0, count) * (360f / count);

            Quaternion spawnRotation =
                Quaternion.Euler(0f, randomAngle, 0f);

            // Check whether the wind footprint fits the ground.
            if (!CheckGroundFootprint(
                spawnPosition,
                spawnRotation,
                groundHit.point.y))
            {
                continue;
            }

            // Prevent overlap with existing wind zones.
            if (OverlapsExistingWind(
                spawnPosition,
                spawnRotation))
            {
                continue;
            }

            float randomSpeed = Random.Range(
                minWindSpeed,
                maxWindSpeed
            );

            float randomDuration = Random.Range(
                minCarryDuration,
                maxCarryDuration
            );

            spawnedWind = Instantiate(
                windPrefab,
                spawnPosition,
                spawnRotation
            );

            spawnedWind.ConfigureRandom(
                randomSpeed,
                randomDuration
            );

            return true;
        }

        return false;
    }

    private bool TryGetGround(
        float x,
        float z,
        out RaycastHit hit)
    {
        Vector3 rayOrigin = new Vector3(
            x,
            groundBounds.max.y + 2f,
            z
        );

        float rayDistance = groundBounds.size.y + 4f;

        return Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out hit,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    private bool CheckGroundFootprint(
        Vector3 position,
        Quaternion rotation,
        float groundHeight)
    {
        Vector3 scale = windPrefab.transform.localScale;

        Vector3 halfSize =
            Vector3.Scale(windBox.size * 0.5f, scale);

        Vector3 center =
            position +
            rotation * Vector3.Scale(windBox.center, scale);

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 localOffset = new Vector3(
                    x * (halfSize.x + groundEdgePadding),
                    0f,
                    z * (halfSize.z + groundEdgePadding)
                );

                Vector3 worldPoint =
                    center + rotation * localOffset;

                if (!TryGetGround(
                    worldPoint.x,
                    worldPoint.z,
                    out RaycastHit hit))
                {
                    return false;
                }

                if (Mathf.Abs(
                    hit.point.y - groundHeight
                    ) > groundHeightTolerance)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool OverlapsExistingWind(
        Vector3 position,
        Quaternion rotation)
    {
        Vector3 scale = windPrefab.transform.localScale;

        Vector3 halfSize =
            Vector3.Scale(windBox.size * 0.5f, scale);

        Vector3 center =
            position +
            rotation * Vector3.Scale(windBox.center, scale);

        Collider[] overlaps = Physics.OverlapBox(
            center,
            halfSize,
            rotation,
            ~0,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider col in overlaps)
        {
            if (col.GetComponentInParent<WindZone>() != null)
                return true;
        }

        return false;
    }
}