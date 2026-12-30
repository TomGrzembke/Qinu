using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary> Intends to achieve fluid player movement via smoothing </summary>
[RequireComponent(typeof(DashController), typeof(CharSOHolder))]
public class MovePlayer : RBGetter
{
    const float PREVIOUS_PHYSICS_STEP = 0.02f;

    [SerializeField] Transform virtualMouseDebug;
    [SerializeField, Min(0f)] float collisionNormalRetentionTime = 0.03f;
    [SerializeField] float wallCursorMultiplier = 0.1f;
    [SerializeField] float wallCursorParallelMultiplier = 0.6f;
    [SerializeField] float wallSpeedMultiplier = 1.2f;
    [SerializeField] int cachedDirectionAmount = 5;
    [SerializeField, Range(0f, 1f)] float maxCachedDirectionPercentage = 0.4f;

    PlayerCharSO CharSO => (PlayerCharSO)charSOHolder.CharSO;
    PlayerCharSettings PlayerSettings => CharSO.CharSettings;
    PlayerRigidSettings RigidSettings => PlayerSettings.CharRigidSettings;

    bool inputDisabled;
    float currentMaxSpeed;
    DashController dashController;
    CharSOHolder charSOHolder;

    Vector2 virtualMouseOffset;
    Vector2 currentVirtualCursorPosition;
    Vector2 currentMoveDirection;
    bool isReturningFromDash;

    readonly List<Vector2> cachedDirections = new();
    readonly WallMovementConstraints wallConstraints = new();

    Camera cam;
    public Vector2 DashAimPosition => currentVirtualCursorPosition;
    bool IsAtWall => wallConstraints.IsAtWall;

    Camera GetCam()
    {
        if (cam == null) cam = Camera.main;

        return cam;
    }

    protected override void AwakeInternal()
    {
        charSOHolder = GetComponent<CharSOHolder>();
        dashController = GetComponent<DashController>();
        currentMaxSpeed = RigidSettings.MaxSpeed;
    }

    void OnEnable()
    {
        if (dashController)
        {
            dashController.DashStarted += OnDashStarted;
        }
    }

    void OnDisable()
    {
        if (dashController)
        {
            dashController.DashStarted -= OnDashStarted;
        }

        wallConstraints.Clear();
        isReturningFromDash = false;
        rb.linearVelocity = Vector3.zero;
    }

    void OnValidate()
    {
        cachedDirectionAmount = Mathf.Max(1, cachedDirectionAmount);
        collisionNormalRetentionTime = Mathf.Max(0f, collisionNormalRetentionTime);
    }

    Vector2 SampleMoveDirection()
    {
        if (inputDisabled) return ResetMoveDirection();

        Vector2 rawDirection = GetRawDirection(currentVirtualCursorPosition);
        float cursorDistance = rawDirection.magnitude;

        bool isInsideStoppingDistance = rawDirection.sqrMagnitude <= RigidSettings.StoppingDistance * RigidSettings.StoppingDistance;
        if (isInsideStoppingDistance) return ResetMoveDirection();

        Vector2 currentDirection = rawDirection / cursorDistance;
        cachedDirections.Add(currentDirection);

        if (cachedDirections.Count > cachedDirectionAmount)
        {
            cachedDirections.RemoveAt(0);
        }

        Vector2 smoothedDirection = GetSmoothedDirection(currentDirection);

        return smoothedDirection * cursorDistance;
    }

    Vector2 ResetMoveDirection()
    {
        cachedDirections.Clear();

        return Vector2.zero;
    }

    Vector2 GetSmoothedDirection(Vector2 currentDirection)
    {
        if (cachedDirections.Count <= 1) return currentDirection;

        Vector2 weightedDirection = Vector2.zero;
        float totalWeight = 0f;

        for (int i = 0; i < cachedDirections.Count; i++)
        {
            float weight = i + 1f;
            weightedDirection += cachedDirections[i] * weight;
            totalWeight += weight;
        }

        if (weightedDirection.sqrMagnitude <= Mathf.Epsilon) return currentDirection;

        Vector2 averageDirection = (weightedDirection / totalWeight).normalized;
        float historicalInfluence = Mathf.Min(GetMouseDistancePercentage(), maxCachedDirectionPercentage);
        Vector2 smoothedDirection = Vector2.Lerp(currentDirection, averageDirection, historicalInfluence);

        return smoothedDirection.normalized;
    }

    float GetMouseDistancePercentage()
    {
        float distance = Vector2.Distance(transform.position, currentVirtualCursorPosition);
        float distanceAlpha = Mathf.Clamp01(distance / RigidSettings.MaxSpeedDistance);
        return RigidSettings.MoveCurve.Evaluate(distanceAlpha);
    }

    void FixedUpdate()
    {
        if (dashController.IsDashing) return;

        if (IsInAbilitySelect())
        {
            ConstrainVirtualCursor();
            rb.linearVelocity = new(0, 0);
            return;
        }

        wallConstraints.RemoveExpired(Time.fixedTime);
        
        currentVirtualCursorPosition = GetVirtualMousePosition();
        ResetVirtualCursorOffsetWhenVisible();


        if (isReturningFromDash)
        {
            UpdateDashReturnTarget();
        }
        else
        {
            ConstrainVirtualCursor();
        }

        VirtualCursorDebug();

        currentMoveDirection = SampleMoveDirection();
        CalculateMaxSpeed();
        UpdateVelocity(currentMoveDirection);

        ClampVelocity();
    }

    bool IsInAbilitySelect()
    {
        return RewardWindow.Instance != null && RewardWindow.Instance.InAbilitySelect;
    }

    void VirtualCursorDebug()
    {
        if (virtualMouseDebug == null) return;

        virtualMouseDebug.position = currentVirtualCursorPosition;
    }

