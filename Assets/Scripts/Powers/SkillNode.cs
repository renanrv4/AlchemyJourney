using UnityEngine;

// Um item de custo: "3 de Enxofre", "1 de Ouro"...
[System.Serializable]
public struct ReagentCost
{
    public ReagentType type;
    public int amount;
}

// Nó da árvore de um poder (Grimório). Para criar:
// botão direito na pasta do Project > Create > Alchemy > Skill Node.
// Nó de galho: arraste para a lista "Nodes" do poder dono.
// Nó de fusão (tem Grants Power): arraste para a lista "Nodes" dos DOIS poderes pais.
[CreateAssetMenu(fileName = "NewSkillNode", menuName = "Alchemy/Skill Node")]
public class SkillNode : ScriptableObject
{
    public const int BranchCount = 3;
    public const int MaxTier = 3;

    [Header("Identidade")]
    public string nodeName = "Novo Nó";
    public Sprite icon;
    [TextArea(2, 4)] public string description = "O que o nó faz.";

    [Header("Posição na árvore (ignorado em fusões)")]
    [Tooltip("Galho do poder: 0, 1 ou 2.")]
    [Range(0, BranchCount - 1)] public int branch;
    [Tooltip("Profundidade no galho. O tier 2 exige o tier 1 do mesmo galho, e assim por diante.")]
    [Range(1, MaxTier)] public int tier = 1;

    [Header("Requisitos")]
    [Tooltip("Nível mínimo do poder dono (nó de galho) ou de cada poder em Required Powers (fusão).")]
    public int requiredLevel = 1;
    [Tooltip("Fusão: os dois poderes pais. Nó de galho: pode deixar vazio (o dono já é exigido).")]
    public PowerData[] requiredPowers;
    [Tooltip("Requisito extra, normalmente vazio (o tier anterior do galho já é exigido sozinho).")]
    public SkillNode[] requiredNodes;

    [Header("Custo (pode incluir Ouro)")]
    public ReagentCost[] cost;

    [Header("Efeito")]
    [Tooltip("Bônus para o poder em cuja árvore o nó está.")]
    public PowerModifiers modifiers;
    [Tooltip("Fusão: poder novo que o nó ensina. Ele também precisa estar na lista Powers do PowerManager.")]
    public PowerData grantsPower;

    public bool IsFusion => grantsPower != null;
}