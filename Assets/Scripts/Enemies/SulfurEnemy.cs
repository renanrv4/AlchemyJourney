using UnityEngine;

// Slime de Enxofre: combustível alquímico.
// Corre até o jogador, para, incha e EXPLODE — machuca o jogador E os outros inimigos.
// Se for morto antes, a explosão sai menor e só fere inimigos (recompensa matar ele no meio da horda).
public class SulfurEnemy : Enemy
{
    [Header("Explosão")]
    [SerializeField] private float triggerRange = 1.6f;
    [SerializeField] private float fuseTime = 0.9f;
    [SerializeField] private float explosionRadius = 2.2f;
    [SerializeField] private float playerDamage = 25f;
    [SerializeField] private float enemyDamage = 60f;
    [Tooltip("Explosão quando o jogador mata o slime antes de ele explodir (só fere inimigos).")]
    [SerializeField] private float deathExplosionRadius = 1.6f;
    [SerializeField] private Color explosionColor = new Color(1f, 0.55f, 0.1f, 1f);

    private bool fusing;
    private bool exploded;
    private float fuseTimer;
    private DangerZone warning;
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
        if (fusing)
        {
            Body.linearVelocity = Vector2.zero;
            fuseTimer -= Time.fixedDeltaTime;

            if (fuseTimer <= 0f)
                Explode();
            return;
        }

        base.MoveTowardsPlayer();

        if (((Vector2)player.position - Body.position).sqrMagnitude <= triggerRange * triggerRange)
        {
            fusing = true;
            fuseTimer = fuseTime;
            warning = DangerZone.Warn(transform.position, explosionRadius, fuseTime, explosionColor, transform);
            Sound.Play("fire", 0.5f);
        }
    }

    private void Explode()
    {
        if (exploded)
            return;

        exploded = true;
        Vector2 center = transform.position;

        DangerZone.Burst(center, explosionRadius, explosionColor);
        Sound.Play("fire");
        DamagePlayerInRadius(center, explosionRadius, playerDamage);
        DamageEnemiesInRadius(center, explosionRadius, enemyDamage);

        // explodiu sozinho: some sem deixar reagentes (o jogador não o derrotou)
        Destroy(gameObject);
    }

    protected override void Die()
    {
        if (!exploded)
        {
            exploded = true;
            Vector2 center = transform.position;
            DangerZone.Burst(center, deathExplosionRadius, explosionColor, 0.25f);
            DamageEnemiesInRadius(center, deathExplosionRadius, enemyDamage * 0.5f);
        }

        base.Die();
    }

    protected override void OnDisable()
    {
        if (warning != null)
            warning.Cancel();

        base.OnDisable();
    }

    protected override void LateUpdate()
    {
        if (BodyRenderer != null)
        {
            if (fusing)
            {
                // pisca cada vez mais rápido e incha até estourar
                float t = 1f - Mathf.Clamp01(fuseTimer / fuseTime);
                float blink = Mathf.PingPong(Time.time * Mathf.Lerp(6f, 22f, t), 1f);
                BodyRenderer.color = Color.Lerp(baseColor, Color.red, blink);
                transform.localScale = baseScale * Mathf.Lerp(1f, 1.35f, t);
            }
            else
            {
                BodyRenderer.color = baseColor;
            }
        }

        base.LateUpdate();
    }
}