    void UpdateVelocity(Vector2 moveDirection)
    {
        Vector2 currentVelocity = rb.linearVelocity;
        Vector2 desiredVelocity = RemoveWallInwardVelocity(GetDesiredVelocity(moveDirection));

        if (desiredVelocity == Vector2.zero)
        {
            float previousStepVelocityMultiplier = Mathf.Max(0f, 1f - RigidSettings.Decceleration * PREVIOUS_PHYSICS_STEP);
            float stepRatio = Time.fixedDeltaTime / PREVIOUS_PHYSICS_STEP;
            float velocityMultiplier = Mathf.Pow(previousStepVelocityMultiplier, stepRatio);
            currentVelocity *= velocityMultiplier;

            if (currentVelocity.magnitude < 0.01f) currentVelocity = Vector2.zero;
        }
        else
        {
            float velocityResponse = IsChangingDirection(currentVelocity, desiredVelocity) ? RigidSettings.TurningResponse : RigidSettings.Acceleration;
            float maximumVelocityChange = velocityResponse * Time.fixedDeltaTime;
            currentVelocity = Vector2.MoveTowards(currentVelocity, desiredVelocity, maximumVelocityChange);
        }

        rb.linearVelocity = RemoveWallInwardVelocity(currentVelocity);
    }

    Vector2 RemoveWallInwardVelocity(Vector2 velocity)
    {
        return wallConstraints.ProjectOutOfWalls(velocity);
    }

    Vector2 GetDesiredVelocity(Vector2 moveDirection)
    {
        if (moveDirection.sqrMagnitude <= Mathf.Epsilon) return Vector2.zero;

        Vector2 desiredVelocity = moveDirection.normalized * currentMaxSpeed;
        return desiredVelocity;
    }

    bool IsChangingDirection(Vector2 currentVelocity, Vector2 desiredVelocity)
    {
        if (currentVelocity.sqrMagnitude <= Mathf.Epsilon) return false;

        float directionAlignment = Vector2.Dot(currentVelocity.normalized, desiredVelocity.normalized);
        return directionAlignment < 0.99f;
    }

    void ResetVirtualCursorOffsetWhenVisible()
    {
        if (virtualMouseOffset == Vector2.zero) return;
        if (Cursor.lockState == CursorLockMode.Locked) return;

        ResetVirtualCursorOffset();
    }

    public void ResetVirtualCursorOffset()
    {
        virtualMouseOffset = Vector2.zero;
    }

    void ConstrainVirtualCursor()
    {
        float maxCursorDistance = RigidSettings.MaxSpeedDistance;
        if (maxCursorDistance <= 0f) return;

        Vector2 playerPosition = transform.position.RemoveZ();
        Vector2 playerToCursor = currentVirtualCursorPosition - playerPosition;
        float cursorDistance = maxCursorDistance;

        if (IsAtWall)
        {
            cursorDistance *= GetWallCursorMultiplier(playerToCursor);
            playerToCursor = wallConstraints.ProjectOutOfWalls(playerToCursor);
        }

        Vector2 constrainedCursorPosition = playerPosition + Vector2.ClampMagnitude(playerToCursor, cursorDistance);
        var additiveOffset = constrainedCursorPosition - currentVirtualCursorPosition;

        virtualMouseOffset += additiveOffset;
    }

    float GetWallCursorMultiplier(Vector2 playerToCursor)
    {
        return wallConstraints.GetCursorDistanceMultiplier(
            playerToCursor,
            wallCursorMultiplier,
            wallCursorParallelMultiplier);
    }

    void CalculateMaxSpeed()
    {
        float configuredMoveSpeed = Mathf.Lerp(RigidSettings.MinSpeed, RigidSettings.MaxSpeed, GetMouseDistancePercentage());
        currentMaxSpeed = configuredMoveSpeed * dashController.MoveSpeedMultiplier;

        if (IsAtWall)
        {
            currentMaxSpeed *= wallSpeedMultiplier;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsPuk(collision)) return;


        wallConstraints.UpdateCollision(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (IsPuk(collision)) return;

        wallConstraints.UpdateCollision(collision);
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (IsPuk(collision)) return;

        wallConstraints.MarkColliderExited(collision.collider, Time.fixedTime + collisionNormalRetentionTime);
    }

    bool IsPuk(Collision2D collision)
    {
        return collision.collider.CompareTag("Puk");
    }

    Vector2 GetMousePosition()
    {
        var distortedMouseDelta = InputManager.Instance.GetDistortedMouseDelta();
        var mousePos = GetCam().ScreenToWorldPoint(distortedMouseDelta) - GetCam().transform.position;

        return mousePos;
    }

    Vector2 GetVirtualMousePosition()
    {
        return GetMousePosition() + virtualMouseOffset;
    }

    void ClampVelocity()
    {
        if (rb.linearVelocity.magnitude <= currentMaxSpeed) return;

        rb.linearVelocity = rb.linearVelocity.normalized * currentMaxSpeed;
    }

    void OnDashStarted()
    {
        isReturningFromDash = true;
    }

    void UpdateDashReturnTarget()
    {
        bool reachedDashReturnPosition = Vector2.Distance(transform.position, currentVirtualCursorPosition) <= RigidSettings.StoppingDistance;
        if (!reachedDashReturnPosition) return;

        isReturningFromDash = false;
    }

    void DisableInput(InputAction.CallbackContext ctx)
    {
        if (!ctx.performed) return;
        inputDisabled = !inputDisabled;
    }

    /// <summary> Subtracted given vector with transform.pos </summary>
    Vector2 GetRawDirection(Vector3 vecToCompare)
    {
        return vecToCompare - transform.position;
    }
}
