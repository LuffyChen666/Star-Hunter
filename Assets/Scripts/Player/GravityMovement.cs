using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(GravityEnergy))]
public class GravityMovement : MonoBehaviour
{
    [Header("Movement Speed")]
    [SerializeField] private float floatingSpeed = 3f;
    [SerializeField] private float walkingSpeed = 7f;

    [Header("Movement Acceleration")]
    [SerializeField] private float floatingAcceleration = 1.5f;
    [SerializeField] private float walkingAcceleration = 55f;

    [Header("Movement Deceleration")]
    [SerializeField] private float floatingDeceleration = 0.25f;
    [SerializeField] private float walkingDeceleration = 75f;

    [Header("Hover Settings")]
    [SerializeField] private float hoverHeight = 0.8f;
    [SerializeField] private float hoverSpring = 65f;
    [SerializeField] private float hoverDamping = 16f;
    [SerializeField] private float groundProbeExtra = 1f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Gravity Transition")]
    [SerializeField] private float transitionSpeed = 1.5f;

    [Header("Wind Exit Settings")]
    [SerializeField] private float windExitSpeed = 1.5f;
    [SerializeField] private float windExitDeceleration = 25f;

    private Rigidbody rb;
    private GravityEnergy gravityEnergy;
    private Collider playerCollider;

    private Vector3 moveInput;
    private float currentGravity;

    // Wind priority: higher values have higher priority.
    private enum WindSource
    {
        None = 0,
        PlayerAbility = 1,
        Scene = 2,
        Edge = 3
    }

    private WindSource activeWindSource = WindSource.None;

    private Vector3 windDirection;
    private float activeWindSpeed;
    private float windTimeRemaining;

    public bool IsInWind =>
        activeWindSource != WindSource.None;

    public bool IsInSceneWind =>
        activeWindSource == WindSource.Scene ||
        activeWindSource == WindSource.Edge;

    public bool IsInEdgeWind =>
        activeWindSource == WindSource.Edge;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        gravityEnergy = GetComponent<GravityEnergy>();
        playerCollider = GetComponent<Collider>();

        if (playerCollider == null)
        {
            playerCollider = GetComponentInChildren<Collider>();
        }

