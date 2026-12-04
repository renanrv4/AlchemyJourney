using System.Collections;
using UnityEngine;

// Elixir Vital: cura aos poucos. O "dano" do poder é a cura TOTAL, dividida em doses
// a cada 'tickInterval' segundos durante 'duration'. Não pode ser usado com a vida cheia.
public class VitalElixirPowerEffect : PowerEffect
{
    [SerializeField] private float duration = 4f;
    [SerializeField] private float tickInterval = 0.5f;

    [Header("Visual")]
    [Tooltip("Diâmetro do brilho, em unidades.")]
    [SerializeField] private float glowSize = 2.4f;

    private Color glowBaseColor;
    private SpriteRenderer glow;
    private Animator glowAnimator;

    private void Awake()
    {
        glow = GetComponent<SpriteRenderer>();
        glowAnimator = GetComponent<Animator>();

        if (glow.sprite == null)
            glow.sprite = EffectSprites.SoftCircle();

        glowBaseColor = glow.color;
    }

    public override void Activate(CastContext context)
    {
        PlayerHealth health = context.caster.GetComponent<PlayerHealth>();
        if (health == null)
        {
            Debug.LogWarning("VitalElixirPowerEffect: o caster não tem PlayerHealth.");
            Destroy(gameObject);
            return;
        }

        StartCoroutine(Run(context, health));
    }

    private IEnumerator Run(CastContext context, PlayerHealth health)
    {
        float totalTime = duration * context.durationMultiplier;
        int doses = Mathf.Max(1, Mathf.RoundToInt(totalTime / tickInterval));
        float perDose = context.damage / doses;

        if (glow != null)
        {
            if (glow.sprite == null)
                glow.sprite = EffectSprites.SoftCircle();
            glowBaseColor = glow.color;
        }

        float elapsed = 0f;
        float nextDose = 0f; // a primeira dose sai na hora
        int given = 0;

        while (given < doses && !health.IsDead)
        {
            transform.position = context.caster.position; // o brilho acompanha o jogador

            if (elapsed >= nextDose)
            {
                // mostra só o que curou de verdade (perto da vida cheia, cura menos)
                float before = health.CurrentHealth;
                health.Heal(perDose);
                float healed = health.CurrentHealth - before;

                if (healed > 0.01f)
                    DamageNumber.SpawnHeal(context.caster.position + Vector3.up * 1.2f, healed);

                given++;
                nextDose += tickInterval;
            }

            UpdateGlow(elapsed, totalTime);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    // aparece rápido, pulsa devagar, some no fim
    private void UpdateGlow(float elapsed, float totalTime)
    {
        if (glow == null)
            return;

        float fadeIn = Mathf.Clamp01(elapsed / 0.2f);
        float fadeOut = Mathf.Clamp01((totalTime - elapsed) / 0.5f);
        float pulse = 1f + 0.06f * Mathf.Sin(elapsed * 5f);

        glow.transform.localScale = Vector3.one * glowSize * pulse;

        Color c = glowBaseColor;
        c.a *= fadeIn * fadeOut;
        glow.color = c;
    }
}