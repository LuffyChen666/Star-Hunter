using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]
public class GravityFieldLock : MonoBehaviour
{
    private readonly HashSet<GravityFieldArea> sources =
        new HashSet<GravityFieldArea>();

    private Rigidbody body;
    private Collider solidCollider;

    private Vector3 anchor;

    private RigidbodyConstraints originalConstraints;
    private bool originalUseGravity;
    private bool changedBodySettings;

    public bool Locked => sources.Count > 0;

    public static bool IsMovementLocked(GameObject target)
    {
        if (target == null)
            return false;

        GravityFieldLock status =
            target.GetComponent<GravityFieldLock>();

        return status != null &&
            status.isActiveAndEnabled &&
            status.Locked;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();

        foreach (
            Collider candidate
            in GetComponentsInChildren<Collider>())
        {
            if (candidate.enabled &&
                !candidate.isTrigger)
            {
                solidCollider = candidate;
                break;
            }
        }
    }

    public bool AddSource(GravityFieldArea source)
    {
        if (source == null ||
            !isActiveAndEnabled)
        {
            return false;
        }

        if (!sources.Add(source))
            return true;

        if (sources.Count == 1)
        {
            BeginLock();
        }

        return true;
    }

    public void RemoveSource(GravityFieldArea source)
    {
        if (sources.Remove(source) && !Locked)
        {
            EndLock();
        }
    }

    private void BeginLock()
    {
        anchor = body != null
            ? body.position
            : transform.position;

        if (body == null || body.isKinematic)
            return;

        originalConstraints = body.constraints;

        originalUseGravity = body.useGravity;

        body.constraints =
            (originalConstraints &
            ~RigidbodyConstraints.FreezePositionY) |
            RigidbodyConstraints.FreezePositionX |
            RigidbodyConstraints.FreezePositionZ;

        body.useGravity = true;

        changedBodySettings = true;

        StopHorizontalVelocity();

        body.WakeUp();
    }

    private void FixedUpdate()
    {
        if (!Locked)
            return;

        float extraGravity = 0f;
        float maxFallSpeed = 0.1f;
        int groundMask = 0;

        foreach (GravityFieldArea source in sources)
        {
            if (source == null)
                continue;

            extraGravity = Mathf.Max(
                extraGravity,
                source.ExtraGravity
            );

            maxFallSpeed = Mathf.Max(
                maxFallSpeed,
                source.MaxFallSpeed
            );

            groundMask |=
                source.GroundLayers.value;
        }

        HoldHorizontalPosition();

        if (body != null && !body.isKinematic)
        {
            Vector3 velocity = GetVelocity();

            velocity.x = 0f;
            velocity.z = 0f;

            velocity.y = Mathf.Clamp(
                velocity.y,
                -maxFallSpeed,
                0f
            );

            SetVelocity(velocity);

            if (velocity.y > -maxFallSpeed)
            {
                body.AddForce(
                    Vector3.down * extraGravity,
                    ForceMode.Acceleration
                );
            }
        }
        else
        {
            GroundNonDynamicTarget(
                groundMask,
                maxFallSpeed
            );
        }
    }

    private void LateUpdate()
    {
        if (Locked)
        {
            HoldHorizontalPosition();
        }
    }

    private void HoldHorizontalPosition()
    {
        Vector3 position = body != null
            ? body.position
            : transform.position;

        if (Mathf.Abs(position.x - anchor.x) < 0.0001f &&
            Mathf.Abs(position.z - anchor.z) < 0.0001f)
        {
            return;
        }

        position.x = anchor.x;
        position.z = anchor.z;

        if (body != null)
        {
            body.position = position;
        }
        else
        {
            transform.position = position;
        }
    }

    private void GroundNonDynamicTarget(
        int groundMask,
        float fallSpeed)
    {
        if (solidCollider == null ||
            !solidCollider.enabled ||
            groundMask == 0)
        {
            return;
        }

        Bounds bounds = solidCollider.bounds;

        if (!Physics.Raycast(
            bounds.center,
            Vector3.down,
            out RaycastHit hit,
            Mathf.Max(
                10f,
                bounds.extents.y + 5f
            ),
            groundMask,
            QueryTriggerInteraction.Ignore))
        {
            return;
        }

        float gap = Mathf.Max(
            0f,
            bounds.min.y - hit.point.y
        );

        Vector3 position = body != null
            ? body.position
            : transform.position;

        position.y -= Mathf.Min(
            gap,
            fallSpeed * Time.fixedDeltaTime
        );

        if (body != null)
        {
            body.position = position;
        }
        else
        {
            transform.position = position;
        }
    }

    private void EndLock()
    {
        if (changedBodySettings && body != null)
        {
            if (!body.isKinematic)
            {
                StopHorizontalVelocity();
            }

            body.constraints =
                originalConstraints;

            body.useGravity =
                originalUseGravity;
        }

        changedBodySettings = false;
    }

    private void StopHorizontalVelocity()
    {
        if (body == null ||
            body.isKinematic)
        {
            return;
        }

        Vector3 velocity = GetVelocity();

        velocity.x = 0f;
        velocity.z = 0f;

        SetVelocity(velocity);
    }

    private Vector3 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return body.linearVelocity;
#else
        return body.velocity;
#endif
    }

    private void SetVelocity(Vector3 velocity)
    {
#if UNITY_6000_0_OR_NEWER
        body.linearVelocity = velocity;
#else
        body.velocity = velocity;
#endif
    }

    private void OnDisable()
    {
        sources.Clear();

        EndLock();
    }
}