        rb.useGravity = true;
        rb.freezeRotation = true;
    }

    private void Update()
    {
        float horizontal =
            Input.GetAxisRaw("Horizontal");

        float vertical =
            Input.GetAxisRaw("Vertical");

        moveInput = new Vector3(
            horizontal,
            0f,
            vertical
        );

        moveInput = Vector3.ClampMagnitude(
            moveInput,
            1f
        );
    }

    private void FixedUpdate()
    {
        UpdateGravityState();

        if (IsInWind)
        {
            ApplyWindMovement();
        }
        else
        {
            ApplyHorizontalMovement();
        }

        ApplyHover();
    }

    private void UpdateGravityState()
    {
        currentGravity = Mathf.MoveTowards(
            currentGravity,
            gravityEnergy.NormalizedEnergy,
            transitionSpeed * Time.fixedDeltaTime
        );
    }

    private void ApplyHorizontalMovement()
    {
        float gravityFactor =
            currentGravity *
            currentGravity *
            currentGravity;

        float currentSpeed = Mathf.Lerp(
            floatingSpeed,
            walkingSpeed,
            currentGravity
        );

        float acceleration = Mathf.Lerp(
            floatingAcceleration,
            walkingAcceleration,
            gravityFactor
        );

        float deceleration = Mathf.Lerp(
            floatingDeceleration,
            walkingDeceleration,
            gravityFactor
        );

        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        Vector3 targetVelocity =
            moveInput * currentSpeed;

        float changeRate =
            moveInput.sqrMagnitude > 0.01f
            ? acceleration
            : deceleration;

        Vector3 nextVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            changeRate * Time.fixedDeltaTime
        );

        rb.AddForce(
            nextVelocity - horizontalVelocity,
            ForceMode.VelocityChange
        );
    }

    private void ApplyHover()
    {
        if (playerCollider == null)
            return;

        float targetHoverHeight = Mathf.Lerp(
            hoverHeight,
            0f,
            currentGravity
        );

        if (targetHoverHeight <= 0.001f)
            return;

        Bounds bounds = playerCollider.bounds;

        float rayDistance =
            bounds.extents.y +
            hoverHeight +
            groundProbeExtra;

        if (Physics.Raycast(
            bounds.center,
            Vector3.down,
            out RaycastHit hit,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore))
        {
            float distanceToGround =
                hit.distance - bounds.extents.y;

            float heightError =
                targetHoverHeight - distanceToGround;

            float verticalVelocity = GetVelocity().y;

            float acceleration =
                -Physics.gravity.y +
                heightError * hoverSpring -
                verticalVelocity * hoverDamping;

            float hoverFade = Mathf.Clamp01(
                targetHoverHeight / 0.05f
            );

            acceleration = Mathf.Clamp(
                acceleration,
                0f,
                50f
            );

            rb.AddForce(
                Vector3.up * acceleration * hoverFade,
                ForceMode.Acceleration
            );
        }
    }

    // Player's active wind ability.
    public bool TryStartWind(
        Vector3 direction,
        float speed,
        float duration)
    {
        return TryStartWindWithPriority(
            direction,
            speed,
            duration,
            WindSource.PlayerAbility
        );
    }

    // Normal scene wind or edge wind.
    public bool TryStartSceneWind(
        Vector3 direction,
        float speed,
        float duration,
        bool isEdgeWind = false)
    {
        WindSource source = isEdgeWind
            ? WindSource.Edge
            : WindSource.Scene;

        return TryStartWindWithPriority(
            direction,
            speed,
            duration,
            source
        );
    }

    // Check the priority before activating a wind.
    private bool TryStartWindWithPriority(
        Vector3 direction,
        float speed,
        float duration,
        WindSource incomingSource)
    {
        if (!isActiveAndEnabled)
            return false;

        // Lower or equal priority winds cannot interrupt.
        if ((int)incomingSource <= (int)activeWindSource)
            return false;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return false;

        if (speed <= 0f || duration <= 0f)
            return false;

        if (IsInWind)
        {
            Debug.Log(
                activeWindSource +
                " interrupted by " +
                incomingSource
            );
        }

        // Replace the current wind immediately.
        windDirection = direction.normalized;
        activeWindSpeed = speed;
        windTimeRemaining = duration;
        activeWindSource = incomingSource;

        return true;
    }

    private void ApplyWindMovement()
    {
        if (windTimeRemaining <= 0f)
        {
            FinishWindMovement();
            return;
        }

        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        Vector3 targetWindVelocity =
            windDirection * activeWindSpeed;

        rb.AddForce(
            targetWindVelocity - horizontalVelocity,
            ForceMode.VelocityChange
        );

        windTimeRemaining -= Time.fixedDeltaTime;
    }

    // Gradually reduce wind velocity instead of stopping immediately.
    private void FinishWindMovement()
    {
        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        float targetExitSpeed = Mathf.Lerp(
            windExitSpeed,
            0f,
            currentGravity
        );

        targetExitSpeed = Mathf.Min(
            horizontalVelocity.magnitude,
            targetExitSpeed
        );

        Vector3 targetVelocity =
            horizontalVelocity.normalized *
            targetExitSpeed;

        Vector3 nextVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            Mathf.Max(0.01f, windExitDeceleration) *
            Time.fixedDeltaTime
        );

        rb.AddForce(
            nextVelocity - horizontalVelocity,
            ForceMode.VelocityChange
        );

        if (Vector3.Distance(
            nextVelocity,
            targetVelocity) < 0.01f)
        {
            activeWindSource = WindSource.None;
        }
    }

    private Vector3 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }
}