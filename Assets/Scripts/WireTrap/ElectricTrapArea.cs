using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
[DisallowMultipleComponent]
public class ElectricTrapArea : MonoBehaviour
{
    [Header("Damage Settings")]
    [SerializeField, Min(0f)] private float damagePerSecond = 10f;

    [Header("Slow Settings")]
    [Tooltip("0.65 means 65% of normal movement speed.")]
    [SerializeField, Range(0.1f, 1f)]
    private float speedMultiplier = 0.65f;

    [Header("Detection")]
    [SerializeField] private LayerMask targetLayers = ~0;

    [Header("Visuals")]
    [Tooltip("A child object displayed only while the trap is powered.")]
    [SerializeField] private GameObject activeVisual;

    private BoxCollider areaCollider;
    private float remainingTime;

    private class TargetState
    {
        public ElectricSlowStatus slow;
        public float pendingDamage;
    }

    private readonly Dictionary<MonoBehaviour, TargetState> targets =
        new Dictionary<MonoBehaviour, TargetState>();

    private readonly HashSet<MonoBehaviour> detectedTargets =
        new HashSet<MonoBehaviour>();

    private readonly List<MonoBehaviour> removedTargets =
        new List<MonoBehaviour>();

    public bool IsActive => remainingTime > 0f;

    public float RemainingTime => remainingTime;

    private void Awake()
    {
        areaCollider = GetComponent<BoxCollider>();
        areaCollider.isTrigger = true;

        if (activeVisual != null &&
            (activeVisual == gameObject ||
             !activeVisual.transform.IsChildOf(transform)))
        {
            Debug.LogError("Active Visual must be a child object.", this);
            activeVisual = null;
        }

        SetVisual(false);
    }

    public bool Activate(float duration)
    {
        if (!isActiveAndEnabled || IsActive || duration <= 0f)
            return false;

        remainingTime = duration;
        SetVisual(true);

        return true;
    }

    private void FixedUpdate()
    {
        if (!IsActive)
            return;

        float step = Mathf.Min(
            Time.fixedDeltaTime,
            remainingTime
        );

        UpdateTargets(step);

        remainingTime = Mathf.Max(
            0f,
            remainingTime - step
        );

        if (remainingTime <= 0f)
        {
            Deactivate();
        }
    }

    private void UpdateTargets(float step)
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
            transform.TransformPoint(areaCollider.center),
            halfExtents,
            transform.rotation,
            targetLayers,
            QueryTriggerInteraction.Ignore
        );

        detectedTargets.Clear();

        foreach (Collider hit in hits)
        {
            MonoBehaviour target = FindLivingTarget(hit);

            if (target == null || !detectedTargets.Add(target))
                continue;

            if (!targets.TryGetValue(target, out TargetState state))
            {
                ElectricSlowStatus slow =
                    target.GetComponent<ElectricSlowStatus>();

                if (slow == null)
                {
                    slow = target.gameObject
                        .AddComponent<ElectricSlowStatus>();
                }

                state = new TargetState { slow = slow };

                targets.Add(target, state);
            }

            if (state.slow != null)
            {
                state.slow.SetSlow(this, speedMultiplier);
            }

            state.pendingDamage += damagePerSecond * step;

            int damage = Mathf.FloorToInt(
                state.pendingDamage + 0.0001f
            );

            if (damage > 0)
            {
                state.pendingDamage = Mathf.Max(
                    0f,
                    state.pendingDamage - damage
                );

                DealDamage(target, damage);
            }
        }

        removedTargets.Clear();

        foreach (var pair in targets)
        {
            if (pair.Key == null ||
                !detectedTargets.Contains(pair.Key))
            {
                if (pair.Value.slow != null)
                {
                    pair.Value.slow.RemoveSlow(this);
                }

                removedTargets.Add(pair.Key);
            }
        }

        foreach (MonoBehaviour target in removedTargets)
        {
            targets.Remove(target);
        }
    }

    private MonoBehaviour FindLivingTarget(Collider hit)
    {
        EnemyHealth enemy =
            hit.GetComponentInParent<EnemyHealth>();

        if (enemy != null)
        {
            return enemy.IsDead ? null : enemy;
        }

        Health player =
            hit.GetComponentInParent<Health>();

        if (player != null && !player.IsDead)
        {
            return player;
        }

        return null;
    }

    private void DealDamage(MonoBehaviour target, int damage)
    {
        if (target is EnemyHealth enemy && !enemy.IsDead)
        {
            enemy.TakeDamage(damage);
        }
        else if (target is Health player && !player.IsDead)
        {
            player.TakeDamage(damage);
        }
    }

    public void Deactivate()
    {
        remainingTime = 0f;

        foreach (TargetState state in targets.Values)
        {
            if (state.slow != null)
            {
                state.slow.RemoveSlow(this);
            }
        }

        targets.Clear();
        detectedTargets.Clear();
        removedTargets.Clear();

        SetVisual(false);
    }

    private void SetVisual(bool visible)
    {
        if (activeVisual != null)
        {
            activeVisual.SetActive(visible);
        }
    }

    private void OnDisable()
    {
        Deactivate();
    }
}