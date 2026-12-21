using UnityEngine;

[RequireComponent(typeof(GravityEnergy))]
[RequireComponent(typeof(GravityMovement))]
[RequireComponent(typeof(Health))]
public class PlayerGravityAbilities : MonoBehaviour
{
    [Header("References")]

    [Tooltip("Camera used for mouse aiming.")]
    [SerializeField] private Camera aimCamera;

    [Tooltip("Optional shield visual object.")]
    [SerializeField] private GameObject shieldVisual;


    [Header("Gravity Dash Settings")]

    [Tooltip("Key used to charge the gravity dash.")]
    [SerializeField] private KeyCode dashKey = KeyCode.LeftShift;

    [Tooltip("Energy charged per second.")]
    [SerializeField, Min(0.1f)]
    private float dashChargeRate = 15f;

    [Tooltip("Maximum energy consumed per dash.")]
    [SerializeField, Min(1f)]
    private float maxDashEnergy = 30f;

    [Tooltip("Minimum energy required to release a dash.")]
    [SerializeField, Min(0.1f)]
    private float minDashEnergy = 1f;

    [Tooltip("Dash distance gained per energy point.")]
    [SerializeField, Min(0.1f)]
    private float distancePerEnergy = 0.4f;

    [Tooltip("Movement speed during the gravity dash.")]
    [SerializeField, Min(0.1f)]
    private float dashSpeed = 14f;

    [Tooltip("World height of the mouse aiming plane.")]
    [SerializeField] private float aimHeight = 0.5f;


    [Header("Gravity Shield Settings")]

    [Tooltip("Key used to activate the shield.")]
    [SerializeField] private KeyCode shieldKey = KeyCode.Q;

    [Tooltip("Energy consumed when activating the shield.")]
    [SerializeField, Min(0f)]
    private float shieldEnergyCost = 25f;

    [Tooltip("Shield protection duration in seconds.")]
    [SerializeField, Min(0.1f)]
    private float shieldDuration = 3f;


    [Header("Healing Settings")]

    [Tooltip("Key used to restore health.")]
    [SerializeField] private KeyCode healKey = KeyCode.R;

    [Tooltip("Energy consumed when healing.")]
    [SerializeField, Min(0f)]
    private float healEnergyCost = 20f;

    [Tooltip("Health restored per activation.")]
    [SerializeField, Min(1)]
    private int healAmount = 30;


    [Header("Debug UI")]

    [Tooltip("Display temporary ability information.")]
    [SerializeField] private bool showDebugUI = true;


    private GravityEnergy gravityEnergy;
    private GravityMovement gravityMovement;
    private Health health;

    private bool isCharging;
    private float chargeTime;


    private void Awake()
    {
        gravityEnergy = GetComponent<GravityEnergy>();
        gravityMovement = GetComponent<GravityMovement>();
        health = GetComponent<Health>();

        if (aimCamera == null)
        {
            aimCamera = Camera.main;
        }

        if (shieldVisual != null)
        {
            shieldVisual.SetActive(false);
        }
    }


    private void Update()
    {
        if (health.IsDead)
        {
            ResetDashCharge();
            UpdateShieldVisual();
            return;
        }

        UpdateDash();

        if (Input.GetKeyDown(shieldKey))
        {
            TryActivateShield();
        }

        if (Input.GetKeyDown(healKey))
        {
            TryHeal();
        }

        UpdateShieldVisual();
    }


    // =========================
    // Gravity Dash
    // =========================

    private void UpdateDash()
    {
        if (Input.GetKeyDown(dashKey))
        {
            if (!gravityMovement.IsInWind &&
                gravityEnergy.CurrentEnergy >= minDashEnergy)
            {
                isCharging = true;
                chargeTime = 0f;
            }
        }

        if (!isCharging)
            return;

        // Cancel charging if another wind effect starts.
        if (gravityMovement.IsInWind)
        {
            ResetDashCharge();
            return;
        }

        if (Input.GetKey(dashKey))
        {
            float maxChargeTime =
                maxDashEnergy / dashChargeRate;

            chargeTime = Mathf.Min(
                chargeTime + Time.deltaTime,
                maxChargeTime
            );
        }

        if (Input.GetKeyUp(dashKey))
        {
            ReleaseDash();
            ResetDashCharge();
        }
        else if (!Input.GetKey(dashKey))
        {
            ResetDashCharge();
        }
    }


    private float GetDashEnergyCost()
    {
        float chargedEnergy = Mathf.Min(
            chargeTime * dashChargeRate,
            maxDashEnergy
        );

        return Mathf.Min(
            chargedEnergy,
            gravityEnergy.CurrentEnergy
        );
    }


