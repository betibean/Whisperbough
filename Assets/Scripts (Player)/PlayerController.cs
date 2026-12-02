using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpVelocity = 11f;
    [SerializeField] private float gravityScale = 3f;

    [Header("Ground")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckDistance = 0.15f;
    [SerializeField] private float maxSlopeAngle = 55f;
    [SerializeField] private float stickForce = 2f;

    [Header("Feel")]
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBuffer = 0.1f;
    [SerializeField] private float groundedGrace = 0.08f;

    private Rigidbody2D body;
    private Collider2D bodyCollider;

    private float horizontalInput;
    private bool onGround;
    private Vector2 groundNormal = Vector2.up;
    private float distanceToGround;

    private float coyoteTimeLeft;
    private float jumpBufferTimeLeft;
    private float ignoreGroundTimeLeft;

    private bool isJumping;
    private float groundedGraceTimeLeft;

    // The grace time stops a missed ground check on a bumpy slope from flipping the jump animation.
    public bool IsGrounded => onGround || (groundedGraceTimeLeft > 0f && !isJumping);

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        body.freezeRotation = true;
        body.gravityScale = gravityScale;

        // Friction on slopes and walls makes the player stall while climbing, so remove it.
        bodyCollider.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
    }

    private void Update()
    {
        horizontalInput = ReadHorizontalInput();

        if (WasJumpPressed())
        {
            jumpBufferTimeLeft = jumpBuffer;
        }

        // Turn the player to face the way they are moving.
        if (horizontalInput != 0)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(horizontalInput);
            transform.localScale = scale;
        }
    }

    private void FixedUpdate()
    {
        float deltaTime = Time.fixedDeltaTime;
        jumpBufferTimeLeft -= deltaTime;
        ignoreGroundTimeLeft -= deltaTime;

        CheckGround();
        groundedGraceTimeLeft = onGround ? groundedGrace : groundedGraceTimeLeft - deltaTime;
        coyoteTimeLeft = onGround ? coyoteTime : coyoteTimeLeft - deltaTime;

        // Start a jump
        if (jumpBufferTimeLeft > 0f && coyoteTimeLeft > 0f)
        {
            body.gravityScale = gravityScale;

            // Only use the input for x. The grounded velocity includes the push into the slope,
            // which would fling the player toward the high side.
            body.linearVelocity = new Vector2(horizontalInput * moveSpeed, jumpVelocity);

            jumpBufferTimeLeft = 0f;
            coyoteTimeLeft = 0f;
            ignoreGroundTimeLeft = 0.1f;
            isJumping = true;
            onGround = false;
            return;
        }

        if (onGround)
        {
            // Walk along the ground and turn gravity off,
            // so slopes and small drops can't pull the player downhill.
            body.gravityScale = 0f;

            Vector2 alongGround = new Vector2(groundNormal.y, -groundNormal.x);
            Vector2 velocity = alongGround * (horizontalInput * moveSpeed);

            // Always press into the ground, even when standing still, and close any gap
            // left after landing. Otherwise the player hovers above the ground with gravity off.
            float pressIntoGround = Mathf.Max(stickForce, distanceToGround / deltaTime);
            velocity -= groundNormal * pressIntoGround;

            body.linearVelocity = velocity;
        }
        else
        {
            body.gravityScale = gravityScale;
            body.linearVelocity = new Vector2(horizontalInput * moveSpeed, body.linearVelocity.y);
        }
    }

    private void CheckGround()
    {
        onGround = false;

        if (ignoreGroundTimeLeft > 0f)
        {
            return;
        }

        // Only a real jump rules out ground, because walking uphill also moves upward.
        if (isJumping)
        {
            if (body.linearVelocity.y > 0.1f)
            {
                return;
            }
            isJumping = false;
        }

        Bounds bounds = bodyCollider.bounds;
        Vector2 boxSize = new Vector2(bounds.size.x * 0.9f, bounds.size.y);
        RaycastHit2D groundHit = Physics2D.BoxCast(
            bounds.center, boxSize, 0f,
            Vector2.down, groundCheckDistance, groundLayer);

        if (groundHit && Vector2.Angle(groundHit.normal, Vector2.up) <= maxSlopeAngle)
        {
            onGround = true;
            groundNormal = GetGroundNormal(bounds, groundHit.normal);
            distanceToGround = groundHit.distance;
        }
    }

    // A BoxCast that starts inside the ground reports a flat normal (0,1), which makes the
    // player walk straight into a slope. Rays from inside the player give the real normal.
    private Vector2 GetGroundNormal(Bounds bounds, Vector2 fallbackNormal)
    {
        float rayLength = bounds.extents.y + groundCheckDistance + 0.3f;
        float[] sideOffsets = { 0f, -bounds.extents.x * 0.8f, bounds.extents.x * 0.8f };

        foreach (float sideOffset in sideOffsets)
        {
            Vector2 rayStart = new Vector2(bounds.center.x + sideOffset, bounds.center.y);
            RaycastHit2D rayHit = Physics2D.Raycast(rayStart, Vector2.down, rayLength, groundLayer);
            if (rayHit)
            {
                return rayHit.normal;
            }
        }

        return fallbackNormal;
    }

    private float ReadHorizontalInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return 0f;
        }

        float input = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input += 1f;
        return input;
#else
        return Input.GetAxisRaw("Horizontal");
#endif
    }

    private bool WasJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetButtonDown("Jump");
#endif
    }
}
