using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(GravityEnergy))]
public class GravityMovement : MonoBehaviour
{
    [Header("Movement Speed")]
    [SerializeField] private float floatingSpeed = 15f;
    [SerializeField] private float walkingSpeed = 9f;

    [Header("Movement Acceleration")]
    [SerializeField] private float floatingAcceleration = 8f;
    [SerializeField] private float walkingAcceleration = 30f;

    [Header("Movement Deceleration")]
    [SerializeField] private float floatingDeceleration = 0.08f;
    [SerializeField] private float walkingDeceleration = 10f;

    [Header("Steering Control")]

    [SerializeField, Range(0f, 1f)]
    private float floatingSteeringControl = 0.12f;

    [SerializeField, Min(1f)]
    private float gravityResponsePower = 3f;

    [Header("Hover Settings")]
    [SerializeField] private float hoverHeight = 0.8f;
    [SerializeField] private float hoverSpring = 65f;
    [SerializeField] private float hoverDamping = 16f;
    [SerializeField] private float groundProbeExtra = 1f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Gravity Transition")]
    [SerializeField] private float transitionSpeed = 1.5f;

    [Header("Wind Exit Settings")]

    [Tooltip("Residual wind speed ratio at zero energy.")]
    [SerializeField, Range(0f, 1f)]
    private float lowEnergyExitSpeedRatio = 0.55f;

    [Tooltip("Residual wind speed ratio at full energy.")]
    [SerializeField, Range(0f, 1f)]
    private float highEnergyExitSpeedRatio = 0.08f;

    [Tooltip("Wind deceleration at zero energy.")]
    [SerializeField, Min(0.1f)]
    private float lowEnergyWindDeceleration = 8f;

    [Tooltip("Wind deceleration at full energy.")]
    [SerializeField, Min(0.1f)]
    private float highEnergyWindDeceleration = 35f;

    [Header("Enemy Wind Recovery")]

    [SerializeField, Min(0.01f)]
    private float knockbackRecoveryDuration = 0.35f;

    [SerializeField, Min(0.1f)]
    private float knockbackRecoverySpeed = 4f;

    [SerializeField, Min(0.1f)]
    private float knockbackRecoveryAcceleration = 30f;

    [Header("Wall Recovery")]

    [Tooltip("Duration of movement recovery after hitting a wall.")]
    [SerializeField, Min(0f)]
    private float wallRecoveryDuration = 0.15f;

    [Tooltip("Minimum wind alignment required to stop against a wall.")]
    [SerializeField, Range(0f, 1f)]
    private float wallCollisionThreshold = 0.3f;


    private Rigidbody rb;
    private GravityEnergy gravityEnergy;
    private Collider playerCollider;

    private Vector3 moveInput;
    private float currentGravity;


    // Enemy wind knockback state.

    private bool isUnderEnemyWindKnockback;
    private Vector3 enemyWindDirection;
    private float enemyWindSpeed;
    private float enemyWindTimeRemaining;


    // Enemy wind recovery state.

    private bool isRecoveringFromEnemyWind;
    private float enemyWindRecoveryRemaining;


    // Wind priority.

    private enum WindSource
    {
        None = 0,
        PlayerAbility = 1,
        Scene = 2,
        Rebound = 3,
        Edge = 4
    }

    private WindSource activeWindSource = WindSource.None;

    private Vector3 windDirection;
    private float activeWindSpeed;
    private float windTimeRemaining;


    // Wind exit state.

    private bool isWindExiting;
    private Vector3 windExitDirection;
    private float windExitTargetSpeed;
    private float currentWindExitDeceleration;


    // Wall recovery state.

    private Vector3 wallRecoveryNormal;
    private float wallRecoveryRemaining;


    public bool IsInWind =>
        activeWindSource != WindSource.None;

    public bool IsInSceneWind =>
        activeWindSource == WindSource.Scene ||
        activeWindSource == WindSource.Rebound ||
        activeWindSource == WindSource.Edge;

    public bool IsInEdgeWind =>
        activeWindSource == WindSource.Edge;

    public bool IsUnderEnemyWindKnockback =>
        isUnderEnemyWindKnockback;

    public bool IsRecoveringFromEnemyWind =>
        isRecoveringFromEnemyWind;


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        gravityEnergy = GetComponent<GravityEnergy>();

        playerCollider = GetComponent<Collider>();

