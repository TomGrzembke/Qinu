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
    readonly Dictionary<Collider2D, List<Vector2>> solidCollisionNormals = new();
    readonly Dictionary<Collider2D, float> collisionNormalExpiryTimes = new();
    readonly List<Collider2D> expiredCollisionNormals = new();

    Camera cam;
    public Vector2 DashAimPosition => currentVirtualCursorPosition;
    bool IsAtWall => solidCollisionNormals.Count > 0;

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

        solidCollisionNormals.Clear();
        collisionNormalExpiryTimes.Clear();
        expiredCollisionNormals.Clear();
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

        currentVirtualCursorPosition = GetVirtualMousePosition();

        RemoveExpiredCollisionNormals();
        ResetVirtualCursorOffsetWhenVisible();

        if (RewardWindow.Instance != null && RewardWindow.Instance.InAbilitySelect)
        {
            ConstrainVirtualCursor();
            rb.linearVelocity = new(0, 0);
            return;
        }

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
        return ProjectAgainstWallNormals(velocity);
    }

    Vector2 ProjectAgainstWallNormals(Vector2 vector)
    {
        if (solidCollisionNormals.Count == 0) return vector;

        Vector2 bestCandidate = Vector2.zero;
        float smallestChange = vector.sqrMagnitude;

        if (IsAllowedByWallNormals(vector)) return vector;

        foreach (List<Vector2> colliderNormals in solidCollisionNormals.Values)
        {
            foreach (Vector2 wallNormal in colliderNormals)
            {
                Vector2 tangent = Vector2.Perpendicular(wallNormal);
                Vector2 candidate = Vector2.Dot(vector, tangent) * tangent;
                if (!IsAllowedByWallNormals(candidate)) continue;

                float change = (candidate - vector).sqrMagnitude;
                if (change >= smallestChange) continue;

                smallestChange = change;
                bestCandidate = candidate;
            }
        }

        return bestCandidate;
    }

    bool IsAllowedByWallNormals(Vector2 vector)
    {
        const float inwardTolerance = 0.0001f;

        foreach (List<Vector2> colliderNormals in solidCollisionNormals.Values)
        {
            foreach (Vector2 wallNormal in colliderNormals)
            {
                if (Vector2.Dot(vector, -wallNormal) > inwardTolerance) return false;
            }
        }

        return true;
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
            playerToCursor = ProjectAgainstWallNormals(playerToCursor);
        }

        Vector2 constrainedCursorPosition = playerPosition + Vector2.ClampMagnitude(playerToCursor, cursorDistance);
        var additiveOffset = constrainedCursorPosition - currentVirtualCursorPosition;

        virtualMouseOffset += additiveOffset;
    }

    float GetWallCursorMultiplier(Vector2 playerToCursor)
    {
        if (IsVectorNearZero(playerToCursor)) return wallCursorMultiplier;

        float strongestWallApproach = 0f;

        foreach (List<Vector2> colliderNormals in solidCollisionNormals.Values)
        {
            foreach (Vector2 wallNormal in colliderNormals)
            {
                float wallApproach = Mathf.Max(0f, Vector2.Dot(playerToCursor.normalized, -wallNormal));
                strongestWallApproach = Mathf.Max(strongestWallApproach, wallApproach);
            }
        }

        return Mathf.Lerp(wallCursorParallelMultiplier, wallCursorMultiplier, strongestWallApproach);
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

    bool IsVectorNearZero(Vector2 moveDirection)
    {
        return moveDirection.sqrMagnitude <= Mathf.Epsilon;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        UpdateCollisionNormal(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        UpdateCollisionNormal(collision);
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (!solidCollisionNormals.ContainsKey(collision.collider)) return;

        collisionNormalExpiryTimes[collision.collider] = Time.fixedTime + collisionNormalRetentionTime;
    }

    void UpdateCollisionNormal(Collision2D collision)
    {
        if (collision.collider.CompareTag("Puk")) return;
        if (collision.contactCount == 0) return;

        List<Vector2> contactNormals = new(collision.contactCount);

        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 normal = collision.GetContact(i).normal;
            if (IsVectorNearZero(normal)) continue;

            contactNormals.Add(normal.normalized);
        }

        if (contactNormals.Count == 0) return;

        solidCollisionNormals[collision.collider] = contactNormals;
        collisionNormalExpiryTimes[collision.collider] = float.PositiveInfinity;
    }

    void RemoveExpiredCollisionNormals()
    {
        expiredCollisionNormals.Clear();

        foreach (KeyValuePair<Collider2D, float> collisionNormalExpiry in collisionNormalExpiryTimes)
        {
            bool colliderWasDestroyed = !collisionNormalExpiry.Key;
            bool retentionExpired = Time.fixedTime >= collisionNormalExpiry.Value;

            if (!colliderWasDestroyed && !retentionExpired) continue;

            expiredCollisionNormals.Add(collisionNormalExpiry.Key);
        }

        foreach (Collider2D expiredCollider in expiredCollisionNormals)
        {
            solidCollisionNormals.Remove(expiredCollider);
            collisionNormalExpiryTimes.Remove(expiredCollider);
        }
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
