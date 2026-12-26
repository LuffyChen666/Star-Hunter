using UnityEngine;

[DisallowMultipleComponent]
public class GravityFieldController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GravityEnergy playerEnergy;
    [SerializeField] private GravityFieldArea gravityArea;

    [Header("Interaction")]
    [SerializeField] private KeyCode activationKey = KeyCode.G;

    [SerializeField, Min(0.1f)]
    private float interactionDistance = 2f;

    [Header("Energy")]
    [SerializeField] private bool requireFullEnergy = true;

    [SerializeField, Min(0.1f)]
    private float minimumEnergy = 1f;

    [Header("Debug UI")]
    [SerializeField] private bool showDebugUI = true;

    private bool IsPlayerNearby()
    {
        if (playerEnergy == null ||
            !playerEnergy.isActiveAndEnabled)
        {
            return false;
        }

        Health health =
            playerEnergy.GetComponent<Health>();

        if (health != null && health.IsDead)
            return false;

        Vector3 offset =
            playerEnergy.transform.position -
            transform.position;

        offset.y = 0f;

        return offset.sqrMagnitude <=
            interactionDistance * interactionDistance;
    }

    private bool HasRequiredEnergy()
    {
        if (playerEnergy == null)
            return false;

        float required = requireFullEnergy
            ? playerEnergy.MaxEnergy
            : minimumEnergy;

        return playerEnergy.CurrentEnergy >= required - 0.0001f &&
            playerEnergy.CurrentEnergy > 0f;
    }

    private void Update()
    {
        if (gravityArea == null ||
            !gravityArea.IsIdle ||
            !IsPlayerNearby() ||
            !Input.GetKeyDown(activationKey) ||
            GravityFieldLock.IsMovementLocked(playerEnergy.gameObject) ||
            !HasRequiredEnergy())
        {
            return;
        }

        float energyCost =
            playerEnergy.CurrentEnergy;

        if (gravityArea.TryBeginFormation())
        {
            playerEnergy.ChangeEnergy(-energyCost);
        }
    }

    private void OnGUI()
    {
        if (!showDebugUI ||
            gravityArea == null ||
            !IsPlayerNearby())
        {
            return;
        }

        string message;

        if (gravityArea.IsForming)
        {
            message =
                $"Gravity field forming: " +
                $"{gravityArea.RemainingTime:0.0}s";
        }
        else if (gravityArea.IsActive)
        {
            message =
                $"Gravity field active: " +
                $"{gravityArea.RemainingTime:0.0}s";
        }
        else
        {
            message =
                $"[{activationKey}] Activate gravity field\n" +
                $"Energy: {playerEnergy.CurrentEnergy:0.0}/" +
                $"{playerEnergy.MaxEnergy:0.0}\n" +
                (HasRequiredEnergy()
                    ? "Ready - consumes all current energy"
                    : "Not enough energy");
        }

        GUI.Box(
            new Rect(
                Screen.width - 330f,
                Screen.height - 100f,
                320f,
                85f
            ),
            message
        );
    }
}