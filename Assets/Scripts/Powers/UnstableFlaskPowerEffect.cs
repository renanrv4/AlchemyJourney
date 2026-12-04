using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Frasco Instável: um experimento que deu errado. É arremessado em arco até o ponto da mira
// e, ao quebrar, solta uma nuvem venenosa que causa dano a cada 'tickInterval' segundos
// em todos os inimigos dentro dela.
public class UnstableFlaskPowerEffect : PowerEffect
{
    [Header("Arremesso")]
    [SerializeField] private float flightTime = 0.45f;
    [Tooltip("Altura do arco no meio do voo (só visual).")]
    [SerializeField] private float arcHeight = 1.2f;
    [SerializeField] private float spinSpeed = 720f;

    [Header("Nuvem")]
    [SerializeField] private float radius = 1.6f;
    [SerializeField] private float duration = 3f;
    [SerializeField] private float tickInterval = 0.5f;
    [SerializeField] private LayerMask enemyLayers; // a mesma layer Enemy de sempre
    [Tooltip("Velocidade dos inimigos dentro da nuvem (0.5 = metade, 1 = sem lentidão).")]
    [Range(0f, 1f)]
    [SerializeField] private float slowFactor = 0.5f;
    [Tooltip("Segundos que a lentidão ainda dura depois que o inimigo sai da nuvem.")]
    [SerializeField] private float slowLinger = 0.25f;

    [Header("Visual")]
    [SerializeField] private RuntimeAnimatorController flaskAnimatorController;
    [SerializeField] private RuntimeAnimatorController cloudAnimatorController;
    [Tooltip("Baforadas extras em volta da principal, para parecer nuvem e não um disco.")]
    [SerializeField] private int extraPuffs = 4;
    [Tooltip("Tempo para a nuvem se espalhar depois que o frasco quebra.")]
    [SerializeField] private float spreadTime = 0.4f;
    [Tooltip("Som quando o frasco quebra (nomes da tabela em Sound.cs). Vazio = sem som.")]
    [SerializeField] private string landSound = "";

    private SpriteRenderer flaskVisual;
    private Animator flaskAnimator;

    private SpriteRenderer cloudVisual;
    private Animator cloudAnimator;

    private struct Puff
    {
        public SpriteRenderer renderer;
        public Vector2 offset;   // posição dentro da nuvem
        public float size;       // escala final
        public float phase;      // para cada baforada respirar num ritmo diferente
        public float spin;       // graus por segundo
    }

    private readonly List<Puff> puffs = new List<Puff>();
    private Color cloudBaseColor;

    private void Awake()
    {
        // Frasco
        GameObject flask = new GameObject("FlaskVisual");
        flask.transform.SetParent(transform, false);

        flaskVisual = flask.AddComponent<SpriteRenderer>();
        flaskVisual.sortingOrder = 10;

        flaskAnimator = flask.AddComponent<Animator>();
        flaskAnimator.runtimeAnimatorController = flaskAnimatorController;

        // Nuvem
        GameObject cloud = new GameObject("CloudVisual");
        cloud.transform.SetParent(transform, false);

        cloudVisual = cloud.AddComponent<SpriteRenderer>();
        cloudVisual.sortingOrder = 5;

        cloudAnimator = cloud.AddComponent<Animator>();
        cloudAnimator.runtimeAnimatorController = cloudAnimatorController;

        cloudVisual.enabled = false;
        cloudAnimator.enabled = false;
    }

    public override void Activate(CastContext context)
    {
        if (enemyLayers.value == 0)
            Debug.LogWarning("UnstableFlaskPowerEffect: 'Enemy Layers' está vazio, ninguém vai levar dano.");

        StartCoroutine(Run(context));
    }

    public override float LandingRadius => radius;

    private IEnumerator Run(CastContext context)
    {
        Vector2 start = context.caster.position;
        Vector2 end = context.aimPoint;
        transform.position = start;

        if (cloudVisual != null)
            cloudVisual.enabled = false;

        // ---- voo em arco ----
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(
                1f,
                t + Time.deltaTime / Mathf.Max(0.01f, flightTime)
            );

            Vector2 ground = Vector2.Lerp(start, end, t);
            float height = arcHeight * 4f * t * (1f - t);

            transform.position = ground;

            flaskVisual.transform.localPosition = Vector3.up * height;

            flaskVisual.transform.Rotate(
                0f,
                0f,
                spinSpeed * Time.deltaTime
            );

            yield return null;
        }

        // ---- nuvem ----
        transform.position = end;
        if (flaskVisual != null)
            flaskVisual.enabled = false;
            flaskAnimator.enabled = false;

