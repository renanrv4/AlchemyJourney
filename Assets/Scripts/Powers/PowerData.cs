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
    public int maxLevel = 10;
    [Tooltip("Quanto a área cresce por nível (0.1 = +10% por nível).")]
    public float radiusGrowthPerLevel = 0.1f;
    [Tooltip("Nome do número principal no Grimório: Dano, Cura...")]
    public string statLabel = "Dano";

    [Header("Custo de desbloqueio")]
    public int firstUnlockAmount = 5;
    public int secondUnlockAmount = 2;

    [Header("Custo do upgrade (mistura de dois reagentes)")]
    public ReagentType firstReagent = ReagentType.Sulfur;
    public int firstBaseAmount = 3;
    public ReagentType secondReagent = ReagentType.Salt;
    public int secondBaseAmount = 1;
    [Range(1f, 3f)] public float costGrowth = 1.5f; // a cada nível o custo é multiplicado por isso
    
    [Header("Árvore (Grimório)")]
    [Tooltip("Nós que aparecem na árvore deste poder. Um nó de fusão entra na lista dos dois pais.")]
    public SkillNode[] nodes;
    [Tooltip("Marque em poderes de fusão: só se aprende pelo nó, não pela compra normal.")]
    public bool fusionOnly;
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

    // custo para sair de "level" e ir para "level + 1"
    public int GetFirstCost(int level)
    {
        return ScaleCost(firstBaseAmount, level);
    }

    public int GetSecondCost(int level)
    {
        return ScaleCost(secondBaseAmount, level);
    }

    private int ScaleCost(int baseAmount, int level)
    {
        float scaled = baseAmount * Mathf.Pow(costGrowth, level - 1);
        return Mathf.Max(1, Mathf.CeilToInt(scaled));
    }
}
