using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f; // deixar est�tico por enquanto

    [Header("Physics")]
    [Tooltip("Peso do jogador. Bem maior que o dos inimigos, para eles nao conseguirem travar ou arrastar o personagem.")]
    [SerializeField] private float bodyMass = 40f;

    [Header("Walk Animation")]
    [Tooltip("Distancia (unidades) percorrida a cada ciclo completo da animacao de andar. Menor = animacao mais rapida / pes menos deslizando.")]
    [SerializeField] private float distancePerWalkCycle = 1.6f;
    [Tooltip("Multiplicador da velocidade da animacao ao andar para cima (W / diagonais de costas). A capa balanca muito nessas poses, entao fica mais lenta. 1 = igual aos outros lados.")]
    [Range(0.3f, 1f)]
    [SerializeField] private float backWalkSpeedScale = 0.6f;
    [Tooltip("Suaviza a troca de velocidade da animacao ao comecar/parar de andar.")]
    [SerializeField] private float animSpeedSmoothing = 14f;

    [Header("AnimationState")]
    [SerializeField] private string sideState = "Player_Walk_Side";
    [SerializeField] private string frontState = "Player_Walk_Front";
    [SerializeField] private string backState = "Player_Walk_Back";
    [SerializeField] private string diagonalFrontState = "Player_Walk_Diagonal_Front";
    [SerializeField] private string diagonalBackState = "Player_Walk_Diagonal_Back";
    [SerializeField] private string idleSideState = "Player_Idle_Side";
    [SerializeField] private string idleFrontState = "Player_Idle_Front";
    [SerializeField] private string idleBackState = "Player_Idle_Back";
    [SerializeField] private string idleDiagonalFrontState = "Player_Idle_Diagonal_Front";
    [SerializeField] private string idleDiagonalBackState = "Player_Idle_Diagonal_Back";

    [Header("Idle")]
    [SerializeField] private float facingHoldTime = 0.08f; // tempo segurando a dire��o p/ virar a dire��o do idle

    [Header("Bounds")]
    [SerializeField] private bool clampToCamera = true;
    [SerializeField] private Vector2 cameraPadding = new Vector2(0.9f, 1.65f); // meio tamanho do sprite, p/ ele nao sair da tela

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private Camera cam;
    private PlayerAttack playerAttack;

    private Vector2 movement;
    private Vector2 lastDirection = Vector2.down;
    private Vector2 previousMovement;
    private float heldTime;
    private string currentState = "";
    private float lastHorizontalDirection = 1f;
    private readonly System.Collections.Generic.Dictionary<string, float> clipLengths = new System.Collections.Generic.Dictionary<string, float>();
    private float animSpeed = 1f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.mass = bodyMass;

        if (GetComponent<PlayerPushFeedback>() == null)
            gameObject.AddComponent<PlayerPushFeedback>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        cam = Camera.main;

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            clipLengths[clip.name] = clip.length;

        playerAttack = GetComponent<PlayerAttack>();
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

        Vector2 input = movement;

        if (TryGetBounds(out Vector2 minBounds, out Vector2 maxBounds))
        {
            const float edgeTolerance = 0.02f;
            if ((movement.x < 0f && rb.position.x <= minBounds.x + edgeTolerance) ||
                (movement.x > 0f && rb.position.x >= maxBounds.x - edgeTolerance))
                movement.x = 0f;
            if ((movement.y < 0f && rb.position.y <= minBounds.y + edgeTolerance) ||
                (movement.y > 0f && rb.position.y >= maxBounds.y - edgeTolerance))
                movement.y = 0f;
        }

        if (movement.x != 0)
        {
            lastHorizontalDirection = movement.x;
        }

        if (playerAttack != null)
            playerAttack.SetAimDirection(lastDirection);
        else
            Debug.LogWarning("PlayerAttack not found on " + gameObject.name);

        movement = Vector2.ClampMagnitude(movement, 1f);

        bool isMoving = movement != Vector2.zero;

        if (isMoving)
        {
            heldTime = movement == previousMovement ? heldTime + Time.deltaTime : 0f;

            // soltar W+D com alguns frames de diferen�a n�o pode virar o idle para lado/costas
            if (previousMovement == Vector2.zero || heldTime >= facingHoldTime)
                lastDirection = movement;
        }
        else if (input != Vector2.zero)
        {
            lastDirection = input;
            heldTime = 0f;
        }

       // o golpe vira o personagem de verdade: depois do corte ele continua olhando para lá
        bool attacking = playerAttack != null && playerAttack.IsAttacking;
        if (attacking)
            lastDirection = SnapToEightDirections(playerAttack.AttackDirection);

        UpdateAnimation(attacking || !isMoving ? lastDirection : movement, isMoving);
        UpdateAnimationSpeed(isMoving);
        UpdateFootsteps(isMoving);
    }

    private void FixedUpdate()
    {
        Vector2 velocity = movement * moveSpeed;

        if (TryGetBounds(out Vector2 min, out Vector2 max))
        {
            Vector2 next = rb.position + velocity * Time.fixedDeltaTime;
            next.x = Mathf.Clamp(next.x, min.x, max.x);
            next.y = Mathf.Clamp(next.y, min.y, max.y);
            velocity = (next - rb.position) / Time.fixedDeltaTime;
        }

        rb.linearVelocity = velocity;
    }

    private bool TryGetBounds(out Vector2 min, out Vector2 max)
    {
        min = max = Vector2.zero;
        if (!clampToCamera || cam == null)
            return false;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector2 center = cam.transform.position;
        min = center - new Vector2(halfWidth, halfHeight) + cameraPadding;
        max = center + new Vector2(halfWidth, halfHeight) - cameraPadding;
        return true;
    }

    // O ciclo de andar precisa acompanhar a velocidade real: uma volta completa
    // do clipe a cada distancePerWalkCycle unidades percorridas.
    // um passo a cada meio ciclo de andar (2 passos por ciclo)
    private float stepDistance;

    private void UpdateFootsteps(bool moving)
    {
        if (!moving)
        {
            stepDistance = 0f;
            return;
        }

        stepDistance += moveSpeed * movement.magnitude * Time.deltaTime;
        if (stepDistance >= distancePerWalkCycle * 0.5f)
        {
            stepDistance = 0f;
            Sound.Play("step");
        }
    }

    private void UpdateAnimationSpeed(bool moving)
    {
        float target = 1f;

        if (moving && distancePerWalkCycle > 0.01f && clipLengths.TryGetValue(currentState, out float length) && length > 0f)
        {
            float cycleTime = distancePerWalkCycle / Mathf.Max(0.01f, moveSpeed * movement.magnitude);
            target = length / cycleTime;

            if (currentState == backState || currentState == diagonalBackState)
                target *= backWalkSpeedScale;
        }

        animSpeed = Mathf.Lerp(animSpeed, target, 1f - Mathf.Exp(-animSpeedSmoothing * Time.deltaTime));
        animator.speed = animSpeed;
    }

    private void UpdateAnimation(Vector2 direction, bool moving)
    {
        string state;
        bool horizontal = Mathf.Abs(direction.x) > 0.1f;

        if (horizontal && Mathf.Abs(direction.y) > 0.1f)
        {
            if (direction.y > 0)
                state = moving ? diagonalBackState : idleDiagonalBackState;
            else
                state = moving ? diagonalFrontState : idleDiagonalFrontState;
        }
        else if (horizontal)
        {
            state = moving ? sideState : idleSideState;
        }
        else if (direction.y > 0)
        {
            state = moving ? backState : idleBackState;
        }
        else
        {
            state = moving ? frontState : idleFrontState;
        }

        spriteRenderer.flipX = horizontal && direction.x < 0;

        if (state != currentState)
        {
            animator.Play(state);
            currentState = state;
        }
    }

    // arredonda para uma das 8 direções das animações (componentes -1, 0 ou 1)
    private static Vector2 SnapToEightDirections(Vector2 direction)
    {
        float step = Mathf.PI / 4f;
        float angle = Mathf.Round(Mathf.Atan2(direction.y, direction.x) / step) * step;
        return new Vector2(Mathf.Round(Mathf.Cos(angle)), Mathf.Round(Mathf.Sin(angle)));
    }
}