        Sound.Play(landSound);

        float cloudRadius = radius * context.radiusMultiplier;
        float cloudDuration = duration * context.durationMultiplier;
        BuildCloud(cloudRadius);

        float elapsed = 0f;
        float nextTick = 0f;

        while (elapsed < cloudDuration)
        {
            if (elapsed >= nextTick)
            {
                DamageInside(cloudRadius, context.damage);
                nextTick += tickInterval;
            }

            SlowInside(cloudRadius);
            UpdateCloud(elapsed, cloudDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    // a cada quadro renova uma lentidão curta em quem está dentro: sai da nuvem, logo volta ao normal
    private void SlowInside(float cloudRadius)
    {
        if (slowFactor >= 1f)
            return;

        Vector2 center = transform.position;
        foreach (Enemy enemy in Enemy.Active)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            if (((Vector2)enemy.transform.position - center).sqrMagnitude <= cloudRadius * cloudRadius)
                enemy.ApplySlow(slowFactor, slowLinger);
        }
    }

    private void DamageInside(float cloudRadius, float damage)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, cloudRadius, enemyLayers);
        HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();

            // um inimigo com 2 colliders não pode levar dano duas vezes no mesmo tick
            if (enemy == null || enemy.IsDead || !alreadyHit.Add(enemy))
                continue;

            enemy.TakeDamage(damage);
        }
    }

    // ---------- visual da nuvem ----------
    private void BuildCloud(float cloudRadius)
    {
        if (cloudVisual == null)
            return;

        // Ativa a nuvem e sua animação. O Update(0) aplica o 1º quadro na hora,
        // para o tamanho abaixo sair do sprite de verdade (e não do círculo de reserva).
        cloudVisual.enabled = true;
        bool animated = cloudAnimator != null && cloudAnimatorController != null;

        if (animated)
        {
            cloudAnimator.enabled = true;
            cloudAnimator.Play(0, 0, 0f);
            cloudAnimator.Update(0f);
        }

        if (cloudVisual.sprite == null)
            cloudVisual.sprite = EffectSprites.SoftCircle();

        cloudBaseColor = cloudVisual.color;

        float spriteSize = Mathf.Max(0.01f, cloudVisual.sprite.bounds.size.x);
        float fullSize = cloudRadius * 2f / spriteSize;

        // Baforada principal (a arte animada é vista de lado: não gira)
        AddPuff(cloudVisual, Vector2.zero, fullSize, !animated);

        // Baforadas menores em volta: só na nuvem de reserva (a arte animada já é a nuvem inteira)
        for (int i = 0; i < (animated ? 0 : extraPuffs); i++)
        {
            SpriteRenderer copy = Instantiate(cloudVisual, transform);

            // As cópias não precisam de Animator individual
            Vector2 offset = Random.insideUnitCircle * cloudRadius * 0.45f;

            AddPuff(
                copy,
                offset,
                fullSize * Random.Range(0.5f, 0.7f)
            );
        }
    }

    private void AddPuff(SpriteRenderer renderer, Vector2 offset, float size, bool spins = true)
    {
        renderer.transform.localPosition = offset;
        renderer.transform.localScale = Vector3.zero;

        puffs.Add(new Puff
        {
            renderer = renderer,
            offset = offset,
            size = size,
            phase = Random.Range(0f, Mathf.PI * 2f),
            spin = spins ? Random.Range(-25f, 25f) : 0f,
        });
    }

    // espalha no começo, respira e gira devagar enquanto dura, some nos últimos 25%
    private void UpdateCloud(float elapsed, float cloudDuration)
    {
        float spread = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.01f, spreadTime));
        float progress = elapsed / cloudDuration;
        float fadeOut = progress > 0.75f ? Mathf.InverseLerp(1f, 0.75f, progress) : 1f;

        foreach (Puff puff in puffs)
        {
            float breathe = 1f + 0.08f * Mathf.Sin(elapsed * 2.2f + puff.phase);
            Transform tr = puff.renderer.transform;

            tr.localScale = Vector3.one * puff.size * Mathf.Lerp(0.3f, 1f, spread) * breathe;
            tr.localPosition = puff.offset * spread;
            tr.Rotate(0f, 0f, puff.spin * Time.deltaTime);

            Color c = cloudBaseColor;
            c.a *= fadeOut;
            puff.renderer.color = c;
        }
    }

    // círculo branco de bordas suaves, gerado uma vez e reaproveitado
    private static Sprite softPuff;

    private static Sprite SoftPuffSprite()
    {
        if (softPuff != null)
            return softPuff;

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float alpha = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        softPuff = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return softPuff;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.55f, 0.85f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}