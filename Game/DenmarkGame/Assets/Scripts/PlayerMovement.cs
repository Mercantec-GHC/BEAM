using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public bool isPlayer2;
    public float moveSpeed = 6f;
    public float jumpForce = 12f;
    public LayerMask groundLayer;
    public Transform opponent;
    public Vector2 horizontalLimits = new Vector2(-11, 11);
    private Rigidbody2D rb;
    private CapsuleCollider2D body;
    private PlayerHealth health;
    private Vector2 standingSize;
    private bool jumpRequested;
    private bool crouchHeld;
    private float knockbackSpeed;
    private float knockbackUntil;
    public bool IsKnockedBack => Time.time < knockbackUntil;

    public void ApplyKnockback(float direction, float speed = 3.5f, float duration = 0.18f)
    {
        if (ControlsLocked || (health != null && health.IsDead)) return;
        knockbackSpeed = Mathf.Sign(direction) * speed;
        knockbackUntil = Time.time + duration;
        jumpRequested = false;
    }
    public float HorizontalInput { get; private set; }
    public float VerticalSpeed => rb != null ? rb.linearVelocity.y : 0;
    public bool IsGrounded { get; private set; }
    public bool IsCrouching { get; private set; }
    public int Facing { get; private set; } = 1;
    public bool ControlsLocked { get; set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<CapsuleCollider2D>();
        health = GetComponent<PlayerHealth>();
        ConfigureBody(body.size);
        Facing = isPlayer2 ? -1 : 1;
    }

    public void ConfigureBody(Vector2 size)
    {
        if (body == null) body = GetComponent<CapsuleCollider2D>();
        standingSize = size;
        body.size = size;
        body.offset = Vector2.zero;
    }

    private void Update()
    {
        HorizontalInput = 0;
        crouchHeld = false;
        if (ControlsLocked || (health != null && health.IsDead)) { jumpRequested = false; return; }
        int player = isPlayer2 ? 1 : 0;
        HorizontalInput = PlayerControls.Move(player);
        crouchHeld = PlayerControls.Crouch(player);
        if (PlayerControls.Jump(player))
            jumpRequested = true;
    }

    private void FixedUpdate()
    {
        Bounds bounds = body.bounds;
        IsGrounded = Physics2D.OverlapBox(new Vector2(bounds.center.x, bounds.min.y - 0.04f),
            new Vector2(bounds.size.x * 0.8f, 0.12f), 0, groundLayer) != null;
        if (opponent != null && Mathf.Abs(opponent.position.x - transform.position.x) > 0.05f)
            Facing = opponent.position.x > transform.position.x ? 1 : -1;
        bool dead = ControlsLocked || (health != null && health.IsDead);
        bool crouch = crouchHeld && IsGrounded && !dead;
        if (IsCrouching && !crouch)
        {
            // Do not stand up inside a platform.
            Vector2 head = (Vector2)transform.position + new Vector2(0, standingSize.y * 0.275f);
            if (Physics2D.OverlapBox(head, new Vector2(standingSize.x * 0.9f, standingSize.y * 0.4f), 0, groundLayer) != null)
                crouch = true;
        }
        IsCrouching = crouch;
        body.size = new Vector2(standingSize.x, standingSize.y * (crouch ? 0.55f : 1));
        body.offset = new Vector2(0, crouch ? -standingSize.y * 0.225f : 0);
        float speed = dead ? 0 : IsKnockedBack ? knockbackSpeed : crouch ? 0 : HorizontalInput * moveSpeed;
        rb.linearVelocity = new Vector2(speed, rb.linearVelocity.y);
        if (jumpRequested && IsGrounded && !crouch && !dead && !IsKnockedBack)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            IsGrounded = false;
        }
        // Keep the complete body inside the arena, including after physics pushes.
        float halfWidth = body.bounds.extents.x;
        float minX = horizontalLimits.x + halfWidth;
        float maxX = horizontalLimits.y - halfWidth;
        float x = Mathf.Clamp(rb.position.x, minX, maxX);
        if (x != rb.position.x) rb.position = new Vector2(x, rb.position.y);
        float nextX = Mathf.Clamp(x + rb.linearVelocity.x * Time.fixedDeltaTime, minX, maxX);
        rb.linearVelocity = new Vector2((nextX - x) / Time.fixedDeltaTime, rb.linearVelocity.y);
        jumpRequested = false;
    }
}
