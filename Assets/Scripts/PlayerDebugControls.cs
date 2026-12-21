using UnityEngine;

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(GravityEnergy))]
public class PlayerDebugControls : MonoBehaviour
{
    [Header("Debug Settings")]

    [Tooltip("Energy added or removed per key press.")]
    [SerializeField] private float energyStep = 10f;

    [Tooltip("Health added or removed per key press.")]
    [SerializeField] private int healthStep = 20;

    private Health health;
    private GravityEnergy gravityEnergy;

    private void Awake()
    {
        health = GetComponent<Health>();
        gravityEnergy = GetComponent<GravityEnergy>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G))
        {
            gravityEnergy.ChangeEnergy(energyStep);
        }

        if (Input.GetKeyDown(KeyCode.H))
        {
            gravityEnergy.ChangeEnergy(-energyStep);
        }

        if (Input.GetKeyDown(KeyCode.K))
        {
            health.TakeDamage(healthStep);
        }

        if (Input.GetKeyDown(KeyCode.L))
        {
            health.Heal(healthStep);
        }
    }
}