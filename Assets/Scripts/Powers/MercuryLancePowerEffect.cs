using UnityEngine;

// Lança de Mercúrio: dispara um leque de gotas na direção da mira.
// Cada gota persegue sozinha o inimigo mais próximo (MercuryDroplet).
public class MercuryLancePowerEffect : PowerEffect
{
    [SerializeField] private MercuryDroplet dropletPrefab;
    [Tooltip("Gotas por lançamento, antes dos bônus da árvore.")]
    [SerializeField] private int baseCount = 3;
    [Tooltip("Abertura total do leque, em graus.")]
    [SerializeField] private float spreadAngle = 30f;

    public override void Activate(CastContext context)
    {
        if (dropletPrefab == null)
        {
            Debug.LogWarning("MercuryLancePowerEffect: falta o Droplet Prefab.");
            Destroy(gameObject);
            return;
        }

        int count = Mathf.Max(1, baseCount + context.extraCount);
        Vector2 origin = context.caster.position;

        for (int i = 0; i < count; i++)
        {
            // espalha as gotas de -spread/2 até +spread/2 em volta da mira
            float t = count == 1 ? 0.5f : (float)i / (count - 1);
            float angle = Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, t);
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * context.aimDirection;

            MercuryDroplet droplet = Instantiate(dropletPrefab, origin, Quaternion.identity);
            droplet.Launch(direction, context.damage);
        }

        Destroy(gameObject);
    }
}