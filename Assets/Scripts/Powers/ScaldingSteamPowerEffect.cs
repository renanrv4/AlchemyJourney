using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Vapor Escaldante (fusão da Chama Filosofal com o Orvalho Mercurial): uma nuvem de vapor
// fervente em volta do jogador. Acompanha o jogador e queima todos os inimigos dentro dela
// a cada 'tickInterval' segundos, enquanto durar. Não precisa de mira: sai na hora.
// O visual é montado por código (baforadas girando em volta do jogador), então o prefab
// só precisa deste script e da layer dos inimigos em 'Enemy Layers'.
public class ScaldingSteamPowerEffect : PowerEffect
{
    [Header("Nuvem")]
    [Tooltip("Raio da nuvem em volta do jogador, em unidades.")]
    [SerializeField] private float radius = 1.8f;
    [Tooltip("Segundos que a nuvem dura.")]
    [SerializeField] private float duration = 4f;
    [Tooltip("Segundos entre cada queimadura. Cada queimadura causa o dano do poder.")]
    [SerializeField] private float tickInterval = 0.5f;
    [Tooltip("Layer dos inimigos (a mesma Enemy de sempre).")]
    [SerializeField] private LayerMask enemyLayers;

    [Header("Visual")]
    [Tooltip("Quantas baforadas de vapor giram em volta do jogador.")]
    [SerializeField] private int puffCount = 9;
    [Tooltip("Cor do vapor.")]
    [SerializeField] private Color steamColor = new Color(0.95f, 0.93f, 0.9f, 0.55f);
    [Tooltip("Cor do vapor no instante em que queima (pisca nesta cor a cada queimadura).")]
    [SerializeField] private Color burnColor = new Color(1f, 0.55f, 0.35f, 0.7f);
    [Tooltip("Graus por segundo que as baforadas giram em volta do jogador.")]
    [SerializeField] private float orbitSpeed = 60f;
    [Tooltip("Tempo para a nuvem se espalhar no começo.")]
    [SerializeField] private float spreadTime = 0.35f;
    [Tooltip("Ordem de desenho das baforadas (o frasco usa 1).")]
    [SerializeField] private int sortingOrder = 1;
    [Tooltip("Som a cada queimadura (nomes da tabela em Sound.cs). Vazio = sem som.")]
    [SerializeField] private string tickSound = "";

    private struct Puff
    {
        public SpriteRenderer renderer;
        public float angle;    // posição na volta, em graus
        public float distance; // 0 a 1 do raio
        public float size;     // escala final
        public float phase;    // para cada baforada respirar num ritmo diferente
    }

    private readonly List<Puff> puffs = new List<Puff>();
    private float burnFlash; // 1 logo depois de queimar, cai até 0

    public override void Activate(CastContext context)
    {
        if (enemyLayers.value == 0)
            Debug.LogWarning("ScaldingSteamPowerEffect: 'Enemy Layers' está vazio, ninguém vai levar dano.");

        StartCoroutine(Run(context));
    }

    private IEnumerator Run(CastContext context)
    {
        float cloudRadius = radius * context.radiusMultiplier;
        float cloudDuration = duration * context.durationMultiplier;
        BuildPuffs(cloudRadius);

        float elapsed = 0f;
        float nextTick = 0f;

        while (elapsed < cloudDuration && context.caster != null)
        {
            transform.position = context.caster.position; // a nuvem acompanha o jogador

            if (elapsed >= nextTick)
            {
                if (DamageInside(cloudRadius, context.damage))
                {
                    burnFlash = 1f;
                    Sound.Play(tickSound);
                }
                nextTick += tickInterval;
            }

            UpdatePuffs(elapsed, cloudDuration, cloudRadius);
            burnFlash = Mathf.Max(0f, burnFlash - Time.deltaTime * 4f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    // queima quem está dentro; devolve true se acertou alguém
    private bool DamageInside(float cloudRadius, float damage)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, cloudRadius, enemyLayers);
        HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();

            // um inimigo com 2 colliders não pode levar dano duas vezes na mesma queimadura
            if (enemy == null || enemy.IsDead || !alreadyHit.Add(enemy))
                continue;

            enemy.TakeDamage(damage);
        }

        return alreadyHit.Count > 0;
    }

    // ---------- visual ----------

    private void BuildPuffs(float cloudRadius)
    {
        Sprite sprite = EffectSprites.SoftCircle(); // 1 unidade de diâmetro

        for (int i = 0; i < puffCount; i++)
        {
            GameObject go = new GameObject("Vapor");
            go.transform.SetParent(transform, false);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = steamColor;
            sr.sortingOrder = sortingOrder;

            puffs.Add(new Puff
            {
                renderer = sr,
                angle = 360f * i / Mathf.Max(1, puffCount) + Random.Range(-15f, 15f),
                distance = Random.Range(0.35f, 0.75f),
                size = cloudRadius * Random.Range(0.8f, 1.15f),
                phase = Random.Range(0f, Mathf.PI * 2f),
            });
        }
    }

    // espalha no começo, gira em volta do jogador, pisca quente ao queimar, some nos últimos 25%
    private void UpdatePuffs(float elapsed, float cloudDuration, float cloudRadius)
    {
        float spread = Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(0.01f, spreadTime));
        float progress = elapsed / cloudDuration;
        float fadeOut = progress > 0.75f ? Mathf.InverseLerp(1f, 0.75f, progress) : 1f;

        Color color = Color.Lerp(steamColor, burnColor, burnFlash);
        color.a *= fadeOut;

        for (int i = 0; i < puffs.Count; i++)
        {
            Puff puff = puffs[i];
            float breathe = 1f + 0.1f * Mathf.Sin(elapsed * 2.5f + puff.phase);
            float angle = (puff.angle + orbitSpeed * elapsed) * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * cloudRadius * puff.distance * spread;

            Transform tr = puff.renderer.transform;
            tr.localPosition = offset;
            tr.localScale = Vector3.one * puff.size * Mathf.Lerp(0.3f, 1f, spread) * breathe;
            puff.renderer.color = color;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
