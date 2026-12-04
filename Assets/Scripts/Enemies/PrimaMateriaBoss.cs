using System.Collections;
using UnityEngine;

// MINIBOSS — Prima Materia, a matéria-prima que todo alquimista tenta transmutar.
// Um slime gigante que passa pelos estados dos reagentes, um de cada vez.
// Antes de cada estado ele PARA e muda de cor (a cor avisa o que vem):
//   Mercúrio (prata)  -> sequência de investidas em linha reta
//   Enxofre  (laranja)-> erupções que caem onde o jogador está + uma grande em volta dele
//   Orvalho  (azul)   -> invoca gotas (DewEnemy pequenos)
// Abaixo de 50% de vida entra em "Rubedo": fica vermelho, mais rápido e repete mais os ataques.
public class PrimaMateriaBoss : Enemy
{
    private enum Phase { Mercury, Sulfur, Dew }

    [Header("Ritmo")]
    [SerializeField] private float transmuteTime = 0.9f;   // pausa com aviso de cor antes de cada estado
    [SerializeField] private float walkTime = 2.5f;        // perseguição entre um estado e outro
    [SerializeField, Range(0.1f, 1f)] private float enrageAt = 0.5f;

    [Header("Mercúrio — investidas")]
    [SerializeField] private int dashCount = 3;
    [SerializeField] private float dashWindup = 0.55f;
    [SerializeField] private float dashSpeed = 13f;
    [SerializeField] private float dashTime = 0.4f;
    [SerializeField] private float dashPause = 0.35f;

    [Header("Enxofre — erupções")]
    [SerializeField] private int eruptionCount = 3;
    [SerializeField] private float eruptionRadius = 1.8f;
    [SerializeField] private float eruptionDelay = 1.0f;
    [SerializeField] private float eruptionDamage = 25f;
    [SerializeField] private float bigEruptionRadius = 3.2f;
    [SerializeField] private float bigEruptionDelay = 1.2f;
    [SerializeField] private float bigEruptionDamage = 30f;

    [Header("Orvalho — gotas")]
    [Tooltip("Prefab DewEnemy: as gotas nascem pequenas (MakeDroplet).")]
    [SerializeField] private GameObject dropletPrefab;
    [SerializeField] private int dropletCount = 3;

    [Header("Cores")]
    [SerializeField] private Color mercuryColor = new Color(0.82f, 0.86f, 0.95f, 1f);
    [SerializeField] private Color sulfurColor = new Color(1f, 0.72f, 0.2f, 1f);
    [SerializeField] private Color dewColor = new Color(0.45f, 0.75f, 1f, 1f);
    [SerializeField] private Color rubedoColor = new Color(1f, 0.3f, 0.3f, 1f);

    public override bool IsBoss => true;

    private Vector2 desiredVelocity;
    private bool chasing;
    private bool enraged;
    private bool shaking;
    private Color tint = Color.white;
    private Vector3 baseScale;

    private int DashCount => enraged ? dashCount + 1 : dashCount;
    private int EruptionCount => enraged ? eruptionCount + 2 : eruptionCount;
    private int DropletCount => enraged ? dropletCount + 2 : dropletCount;
    private float Pace => enraged ? 0.7f : 1f; // multiplica as pausas

    protected override void Start()
    {
        base.Start();
        baseScale = transform.localScale;
        StartCoroutine(Brain());
    }

    protected override void MoveTowardsPlayer()
    {
        if (chasing)
            base.MoveTowardsPlayer();
        else
            Body.linearVelocity = desiredVelocity;
    }

    public override void TakeDamage(float amount)
    {
        base.TakeDamage(amount);

        if (!enraged && !IsDead && HealthRatio <= enrageAt)
        {
            enraged = true;
            moveSpeed *= 1.3f;
            DangerZone.Burst(transform.position, 3f, rubedoColor, 0.5f);
            Sound.Play("fire");
        }
    }

