using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class WindZone : MonoBehaviour
{
    [Header("Wind Settings")]
    [SerializeField]
    private Vector3 localWindDirection =
        Vector3.right;

    [SerializeField] private float windSpeed = 8f;
    [SerializeField] private float carryDuration = 1f;
    [SerializeField] private bool oneUse = false;

    [Header("Priority Settings")]
    [SerializeField] private bool isEdgeWind = false;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugLogs = true;

    public event Action<WindZone> Consumed;

    private bool consumed;
    private bool usedThisEntry;

    private readonly HashSet<Collider> playerColliders =
        new HashSet<Collider>();

    public void ConfigureRandom(float speed, float duration)
    {
        windSpeed = speed;
        carryDuration = duration;

        oneUse = true;
        isEdgeWind = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryActivate(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryActivate(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!playerColliders.Remove(other))
            return;

        if (playerColliders.Count == 0)
        {
            usedThisEntry = false;
        }
    }

    private void TryActivate(Collider other)
    {
        if (consumed)
            return;

        GravityMovement player =
            other.GetComponentInParent<GravityMovement>();

        // Only the player can activate wind zones.
        if (player == null)
            return;

        if (!player.CompareTag("Player"))
            return;

        playerColliders.Add(other);

        if (usedThisEntry)
            return;

        Vector3 worldWindDirection =
            transform.TransformDirection(
                localWindDirection.normalized
            );

        worldWindDirection.y = 0f;

        // Send wind type and priority to the player.
        bool activated = player.TryStartSceneWind(
            worldWindDirection,
            windSpeed,
            carryDuration,
            isEdgeWind
        );

        // Do not consume the wind if activation failed.
        if (!activated)
            return;

        usedThisEntry = true;

        if (showDebugLogs)
        {
            if (isEdgeWind)
            {
                Debug.Log("Edge wind activated.");
            }
            else
            {
                Debug.Log("Scene wind activated.");
            }
        }

        // Destroy one-use wind after successful activation.
        if (oneUse)
        {
            consumed = true;

            Consumed?.Invoke(this);

            Destroy(gameObject);
        }
    }

    private void OnDisable()
    {
        playerColliders.Clear();
        usedThisEntry = false;
    }
}