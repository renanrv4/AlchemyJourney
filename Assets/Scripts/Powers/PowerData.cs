using UnityEngine;

// Ficha de um poder. Para criar um novo:
// botão direito na pasta do Project > Create > Alchemy > Power
[CreateAssetMenu(fileName = "NewPower", menuName = "Alchemy/Power")]
public class PowerData : ScriptableObject
{
    [Header("Identidade")]
    public string powerName = "Novo Poder";
    public Sprite icon;
    [TextArea(2, 4)] public string description = "O que o poder faz.";
    [TextArea(3, 6)] public string lore = "A história do poder.";

    [Header("Efeito (prefab que tem um script herdando de PowerEffect)")]
    [Header("Mira")]
    [Tooltip("Alcance da mira automática e distância máxima de lançamento (unidades).")]
    public float castRange = 6f;
    public PowerEffect effectPrefab;
    [Tooltip("Som ao usar o poder: fire, ice... (nomes da tabela em Sound.cs). Vazio = sem som.")]
    public string castSound;

    [Header("Força (nível 1 = valores base)")]
    public float baseDamage = 50f;
    public float damagePerLevel = 20f;      // quanto de dano ganha por nível
    public float baseCooldown = 8f;         // segundos para poder usar de novo
    public float cooldownReductionPerLevel = 0.3f;
    public float minCooldown = 2f;
    [Tooltip("Quanto a área cresce por nível (0.1 = +10% por nível).")]
    public float radiusGrowthPerLevel = 0.1f;
    [Tooltip("Nome do número principal no Grimório: Dano, Cura...")]
    public string statLabel = "Dano";

    [Header("Árvore (Grimório)")]
    [Tooltip("Marque em poderes de fusão: só se aprendem por um nó Fusion e não ocupam espaço de poder.")]
    public bool fusionOnly;

    // o nível vem dos nós comprados no galho do poder (1 a 5)
    public float GetDamage(int level)
    {
        return baseDamage + damagePerLevel * (level - 1);
    }

    public float GetCooldown(int level)
    {
        return Mathf.Max(minCooldown, baseCooldown - cooldownReductionPerLevel * (level - 1));
    }

    public float GetRadiusMultiplier(int level)
    {
        return 1f + radiusGrowthPerLevel * Mathf.Max(0, level - 1);
    }
}
