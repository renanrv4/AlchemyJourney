using UnityEngine;

// Tudo que um poder precisa saber no momento em que é lançado.
// O PowerManager monta isto e entrega para o PowerEffect.Activate.
public struct CastContext
{
    public Transform caster;
    public int level;
    public float damage;
    public float radiusMultiplier; // 1 = tamanho base
    public Vector2 aimDirection;    // normalizada
    public Vector2 aimPoint;        // ponto no mundo (já limitado ao alcance do poder)
    public float durationMultiplier; // 1 = duração base
    public int extraCount;          // projéteis/cargas extras vindos da árvore
}