using UnityEngine;

public class GravityEnergy : MonoBehaviour
{
    [Header("Gravity Energy Settings")]

    [SerializeField, Min(1f)]
    [Tooltip("Maximum gravity energy.")]
    private float maxEnergy = 100f;

    [SerializeField]
    private float currentEnergy = 0f;

    public float MaxEnergy => maxEnergy;
    public float CurrentEnergy => currentEnergy;

    public float NormalizedEnergy =>
        currentEnergy / maxEnergy;

    private void Awake()
    {
        currentEnergy = 0f;
    }

    public void ChangeEnergy(float amount)
    {
        currentEnergy = Mathf.Clamp(
            currentEnergy + amount,
            0f,
            maxEnergy
        );
    }
}