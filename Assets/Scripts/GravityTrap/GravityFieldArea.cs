using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class GravityFieldArea : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField, Min(0.1f)]
    private float formationDuration = 5f;

    [SerializeField, Min(0.1f)]
    private float activeDuration = 10f;

    [Header("Gravity")]
    [SerializeField, Min(0f)]
    private float extraGravity = 65f;

    [SerializeField, Min(0.1f)]
    private float maxFallSpeed = 8f;

    [SerializeField] private LayerMask groundLayers;

    [Header("Detection")]
    [SerializeField] private LayerMask targetLayers = ~0;

    [Header("Visuals")]
    [SerializeField] private GameObject formationVisual;
    [SerializeField] private GameObject activeVisual;

    private enum FieldState
    {
        Idle,
        Forming,
        Active
    }

    private FieldState state;
    private float remainingTime;
    private BoxCollider areaCollider;

    private readonly HashSet<GravityFieldLock> lockedTargets =
        new HashSet<GravityFieldLock>();

    public bool IsIdle => state == FieldState.Idle;
    public bool IsForming => state == FieldState.Forming;
    public bool IsActive => state == FieldState.Active;

    public float RemainingTime => remainingTime;

    public float ExtraGravity => extraGravity;
    public float MaxFallSpeed => maxFallSpeed;
    public LayerMask GroundLayers => groundLayers;

    private void Awake()
    {
        areaCollider = GetComponent<BoxCollider>();
        areaCollider.isTrigger = true;

        UpdateVisuals();
    }

    public bool TryBeginFormation()
    {
        if (!isActiveAndEnabled || !IsIdle)
            return false;

        state = FieldState.Forming;

        remainingTime = Mathf.Max(
            0.1f,
            formationDuration
        );

        UpdateVisuals();

        return true;
    }

    private void FixedUpdate()
    {
        if (IsIdle)
            return;

        remainingTime = Mathf.Max(
            0f,
            remainingTime - Time.fixedDeltaTime
        );

        if (IsForming)
        {
            if (remainingTime <= 0f)
            {
                state = FieldState.Active;

                remainingTime = Mathf.Max(
                    0.1f,
                    activeDuration
                );

                UpdateVisuals();
                CaptureTargets();
            }

            return;
        }

        if (remainingTime <= 0f)
        {
            Deactivate();
            return;
        }

        CaptureTargets();
    }

    private void CaptureTargets()
    {
        Vector3 scale = transform.lossyScale;

        Vector3 halfExtents = Vector3.Scale(
            areaCollider.size * 0.5f,

            new Vector3(
                Mathf.Abs(scale.x),
                Mathf.Abs(scale.y),
                Mathf.Abs(scale.z)
            )
        );

        Collider[] hits = Physics.OverlapBox(
            transform.TransformPoint(
                areaCollider.center
            ),
            halfExtents,
            transform.rotation,
            targetLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider hit in hits)
        {
            MonoBehaviour target =
                FindLivingTarget(hit);

            if (target == null)
                continue;

            GravityFieldLock fieldLock =
                target.GetComponent<GravityFieldLock>();

            if (fieldLock == null)
            {
                fieldLock =
                    target.gameObject
                    .AddComponent<GravityFieldLock>();
            }

            if (fieldLock.AddSource(this))
            {
                lockedTargets.Add(fieldLock);
            }
        }
    }

    private MonoBehaviour FindLivingTarget(Collider hit)
    {
        EnemyHealth enemy =
            hit.GetComponentInParent<EnemyHealth>();

        if (enemy != null)
            return enemy.IsDead ? null : enemy;

        Health player =
            hit.GetComponentInParent<Health>();

        if (player != null && !player.IsDead)
            return player;

        return null;
    }

    public void Deactivate()
    {
        state = FieldState.Idle;
        remainingTime = 0f;

        foreach (GravityFieldLock fieldLock in lockedTargets)
        {
            if (fieldLock != null)
            {
                fieldLock.RemoveSource(this);
            }
        }

        lockedTargets.Clear();

        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        SetVisual(
            formationVisual,
            IsForming
        );

        SetVisual(
            activeVisual,
            IsActive
        );
    }

    private void SetVisual(
        GameObject visual,
        bool visible)
    {
        if (visual != null &&
            visual != gameObject &&
            visual.transform.IsChildOf(transform))
        {
            visual.SetActive(visible);
        }
    }

    private void OnDisable()
    {
        Deactivate();
    }
}