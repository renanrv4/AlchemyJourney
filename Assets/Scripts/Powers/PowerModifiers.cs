using UnityEngine;

// Bônus que um nó da árvore dá ao poder. Os valores somam entre os nós comprados.
[System.Serializable]
public struct PowerModifiers
{
    [Tooltip("+% de dano. 0.2 = +20%.")]
    public float damage;
    [Tooltip("-% de cooldown. 0.1 = 10% mais rápido.")]
    public float cooldown;
    [Tooltip("+% de área. 0.25 = +25%.")]
    public float radius;
    [Tooltip("+% de duração (zona do frasco, cura do elixir...). 0.5 = +50%.")]
    public float duration;
    [Tooltip("Quantidade extra (ex.: +1 gota de mercúrio por lançamento).")]
    public int extraCount;

    public static PowerModifiers operator +(PowerModifiers a, PowerModifiers b)
    {
        return new PowerModifiers
        {
            damage = a.damage + b.damage,
            cooldown = a.cooldown + b.cooldown,
            radius = a.radius + b.radius,
            duration = a.duration + b.duration,
            extraCount = a.extraCount + b.extraCount,
        };
    }
}