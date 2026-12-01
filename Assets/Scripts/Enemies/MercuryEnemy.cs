using UnityEngine;

// Slime de Mercúrio: metal líquido e instável.
// Persegue devagar; quando chega perto, PARA, treme (aviso) e dispara numa investida em linha reta.
// O jogador escapa saindo da linha durante o aviso.
public class MercuryEnemy : Enemy
{
    private enum State { Chase, Windup, Dash, Recover }

    [Header("Investida")]
    [SerializeField] private float dashTriggerRange = 4.5f;
    [SerializeField] private float windupTime = 0.6f;
    [SerializeField] private float dashSpeed = 11f;
    [SerializeField] private float dashTime = 0.35f;
    [SerializeField] private float recoverTime = 0.6f;
    [SerializeField] private float dashCooldown = 2.5f;
    [SerializeField] private Color windupColor = new Color(1f, 1f, 1f, 1f);

    private State state = State.Chase;
    private float stateTimer;
    private float cooldownTimer = 1f;
    private Vector2 dashDirection;
    private Color baseColor;
    private Vector3 baseScale;

    protected override void Start()
    {
        base.Start();
        baseColor = BodyRenderer != null ? BodyRenderer.color : Color.white;
        baseScale = transform.localScale;
    }

    protected override void MoveTowardsPlayer()
    {
        cooldownTimer -= Time.fixedDeltaTime;
        stateTimer -= Time.fixedDeltaTime;
        Vector2 toPlayer = (Vector2)player.position - Body.position;

        switch (state)
        {
            case State.Chase:
                base.MoveTowardsPlayer();

                if (cooldownTimer <= 0f && toPlayer.magnitude <= dashTriggerRange)
                    Enter(State.Windup, windupTime);
                break;

            case State.Windup:
                Body.linearVelocity = Vector2.zero;
                // mira até o último instante, depois trava a direção
                dashDirection = toPlayer.normalized;
                if (stateTimer <= 0f)
                    Enter(State.Dash, dashTime);
                break;

            case State.Dash:
                Body.linearVelocity = dashDirection * dashSpeed;
                if (stateTimer <= 0f)
                    Enter(State.Recover, recoverTime);
                break;

            case State.Recover:
                Body.linearVelocity = Vector2.Lerp(Body.linearVelocity, Vector2.zero, 0.2f);
                if (stateTimer <= 0f)
                {
                    cooldownTimer = dashCooldown;
                    Enter(State.Chase, 0f);
                }
                break;
        }
    }

    private void Enter(State next, float time)
    {
        state = next;
        stateTimer = time;
    }

    protected override void LateUpdate()
    {
        if (BodyRenderer != null)
        {
            if (state == State.Windup)
            {
                float blink = Mathf.PingPong(Time.time * 12f, 1f);
                BodyRenderer.color = Color.Lerp(baseColor, windupColor, blink);
                float squash = 1f + 0.12f * Mathf.Sin(Time.time * 40f);
                transform.localScale = new Vector3(baseScale.x * squash, baseScale.y / squash, baseScale.z);
            }
            else
            {
                BodyRenderer.color = baseColor;
                transform.localScale = baseScale;
            }
        }

        base.LateUpdate();
    }
}
