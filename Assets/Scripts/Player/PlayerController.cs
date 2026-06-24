using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform shipVisual;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float acceleration = 10f;
    [SerializeField] private float deceleration = 6f;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 720f;

    [Header("Dash")]
    [SerializeField] private float dashForce = 14f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 2f;

    [Header("Hit Reaction")]
    [SerializeField] private float hitRecoveryTime = 0.15f;

    private bool isInHitRecovery = false;
    private float hitRecoveryTimer = 0f;

    private Rigidbody2D rb;
    private Collider2D[] colliders;
    private Camera mainCamera;
    private PlayerInputActions inputActions;

    private Vector2 movementInput;
    private Vector2 mouseScreenPosition;
    private Vector2 dashDirection;
    private Vector2 currentVelocity;
    private Vector2 lastMoveDirection = Vector2.up;

    private bool isDashing = false;
    private float dashTimer = 0f;
    private float dashCooldownTimer = 0f;

    private bool useMouseAim = false;

    private float baseMoveSpeed;
    private float baseDashCooldown;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        colliders = GetComponents<Collider2D>();
        mainCamera = Camera.main;
        inputActions = new PlayerInputActions();
        baseMoveSpeed = moveSpeed;
        baseDashCooldown = dashCooldown;
    }

    private void OnEnable()
    {
        if (inputActions == null)
            inputActions = new PlayerInputActions();

        inputActions.Enable();
        inputActions.Player.Dash.performed += OnDashPerformed;
    }

    private void OnDisable()
    {
        inputActions.Player.Dash.performed -= OnDashPerformed;
        inputActions.Disable();
    }

    private void Update()
    {
        ReadInput();
        HandleRotation();
        HandleDashTimers();
        HandleHitRecovery();
    }

    private void FixedUpdate()
    {
        if (isDashing)
        {
            rb.linearVelocity = dashDirection * dashForce;
        }
        else if (!isInHitRecovery)
        {
            HandleMovement();
        }

        ClampToArena();
    }

    // Keeps the player within the arena bounds defined by WaveManager
    private void ClampToArena()
    {
        if (WaveManager.Instance == null) return;
        Vector2 center = WaveManager.Instance.GetArenaCenter();
        Vector2 half = WaveManager.Instance.GetArenaSize() * 0.5f;
        Vector2 pos = rb.position;
        pos.x = Mathf.Clamp(pos.x, center.x - half.x, center.x + half.x);
        pos.y = Mathf.Clamp(pos.y, center.y - half.y, center.y + half.y);
        rb.position = pos;
    }

    private void ReadInput()
    {
        movementInput = inputActions.Player.Move.ReadValue<Vector2>();
        mouseScreenPosition = inputActions.Player.Look.ReadValue<Vector2>();
    }

    private void HandleMovement()
    {
        Vector2 inputDirection = movementInput.normalized;
        Vector2 targetVelocity = inputDirection * moveSpeed;

        float currentRate = movementInput.sqrMagnitude > 0.001f ? acceleration : deceleration;

        currentVelocity = Vector2.MoveTowards(
            rb.linearVelocity,
            targetVelocity,
            currentRate * Time.fixedDeltaTime
        );

        rb.linearVelocity = currentVelocity;
    }

    private void HandleRotation()
    {
        if (shipVisual == null)
            return;

        if (isInHitRecovery)
            return;

        Vector2 aimDirection;

        if (useMouseAim && mainCamera != null)
        {
            Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(mouseScreenPosition);
            aimDirection = (Vector2)(mouseWorld - transform.position);

            if (aimDirection.sqrMagnitude > 0.001f)
            {
                lastMoveDirection = aimDirection.normalized;
            }
        }
        else
        {
            if (rb.linearVelocity.sqrMagnitude > 0.1f)
            {
                lastMoveDirection = rb.linearVelocity.normalized;
            }

            aimDirection = lastMoveDirection;
        }

        if (aimDirection.sqrMagnitude < 0.001f)
            return;

        float targetAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg - 90f;
        float newAngle = Mathf.MoveTowardsAngle(
            shipVisual.eulerAngles.z,
            targetAngle,
            rotationSpeed * Time.deltaTime
        );

        shipVisual.rotation = Quaternion.Euler(0f, 0f, newAngle);
    }

    private void OnDashPerformed(InputAction.CallbackContext context)
    {
        if (dashCooldownTimer > 0f || isDashing)
            return;

        StartDash();
    }

    // Starts a dash in the current movement direction and notifies the behaviour tracker
    private void StartDash()
    {
        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;

        PlayerBehaviourTracker tracker = FindFirstObjectByType<PlayerBehaviourTracker>();
        if (tracker != null) tracker.RegisterDash();

        if (movementInput.sqrMagnitude > 0.01f)
        {
            dashDirection = movementInput.normalized;
        }
        else if (rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            dashDirection = rb.linearVelocity.normalized;
        }
        else
        {
            dashDirection = shipVisual != null ? (Vector2)shipVisual.up : (Vector2)transform.up;
        }
    }

    private void HandleDashTimers()
    {
        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;

            if (dashTimer <= 0f)
            {
                EndDash();
            }
        }
    }

    private void EndDash()
    {
        isDashing = false;

        if (movementInput.sqrMagnitude > 0.01f)
        {
            rb.linearVelocity = movementInput.normalized * moveSpeed;
        }
        else
        {
            rb.linearVelocity = dashDirection * moveSpeed;
        }

        currentVelocity = rb.linearVelocity;
    }

    public float GetDashCooldownProgress() => dashCooldown > 0f ? Mathf.Clamp01(1f - dashCooldownTimer / dashCooldown) : 1f;
    public bool IsDashing() => isDashing;
    public Vector2 GetAimDirection() => shipVisual != null ? (Vector2)shipVisual.up : Vector2.up;
    public float GetMoveSpeed() => moveSpeed;

    public void SetMouseAim(bool active)
    {
        useMouseAim = active;
    }
    private void HandleHitRecovery()
    {
        if (!isInHitRecovery)
            return;

        hitRecoveryTimer -= Time.deltaTime;

        if (hitRecoveryTimer <= 0f)
        {
            isInHitRecovery = false;
            SetCollidersEnabled(true);
        }
    }
    public void ApplyKnockback(Vector2 force)
    {
        isInHitRecovery = true;
        hitRecoveryTimer = hitRecoveryTime;

        SetCollidersEnabled(false);

        rb.linearVelocity = force;
        currentVelocity = rb.linearVelocity;
    }

    private void SetCollidersEnabled(bool enabled)
    {
        foreach (Collider2D col in colliders)
        {
            if (col != null)
                col.enabled = enabled;
        }
    }

    public void ApplySpeedUpgrade(float bonus)
    {
        moveSpeed += bonus;
    }

    public void ApplyDashCooldownUpgrade(float delta)
    {
        dashCooldown = Mathf.Max(0.3f, dashCooldown + delta);
    }

    public void ResetUpgrades()
    {
        moveSpeed = baseMoveSpeed;
        dashCooldown = baseDashCooldown;
        isDashing = false;
        dashTimer = 0f;
        dashCooldownTimer = 0f;
        isInHitRecovery = false;
        SetCollidersEnabled(true);
        rb.linearVelocity = Vector2.zero;
        currentVelocity = Vector2.zero;
    }
}