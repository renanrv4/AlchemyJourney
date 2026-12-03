using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Efeito de exemplo: causa dano em todos os inimigos dentro de um círculo ao redor do player.
// Use o mesmo script em prefabs diferentes, mudando só o raio e o visual.
public class AreaBlastPowerEffect : PowerEffect
{
    [Header("Área")]
    [SerializeField] private float radius = 3.5f;
    [SerializeField] private LayerMask enemyLayers; // marque a mesma layer dos inimigos usada no PlayerAttack

    [Header("Visual (opcional)")]
    [SerializeField] private SpriteRenderer visual; // um sprite redondo que cresce e some
    [SerializeField] private float growDuration = 0.15f;
    [SerializeField] private float visualDuration = 1.0f;
    private float scaledRadius;
    public override void Activate(CastContext context)
    {
        transform.position = context.caster.position;
        scaledRadius = radius * context.radiusMultiplier;;
            
        if (enemyLayers.value == 0)
            Debug.LogWarning("AreaBlastPowerEffect: 'Enemy Layers' está vazio, ninguém vai levar dano.");

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, scaledRadius, enemyLayers);
        HashSet<Enemy> alreadyHit = new HashSet<Enemy>();

        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();

            // um inimigo com 2 colliders não pode levar dano duas vezes
            if (enemy == null || !alreadyHit.Add(enemy))
                continue;

            enemy.TakeDamage(context.damage);
        }

        StartCoroutine(PlayVisual());
    }

    private IEnumerator PlayVisual()
    {
        if (visual == null || visual.sprite == null)
        {
            Destroy(gameObject, 0.1f);
            yield break;
        }

        Transform visualTransform = visual.transform;

        float spriteSize = Mathf.Max(0.01f, visual.sprite.bounds.size.x);
        float targetScale = (scaledRadius * 2f) / spriteSize;

        Color baseColor = visual.color;

        float elapsed = 0f;

        // Começa um pouco maior
        visualTransform.localScale = Vector3.one * targetScale * 0.3f;

        // Crescimento rápido
        while (elapsed < growDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / growDuration);

            visualTransform.localScale = Vector3.one *
                Mathf.Lerp(targetScale * 0.3f, targetScale, progress);

            yield return null;
        }

        visualTransform.localScale = Vector3.one * targetScale;

        // Mantém e desaparece gradualmente
        elapsed = 0f;

        while (elapsed < visualDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / visualDuration);

            visual.color = new Color(
                baseColor.r,
                baseColor.g,
                baseColor.b,
                1f - progress
            );

            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
