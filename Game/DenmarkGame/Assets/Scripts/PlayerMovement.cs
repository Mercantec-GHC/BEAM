using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public bool isPlayer2;

    public float moveSpeed = 6f;
    public float jumpForce = 12f;
    public LayerMask groundLayer;

    private Rigidbody2D rb;
    private Collider2D bodyCollider;

    private float moveInput;
    private bool jumpRequested;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // Choose controls for this player.
        bool leftPressed;
        bool rightPressed;
        bool jumpPressed;

        if (isPlayer2)
        {
            leftPressed = keyboard.leftArrowKey.isPressed;
            rightPressed = keyboard.rightArrowKey.isPressed;
            jumpPressed = keyboard.upArrowKey.wasPressedThisFrame;
        }
        else
        {
            leftPressed = keyboard.aKey.isPressed;
            rightPressed = keyboard.dKey.isPressed;
            jumpPressed = keyboard.wKey.wasPressedThisFrame;
        }

        moveInput = 0f;

        if (leftPressed)
            moveInput -= 1f;

        if (rightPressed)
            moveInput += 1f;

        if (jumpPressed)
            jumpRequested = true;
    }

    void FixedUpdate()
    {
        Bounds bounds = bodyCollider.bounds;

        Vector2 feetPosition = new Vector2(
            bounds.center.x,
            bounds.min.y - 0.05f
        );

        Vector2 feetSize = new Vector2(
            bounds.size.x * 0.8f,
            0.15f
        );

        bool isGrounded = Physics2D.OverlapBox(
            feetPosition,
            feetSize,
            0f,
            groundLayer
        ) != null;

        rb.linearVelocity = new Vector2(
            moveInput * moveSpeed,
            rb.linearVelocity.y
        );

        if (jumpRequested && isGrounded)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );
        }

        jumpRequested = false;
    }
}