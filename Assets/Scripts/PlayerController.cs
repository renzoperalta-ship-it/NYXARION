using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    public float moveSpeed = 6f;
    public float runMultiplier = 1.7f;

    [Header("Salto")]
    public float jumpForce = 12f;
    public Transform groundCheck;
    public float groundCheckRadius = 0.15f;

    [Header("Dash")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.6f;

    [Header("Combo (click izquierdo)")]
    public int comboHits = 5;
    public float hitDuration = 0.6f;
    public float lungeDuration = 0.12f;
    public float lungeSpeed = 9f;
    public float hitGap = 0.05f;
    public float comboResetTime = 2f;
    public float comboCooldown = 1.5f;

    [Header("Golpe corriendo")]
    public float runHitDuration = 0.25f;
    public float runAttackCooldown = 1f;

    [Header("Hitbox")]
    public BoxCollider2D attackHitbox;
    public Vector2 comboHitboxSize = new Vector2(1.4f, 1f);
    public Vector2 runHitboxSize = new Vector2(2.4f, 1.2f);
    public float hitboxOffset = 0.6f;
    public float runHitboxOffset = 0.9f;

    [Header("Feedback")]
    public Color hitFlashColor = Color.white;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Collider2D ownCollider;
    private Color baseColor;
    private float gravityScale;
    private float moveInput;
    private float facing = 1f;
    private bool isRunning;
    private bool isGrounded;
    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private float dashDirection;

    private int comboCount;
    private float attackTimer;
    private float lungeTimer;
    private float lungeDirection;
    private float hitGapTimer;
    private float comboCooldownTimer;
    private float timeSinceLastHit;
    private bool requireRelease;

    private float runAttackTimer;
    private float runAttackCooldownTimer;

    private float flashTimer;
    private bool isFlashing;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        ownCollider = GetComponent<Collider2D>();
        gravityScale = rb.gravityScale;

        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }

        if (attackHitbox != null)
        {
            attackHitbox.enabled = false;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard == null)
        {
            return;
        }

        ReadMovement(keyboard);
        CheckGround();
        UpdateTimers();

        if (mouse != null)
        {
            HandleAttackInput(mouse);
        }

        UpdateComboReset();
        UpdateFlash();

        if (keyboard.spaceKey.wasPressedThisFrame && isGrounded && !isDashing && attackTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        if (keyboard.leftCtrlKey.wasPressedThisFrame && dashCooldownTimer <= 0f && !isDashing && attackTimer <= 0f)
        {
            StartDash();
        }
    }

    private void FixedUpdate()
    {
        if (isDashing)
        {
            dashTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);

            if (dashTimer <= 0f)
            {
                isDashing = false;
                rb.gravityScale = gravityScale;
            }

            return;
        }

        if (attackTimer > 0f)
        {
            float velocityX = lungeTimer > 0f ? lungeDirection * lungeSpeed : 0f;
            rb.linearVelocity = new Vector2(velocityX, rb.linearVelocity.y);
            return;
        }

        float speed = moveSpeed * (isRunning ? runMultiplier : 1f);
        rb.linearVelocity = new Vector2(moveInput * speed, rb.linearVelocity.y);
    }

    private void ReadMovement(Keyboard keyboard)
    {
        moveInput = 0f;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            moveInput -= 1f;
        }

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            moveInput += 1f;
        }

        isRunning = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;

        if (attackTimer > 0f || runAttackTimer > 0f)
        {
            return;
        }

        if (moveInput != 0f)
        {
            facing = Mathf.Sign(moveInput);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facing < 0f;
        }
    }

    private void CheckGround()
    {
        isGrounded = false;

        if (groundCheck == null)
        {
            return;
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius);

        foreach (Collider2D hit in hits)
        {
            if (hit != ownCollider && !hit.isTrigger)
            {
                isGrounded = true;
                return;
            }
        }
    }

    private void UpdateTimers()
    {
        if (dashCooldownTimer > 0f)
        {
            dashCooldownTimer -= Time.deltaTime;
        }

        if (hitGapTimer > 0f)
        {
            hitGapTimer -= Time.deltaTime;
        }

        if (comboCooldownTimer > 0f)
        {
            comboCooldownTimer -= Time.deltaTime;
        }

        if (runAttackCooldownTimer > 0f)
        {
            runAttackCooldownTimer -= Time.deltaTime;
        }

        if (lungeTimer > 0f)
        {
            lungeTimer -= Time.deltaTime;
        }

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
        }

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;

            if (attackTimer <= 0f)
            {
                EndComboHit();
            }
        }

        if (runAttackTimer > 0f)
        {
            runAttackTimer -= Time.deltaTime;

            if (runAttackTimer <= 0f)
            {
                EndRunHit();
            }
        }
    }

    private void HandleAttackInput(Mouse mouse)
    {
        if (attackTimer > 0f || runAttackTimer > 0f || isDashing || !isGrounded)
        {
            return;
        }

        bool movingRun = isRunning && moveInput != 0f;

        if (movingRun)
        {
            if (mouse.leftButton.wasPressedThisFrame && runAttackCooldownTimer <= 0f)
            {
                StartRunHit();
            }

            return;
        }

        if (comboCooldownTimer > 0f)
        {
            return;
        }

        if (requireRelease)
        {
            if (!mouse.leftButton.isPressed)
            {
                requireRelease = false;
            }

            return;
        }

        if (hitGapTimer > 0f)
        {
            return;
        }

        if (mouse.leftButton.isPressed)
        {
            StartComboHit(mouse);
        }
    }

    private void StartComboHit(Mouse mouse)
    {
        comboCount = Mathf.Min(comboCount + 1, comboHits);
        attackTimer = hitDuration;
        lungeTimer = lungeDuration;
        lungeDirection = GetMouseDirection(mouse);
        facing = lungeDirection;
        timeSinceLastHit = 0f;
        hitGapTimer = 0f;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facing < 0f;
        }

        rb.linearVelocity = new Vector2(lungeDirection * lungeSpeed, rb.linearVelocity.y);

        SetHitbox(comboHitboxSize, hitboxOffset * lungeDirection);
        StartFlash();
    }

    private void EndComboHit()
    {
        attackTimer = 0f;
        SetHitboxActive(false);

        if (comboCount >= comboHits)
        {
            comboCount = 0;
            comboCooldownTimer = comboCooldown;
            requireRelease = true;
        }
        else
        {
            hitGapTimer = hitGap;
        }
    }

    private void StartRunHit()
    {
        runAttackTimer = runHitDuration;
        runAttackCooldownTimer = runAttackCooldown;

        SetHitbox(runHitboxSize, runHitboxOffset * facing);
        StartFlash();
    }

    private void EndRunHit()
    {
        runAttackTimer = 0f;
        SetHitboxActive(false);
    }

    private void UpdateComboReset()
    {
        if (comboCount <= 0 || attackTimer > 0f)
        {
            return;
        }

        timeSinceLastHit += Time.deltaTime;

        if (timeSinceLastHit > comboResetTime)
        {
            comboCount = 0;
        }
    }

    private float GetMouseDirection(Mouse mouse)
    {
        Camera cam = Camera.main;

        if (cam == null)
        {
            return facing;
        }

        Vector2 screenPosition = mouse.position.ReadValue();
        float distance = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 worldPosition = cam.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, distance));
        float deltaX = worldPosition.x - transform.position.x;

        if (Mathf.Abs(deltaX) < 0.01f)
        {
            return facing;
        }

        return Mathf.Sign(deltaX);
    }

    private void SetHitbox(Vector2 size, float offsetX)
    {
        if (attackHitbox == null)
        {
            return;
        }

        attackHitbox.transform.localPosition = new Vector3(offsetX, 0f, 0f);
        attackHitbox.size = size;
        attackHitbox.enabled = true;
    }

    private void SetHitboxActive(bool active)
    {
        if (attackHitbox != null)
        {
            attackHitbox.enabled = active;
        }
    }

    private void StartFlash()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        spriteRenderer.color = hitFlashColor;
        flashTimer = 0.06f;
        isFlashing = true;
    }

    private void UpdateFlash()
    {
        if (!isFlashing || flashTimer > 0f)
        {
            return;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }

        isFlashing = false;
    }

    private void StartDash()
    {
        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        dashDirection = moveInput != 0f ? Mathf.Sign(moveInput) : facing;
        facing = dashDirection;
        rb.gravityScale = 0f;
    }
}