        if (playerCollider == null)
        {
            playerCollider =
                GetComponentInChildren<Collider>();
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

        // Strong gravity overrides movement, wind and hovering.

        if (GravityFieldLock.IsMovementLocked(gameObject))
        {
            ClearMovementForGravityField();
            return;
        }

        if (IsInWind)
        {
            ApplyWindMovement();
        }
        else if (isUnderEnemyWindKnockback)
        {
            ApplyEnemyWindMovement();
        }
        else if (isRecoveringFromEnemyWind)
        {
            ApplyEnemyWindRecovery();
        }
        else
        {
            ApplyHorizontalMovement();
        }

        ApplyHover();
    }


    // =========================
    // Strong Gravity Field
    // =========================

    private void ClearMovementForGravityField()
    {
        activeWindSource = WindSource.None;

        windDirection = Vector3.zero;
        activeWindSpeed = 0f;
        windTimeRemaining = 0f;

        isWindExiting = false;

        windExitDirection = Vector3.zero;
        windExitTargetSpeed = 0f;
        currentWindExitDeceleration = 0f;

        wallRecoveryNormal = Vector3.zero;
        wallRecoveryRemaining = 0f;

        ClearEnemyWindKnockback();
    }


    // =========================
    // Gravity State
    // =========================

    private void UpdateGravityState()
    {
        float targetGravity = Mathf.Clamp01(
            gravityEnergy.NormalizedEnergy
        );

        currentGravity = Mathf.MoveTowards(
            currentGravity,
            targetGravity,
            transitionSpeed * Time.fixedDeltaTime
        );
    }


    // =========================
    // Normal Horizontal Movement
    // =========================

