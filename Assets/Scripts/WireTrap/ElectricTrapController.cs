using UnityEngine;

[DisallowMultipleComponent]
public class ElectricTrapController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GravityEnergy playerEnergy;
    [SerializeField] private ElectricTrapArea electricArea;

    [Header("Energy Transfer")]
    [SerializeField] private KeyCode transferKey = KeyCode.F;

    [SerializeField, Min(0.1f)]
    private float interactionDistance = 2f;

    [SerializeField, Min(0.1f)]
    private float requiredEnergy = 25f;

    [SerializeField, Min(0.1f)]
    private float transferRate = 25f;

    [Header("Trap Duration")]
    [SerializeField, Min(0.1f)]
    private float activeDuration = 8f;

    [Header("Debug UI")]
    [SerializeField] private bool showDebugUI = true;

    private float storedEnergy;

    public float StoredEnergy => storedEnergy;

    private bool IsPlayerNearby()
    {
        if (playerEnergy == null ||
            !playerEnergy.isActiveAndEnabled)
        {
            return false;
        }

        Health health = playerEnergy.GetComponent<Health>();

        if (health != null && health.IsDead)
            return false;

        Vector3 offset =
            playerEnergy.transform.position - transform.position;

        // Use horizontal distance so hovering does not block interaction.
        offset.y = 0f;

        return offset.sqrMagnitude <=
            interactionDistance * interactionDistance;
    }

    private void Update()
    {
        if (electricArea == null ||
            !electricArea.isActiveAndEnabled ||
            electricArea.IsActive ||
            !IsPlayerNearby() ||
            !Input.GetKey(transferKey))
        {
            return;
        }

        float remainingEnergy = Mathf.Max(
            0f,
            requiredEnergy - storedEnergy
        );

        float transferAmount = Mathf.Min(
            remainingEnergy,
            Mathf.Min(
                playerEnergy.CurrentEnergy,
                transferRate * Time.deltaTime
            )
        );

        if (transferAmount > 0f)
        {
            playerEnergy.ChangeEnergy(-transferAmount);
            storedEnergy += transferAmount;
        }

        if (storedEnergy >= requiredEnergy - 0.0001f)
        {
            if (electricArea.Activate(activeDuration))
            {
                storedEnergy = 0f;

                Debug.Log("Electric trap activated.", this);
            }
        }
    }

    private void OnGUI()
    {
        if (!showDebugUI || electricArea == null ||
            !IsPlayerNearby())
        {
            return;
        }

        string message;

        if (electricArea.IsActive)
        {
            message = $"Electric trap active: " +
                $"{electricArea.RemainingTime:0.0}s";
        }
        else
        {
            message = $"Hold [{transferKey}] to transfer energy\n" +
                $"Charge: {storedEnergy:0.0}/{requiredEnergy:0.0}\n" +
                $"Available energy: {playerEnergy.CurrentEnergy:0.0}";
        }

        GUI.Box(
            new Rect(10f, Screen.height - 100f, 320f, 85f),
            message
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionDistance
        );
    }
}