    private void ReleaseDash()
    {
        float energyCost = GetDashEnergyCost();

        if (energyCost < minDashEnergy)
            return;

        Vector3 dashDirection = GetDashDirection();

        float dashDistance =
            energyCost * distancePerEnergy;

        float dashDuration =
            dashDistance / dashSpeed;

        // Reuse the existing wind movement system.
        bool dashStarted =
            gravityMovement.TryStartWind(
                dashDirection,
                dashSpeed,
                dashDuration
            );

        if (!dashStarted)
            return;

        // Consume energy after the dash successfully starts.
        gravityEnergy.ChangeEnergy(-energyCost);

        Debug.Log(
            $"Gravity dash activated. Energy cost: {energyCost:0.0}"
        );
    }


    private Vector3 GetDashDirection()
    {
        Vector3 origin = new Vector3(
            transform.position.x,
            aimHeight,
            transform.position.z
        );

        if (aimCamera != null)
        {
            Ray mouseRay = aimCamera.ScreenPointToRay(
                Input.mousePosition
            );

            Plane aimPlane = new Plane(
                Vector3.up,
                origin
            );

            if (aimPlane.Raycast(mouseRay, out float enter))
            {
                Vector3 mousePoint = mouseRay.GetPoint(enter);

                Vector3 direction = mousePoint - origin;

                direction.y = 0f;

                if (direction.sqrMagnitude > 0.0001f)
                {
                    return direction.normalized;
                }
            }
        }

        return transform.forward;
    }


    private void ResetDashCharge()
    {
        isCharging = false;
        chargeTime = 0f;
    }


    // =========================
    // Gravity Shield
    // =========================

    private void TryActivateShield()
    {
        if (health.IsShieldActive)
            return;

        if (gravityEnergy.CurrentEnergy < shieldEnergyCost)
        {
            Debug.Log("Not enough energy for gravity shield.");
            return;
        }

        bool activated =
            health.TryActivateShield(shieldDuration);

        if (!activated)
            return;

        gravityEnergy.ChangeEnergy(-shieldEnergyCost);
    }


    private void UpdateShieldVisual()
    {
        if (shieldVisual == null)
            return;

        bool shouldShow = health.IsShieldActive;

        if (shieldVisual.activeSelf != shouldShow)
        {
            shieldVisual.SetActive(shouldShow);
        }
    }


    // =========================
    // Healing
    // =========================

    private void TryHeal()
    {
        if (health.IsDead ||
            health.CurrentHealth >= health.MaxHealth)
        {
            Debug.Log("Healing is not available.");
            return;
        }

        if (gravityEnergy.CurrentEnergy < healEnergyCost)
        {
            Debug.Log("Not enough energy for healing.");
            return;
        }

        health.Heal(healAmount);

        gravityEnergy.ChangeEnergy(-healEnergyCost);

        Debug.Log("Gravity healing activated.");
    }


    // =========================
    // Temporary Debug UI
    // =========================

    private void OnGUI()
    {
        if (!showDebugUI)
            return;

        string shieldStatus = health.IsShieldActive
            ? $"Active: {health.ShieldRemainingTime:0.0}s"
            : "Inactive";

        GUI.Box(
            new Rect(10, 10, 300, 110),

            $"Health: {health.CurrentHealth}/{health.MaxHealth}\n" +

            $"Gravity Energy: {gravityEnergy.CurrentEnergy:0.0}/" +
            $"{gravityEnergy.MaxEnergy:0.0}\n" +

            $"[{dashKey}] Gravity Dash\n" +

            $"[{shieldKey}] Shield: {shieldStatus}\n" +

            $"[{healKey}] Heal: {healEnergyCost:0} Energy"
        );

        if (!isCharging)
            return;

        float chargedEnergy = GetDashEnergyCost();

        float expectedDistance =
            chargedEnergy * distancePerEnergy;

        GUI.Box(
            new Rect(10, 130, 300, 55),

            $"Gravity Dash Charging...\n" +

            $"Cost: {chargedEnergy:0.0} | " +

            $"Distance: {expectedDistance:0.0}m"
        );

        Rect bar = new Rect(10, 190, 300, 16);

        GUI.Box(bar, GUIContent.none);

        float progress = Mathf.Clamp01(
            chargedEnergy / maxDashEnergy
        );

        Color oldColor = GUI.color;

        GUI.color = new Color(0.2f, 0.8f, 1f);

        Rect fill = new Rect(
            bar.x + 2f,
            bar.y + 2f,
            (bar.width - 4f) * progress,
            bar.height - 4f
        );

        if (progress > 0f)
        {
            GUI.DrawTexture(
                fill,
                Texture2D.whiteTexture
            );
        }

        GUI.color = oldColor;
    }
}