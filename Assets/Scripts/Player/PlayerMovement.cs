using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f; // deixar estático por enquanto

    [Header("AnimationState")]
    [SerializeField] private string sideState = "Player_Walk_Side";
    [SerializeField] private string frontState = "Player_Walk_Front";
    [SerializeField] private string backState = "Player_Walk_Back";
    [SerializeField] private string diagonalFrontState = "Player_Walk_Diagonal_Front";
    [SerializeField] private string diagonalBackState = "Player_Walk_Diagonal_Back";

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private Vector2 movement;
    private Vector2 lastDirection = Vector2.down;
    private string currentState = "";
    private float lastHorizontalDirection = 1f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        movement.x = 0f;
        movement.y = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed ||
                Keyboard.current.leftArrowKey.isPressed)
                movement.x -= 1f;

            if (Keyboard.current.dKey.isPressed ||
                Keyboard.current.rightArrowKey.isPressed)
                movement.x += 1f;

            if (Keyboard.current.sKey.isPressed ||
                Keyboard.current.downArrowKey.isPressed)
                movement.y -= 1f;

            if (Keyboard.current.wKey.isPressed ||
                Keyboard.current.upArrowKey.isPressed)
                movement.y += 1f;
        }

        if (movement.x != 0)
        {
            lastHorizontalDirection = movement.x;
        }

        movement = Vector2.ClampMagnitude(movement, 1f);

        if (movement != Vector2.zero)
        {
            lastDirection = movement;
            animator.speed = 1f;
            UpdateAnimation();
        }
        else
        {
            animator.speed = 0f;
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = movement * moveSpeed;
    }

    private void UpdateAnimation()
    {
        string state;

        if (Mathf.Abs(movement.x) > 0.1f &&
            Mathf.Abs(movement.y) > 0.1f)
        {
            state = movement.y > 0
                ? diagonalBackState
                : diagonalFrontState;
        }
        else if (Mathf.Abs(movement.x) > 0.1f)
        {
            state = sideState;
        }
        else if (movement.y > 0)
        {
            state = backState;
        }
        else
        {
            state = frontState;
        }

        if (Mathf.Abs(movement.x) > 0.1f)
        {
            spriteRenderer.flipX = movement.x < 0;
        }
        else if (state == frontState || state == backState)
        {
                spriteRenderer.flipX = movement.y != 0;
        }

        if (state != currentState)
        {
            animator.Play(state);
            currentState = state;
        }
    }
}