    private void ApplyHorizontalMovement()
    {
        float gravityFactor = Mathf.Pow(
            currentGravity,
            gravityResponsePower
        );

        float currentSpeed = Mathf.Lerp(
            floatingSpeed,
            walkingSpeed,
            currentGravity
        );


        // Electric fields reduce normal movement speed only.

        float electricSlowMultiplier =
            ElectricSlowStatus.GetMultiplier(gameObject);

        currentSpeed *= electricSlowMultiplier;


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

        float steeringControl = Mathf.Lerp(
            floatingSteeringControl,
            1f,
            gravityFactor
        );

        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        Vector3 effectiveMoveInput = moveInput;


        // Remove movement input directed into a wall.

        if (wallRecoveryRemaining > 0f)
        {
            float intoWall = Vector3.Dot(
                effectiveMoveInput,
                -wallRecoveryNormal
            );

            if (intoWall > 0f)
            {
                effectiveMoveInput +=
                    wallRecoveryNormal * intoWall;
            }

            effectiveMoveInput = Vector3.ClampMagnitude(
                effectiveMoveInput,
                1f
            );

            wallRecoveryRemaining = Mathf.Max(
                0f,
                wallRecoveryRemaining -
                Time.fixedDeltaTime
            );
        }


        Vector3 nextVelocity;

        if (effectiveMoveInput.sqrMagnitude > 0.01f)
        {
            float directionControl = 1f;

            if (horizontalVelocity.sqrMagnitude > 0.04f)
            {
                float alignment = Vector3.Dot(
                    horizontalVelocity.normalized,
                    effectiveMoveInput.normalized
                );

                float steeringFactor = Mathf.InverseLerp(
                    -0.25f,
                    0.85f,
                    alignment
                );

                directionControl = Mathf.Lerp(
                    steeringControl,
                    1f,
                    steeringFactor
                );
            }

            float effectiveAcceleration =
                acceleration * directionControl;

            Vector3 targetVelocity =
                effectiveMoveInput * currentSpeed;

            nextVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                targetVelocity,
                effectiveAcceleration *
                Time.fixedDeltaTime
            );
        }
        else
        {
            nextVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                Vector3.zero,
                deceleration * Time.fixedDeltaTime
            );
        }


        // Reduce excessive drifting momentum while electrically slowed.

        nextVelocity =
            ElectricSlowStatus.LimitHorizontalSpeed(
                nextVelocity,
                currentSpeed,
                electricSlowMultiplier
            );

        rb.AddForce(
            nextVelocity - horizontalVelocity,
            ForceMode.VelocityChange
        );
    }


    // =========================
    // Hover System
    // =========================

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

            float verticalVelocity =
                GetVelocity().y;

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


    // =========================
    // Player Wind Activation
    // =========================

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


    // =========================
    // Scene and Edge Wind
    // =========================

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


    // =========================
    // Rebound Board Activation
    // =========================

    public bool TryStartReboundWind(
        Vector3 direction,
        float speed,
        float duration)
    {
        if (!TryStartWindWithPriority(
            direction,
            speed,
            duration,
            WindSource.Rebound))
        {
            return false;
        }

        // A physical rebound replaces the previous knockback movement.

        ClearEnemyWindKnockback();

        // Remove previous wall recovery restrictions.

        wallRecoveryNormal = Vector3.zero;
        wallRecoveryRemaining = 0f;

        return true;
    }


    // =========================
    // Wind Priority
    // =========================

    private bool TryStartWindWithPriority(
        Vector3 direction,
        float speed,
        float duration,
        WindSource incomingSource)
    {
        if (!isActiveAndEnabled ||
            GravityFieldLock.IsMovementLocked(gameObject))
        {
            return false;
        }


        // Lower priority wind cannot interrupt higher priority wind.

        if ((int)incomingSource < (int)activeWindSource)
            return false;


        // Another rebound board may redirect an active rebound.

        if (incomingSource == activeWindSource &&
            incomingSource != WindSource.Rebound)
        {
            return false;
        }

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


        // Only player active wind can cancel enemy knockback here.

        if (incomingSource == WindSource.PlayerAbility)
        {
            ClearEnemyWindKnockback();
        }


        isWindExiting = false;

        windDirection = direction.normalized;

        activeWindSpeed = speed;
        windTimeRemaining = duration;

        activeWindSource = incomingSource;

        return true;
    }


    // =========================
    // Enemy Wind Knockback
    // =========================

    public bool ApplyEnemyWindKnockback(
        Vector3 direction,
        float speed,
        float duration)
    {
        if (!isActiveAndEnabled ||
            IsInWind ||
            GravityFieldLock.IsMovementLocked(gameObject))
        {
            return false;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return false;

        if (speed <= 0f || duration <= 0f)
            return false;

        isRecoveringFromEnemyWind = false;
        enemyWindRecoveryRemaining = 0f;

        enemyWindDirection = direction.normalized;

        enemyWindSpeed = speed;
        enemyWindTimeRemaining = duration;

        isUnderEnemyWindKnockback = true;

        Debug.Log(
            "Enemy wind knockback started. Speed: " +
            enemyWindSpeed.ToString("0.00") +
            ", Duration: " +
            enemyWindTimeRemaining.ToString("0.00")
        );

        return true;
    }


    private void ApplyEnemyWindMovement()
    {
        if (enemyWindTimeRemaining <= 0f)
        {
            FinishEnemyWindKnockback();
            return;
        }

        Vector3 velocity = GetVelocity();

        velocity.x =
            enemyWindDirection.x * enemyWindSpeed;

        velocity.z =
            enemyWindDirection.z * enemyWindSpeed;

        SetVelocity(velocity);

        enemyWindTimeRemaining -= Time.fixedDeltaTime;

        if (enemyWindTimeRemaining <= 0f)
        {
            FinishEnemyWindKnockback();
        }
    }


    private void FinishEnemyWindKnockback()
    {
        if (!isUnderEnemyWindKnockback)
            return;

        isUnderEnemyWindKnockback = false;

        enemyWindDirection = Vector3.zero;
        enemyWindSpeed = 0f;
        enemyWindTimeRemaining = 0f;

        isRecoveringFromEnemyWind = true;

        enemyWindRecoveryRemaining =
            knockbackRecoveryDuration;

        Debug.Log(
            "Enemy wind recovery started."
        );
    }


    // =========================
    // Enemy Wind Recovery
    // =========================

    private void ApplyEnemyWindRecovery()
    {
        if (enemyWindRecoveryRemaining <= 0f)
        {
            FinishEnemyWindRecovery();
            return;
        }

        float currentSpeed = Mathf.Lerp(
            floatingSpeed,
            walkingSpeed,
            currentGravity
        );

        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        Vector3 targetVelocity =
            moveInput * Mathf.Min(
                currentSpeed,
                knockbackRecoverySpeed
            );

        Vector3 nextVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            knockbackRecoveryAcceleration *
            Time.fixedDeltaTime
        );

        rb.AddForce(
            nextVelocity - horizontalVelocity,
            ForceMode.VelocityChange
        );

        enemyWindRecoveryRemaining -=
            Time.fixedDeltaTime;

        if (enemyWindRecoveryRemaining <= 0f)
        {
            FinishEnemyWindRecovery();
        }
    }


    private void FinishEnemyWindRecovery()
    {
        isRecoveringFromEnemyWind = false;

        enemyWindRecoveryRemaining = 0f;

        Debug.Log(
            "Player movement control restored."
        );
    }


    public void ClearEnemyWindKnockback()
    {
        isUnderEnemyWindKnockback = false;

        enemyWindDirection = Vector3.zero;
        enemyWindSpeed = 0f;
        enemyWindTimeRemaining = 0f;

        isRecoveringFromEnemyWind = false;
        enemyWindRecoveryRemaining = 0f;
    }


    // =========================
    // Normal Wind Movement
    // =========================

    private void ApplyWindMovement()
    {
        if (isWindExiting)
        {
            ApplyWindExitMovement();
            return;
        }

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

        if (windTimeRemaining <= 0f)
        {
            FinishWindMovement();
        }
    }


    // =========================
    // Wind Exit Initialization
    // =========================

    private void FinishWindMovement()
    {
        if (isWindExiting)
            return;

        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );


        // Calculate energy-dependent residual speed ratio.

        float exitSpeedRatio = Mathf.Lerp(
            lowEnergyExitSpeedRatio,
            highEnergyExitSpeedRatio,
            currentGravity
        );


        // Use the actual speed of the active wind or rebound.

        windExitTargetSpeed =
            activeWindSpeed * exitSpeedRatio;


        // Never exceed the current actual horizontal speed.

        windExitTargetSpeed = Mathf.Min(
            horizontalVelocity.magnitude,
            windExitTargetSpeed
        );


        // Calculate energy-dependent deceleration.

        currentWindExitDeceleration = Mathf.Lerp(
            lowEnergyWindDeceleration,
            highEnergyWindDeceleration,
            currentGravity
        );

        currentWindExitDeceleration = Mathf.Max(
            0.01f,
            currentWindExitDeceleration
        );

        windExitDirection =
            horizontalVelocity.sqrMagnitude > 0.0001f
            ? horizontalVelocity.normalized
            : windDirection;

        isWindExiting = true;
    }


    // =========================
    // Smooth Wind Exit
    // =========================

    private void ApplyWindExitMovement()
    {
        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        Vector3 targetVelocity =
            windExitDirection * windExitTargetSpeed;

        Vector3 nextVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            currentWindExitDeceleration *
            Time.fixedDeltaTime
        );

        rb.AddForce(
            nextVelocity - horizontalVelocity,
            ForceMode.VelocityChange
        );

        if (Vector3.Distance(
            nextVelocity,
            targetVelocity) <= 0.02f)
        {
            SetVelocity(
                new Vector3(
                    targetVelocity.x,
                    velocity.y,
                    targetVelocity.z
                )
            );

            isWindExiting = false;

            activeWindSource = WindSource.None;

            windTimeRemaining = 0f;
        }
    }


    // =========================
    // Wall Collision Handling
    // =========================

    private void OnCollisionStay(Collision collision)
    {
        if (!IsInWind)
            return;

        Vector3 activePushDirection = isWindExiting
            ? windExitDirection
            : windDirection;

        foreach (
            ContactPoint contact
            in collision.contacts)
        {
            Vector3 wallNormal = contact.normal;

            wallNormal.y = 0f;

            if (wallNormal.sqrMagnitude < 0.0001f)
                continue;

            wallNormal.Normalize();

            Vector3 playerFromContact =
                transform.position - contact.point;

            playerFromContact.y = 0f;

            if (Vector3.Dot(
                wallNormal,
                playerFromContact) < 0f)
            {
                wallNormal = -wallNormal;
            }

            float pushingIntoWall = Vector3.Dot(
                activePushDirection,
                -wallNormal
            );

            if (pushingIntoWall < wallCollisionThreshold)
                continue;

            StopWindAtWall(wallNormal);

            return;
        }
    }


    private void StopWindAtWall(Vector3 wallNormal)
    {
        Vector3 velocity = GetVelocity();

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        float intoWall = Vector3.Dot(
            horizontalVelocity,
            -wallNormal
        );

        if (intoWall > 0f)
        {
            horizontalVelocity +=
                wallNormal * intoWall;
        }

        velocity.x = horizontalVelocity.x;
        velocity.z = horizontalVelocity.z;

        SetVelocity(velocity);

        activeWindSource = WindSource.None;

        windTimeRemaining = 0f;

        isWindExiting = false;

        wallRecoveryNormal = wallNormal;

        wallRecoveryRemaining = wallRecoveryDuration;

        Debug.Log(
            "Wind stopped by a solid obstacle."
        );
    }


    // =========================
    // Rigidbody Helpers
    // =========================

    private Vector3 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }


    private void SetVelocity(Vector3 velocity)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = velocity;
#else
        rb.velocity = velocity;
#endif
    }
}