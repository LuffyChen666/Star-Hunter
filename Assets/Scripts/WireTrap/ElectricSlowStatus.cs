using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ElectricSlowStatus : MonoBehaviour
{
    private readonly Dictionary<Object, float> slowSources =
        new Dictionary<Object, float>();

    public float SpeedMultiplier
    {
        get
        {
            float multiplier = 1f;

            foreach (float value in slowSources.Values)
            {
                multiplier = Mathf.Min(multiplier, value);
            }

            return multiplier;
        }
    }

    public void SetSlow(Object source, float multiplier)
    {
        if (source == null)
            return;

        slowSources[source] = Mathf.Clamp01(multiplier);
    }

    public void RemoveSlow(Object source)
    {
        slowSources.Remove(source);
    }

    public static float GetMultiplier(GameObject target)
    {
        if (target == null)
            return 1f;

        ElectricSlowStatus status =
            target.GetComponent<ElectricSlowStatus>();

        return status != null && status.isActiveAndEnabled
            ? status.SpeedMultiplier
            : 1f;
    }

    // Reduce excessive horizontal momentum without changing vertical motion.
    public static Vector3 LimitHorizontalSpeed(
        Vector3 velocity,
        float slowedSpeed,
        float multiplier)
    {
        if (multiplier >= 1f ||
            velocity.sqrMagnitude <= slowedSpeed * slowedSpeed)
        {
            return velocity;
        }

        Vector3 targetVelocity =
            velocity.normalized * slowedSpeed;

        return Vector3.MoveTowards(
            velocity,
            targetVelocity,
            25f * Time.fixedDeltaTime
        );
    }
}