    private IEnumerator Brain()
    {
        while (player == null)
            yield return null;

        yield return Walk(1.5f);

        Phase[] cycle = { Phase.Mercury, Phase.Sulfur, Phase.Dew };

        while (true)
        {
            foreach (Phase phase in cycle)
            {
                yield return Transmute(ColorOf(phase));

                switch (phase)
                {
                    case Phase.Mercury: yield return MercuryAttack(); break;
                    case Phase.Sulfur: yield return SulfurAttack(); break;
                    case Phase.Dew: yield return DewAttack(); break;
                }

                yield return Walk(walkTime * Pace);
            }
        }
    }

    private Color ColorOf(Phase phase)
    {
        Color c = phase == Phase.Mercury ? mercuryColor : phase == Phase.Sulfur ? sulfurColor : dewColor;
        return enraged ? Color.Lerp(c, rubedoColor, 0.45f) : c;
    }

    private IEnumerator Walk(float time)
    {
        chasing = true;
        yield return new WaitForSeconds(time);
        chasing = false;
        desiredVelocity = Vector2.zero;
    }

    // aviso: para, treme e muda de cor para o próximo estado
    private IEnumerator Transmute(Color target)
    {
        desiredVelocity = Vector2.zero;
        shaking = true;
        Color from = tint;
        float time = transmuteTime * Pace;

        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            tint = Color.Lerp(from, target, t / time);
            yield return null;
        }

        tint = target;
        shaking = false;
    }

    private IEnumerator MercuryAttack()
    {
        for (int i = 0; i < DashCount; i++)
        {
            if (player == null) yield break;

            desiredVelocity = Vector2.zero;
            shaking = true;
            yield return new WaitForSeconds(dashWindup * Pace);
            shaking = false;

            Vector2 direction = ((Vector2)player.position - Body.position).normalized;
            desiredVelocity = direction * dashSpeed;
            yield return new WaitForSeconds(dashTime);

            desiredVelocity = Vector2.zero;
            yield return new WaitForSeconds(dashPause * Pace);
        }
    }

    private IEnumerator SulfurAttack()
    {
        // erupções onde o jogador ESTÁ: quem fica parado leva o golpe
        for (int i = 0; i < EruptionCount; i++)
        {
            if (player == null) yield break;

            StartCoroutine(Eruption(player.position, eruptionRadius, eruptionDelay, eruptionDamage));
            yield return new WaitForSeconds(0.45f * Pace);
        }

        // e uma grande em volta dele: não dá para ficar colado
        desiredVelocity = Vector2.zero;
        yield return Eruption(transform.position, bigEruptionRadius, bigEruptionDelay, bigEruptionDamage);
    }

    private IEnumerator Eruption(Vector2 center, float radius, float delay, float damage)
    {
        DangerZone.Warn(center, radius, delay, sulfurColor);
        yield return new WaitForSeconds(delay);

        DangerZone.Burst(center, radius, sulfurColor);
        Sound.Play("fire", 0.7f);
        DamagePlayerInRadius(center, radius, damage);
    }

    private IEnumerator DewAttack()
    {
        desiredVelocity = Vector2.zero;
        shaking = true;
        yield return new WaitForSeconds(0.5f * Pace);
        shaking = false;

        if (dropletPrefab == null)
            yield break;

        Sound.Play("ice");
        int count = DropletCount;

        for (int i = 0; i < count; i++)
        {
            float angle = 360f / count * i;
            Vector2 offset = Quaternion.Euler(0f, 0f, angle) * Vector2.right * 1.8f;
            GameObject go = Instantiate(dropletPrefab, (Vector2)transform.position + offset, Quaternion.identity);

            DewEnemy droplet = go.GetComponent<DewEnemy>();
            if (droplet != null)
                droplet.MakeDroplet();
        }
    }

    protected override void LateUpdate()
    {
        if (BodyRenderer != null)
            BodyRenderer.color = tint;

        if (shaking)
        {
            float squash = 1f + 0.08f * Mathf.Sin(Time.time * 35f);
            transform.localScale = new Vector3(baseScale.x * squash, baseScale.y / squash, baseScale.z);
        }
        else
        {
            transform.localScale = baseScale;
        }

        base.LateUpdate();
    }

    protected override void Die()
    {
        if (!IsDead)
        {
            DangerZone.Burst(transform.position, 4f, new Color(1f, 0.82f, 0.25f, 1f), 0.6f);
            Sound.Play("upgrade");
        }

        base.Die();
    }
}
