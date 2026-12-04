using UnityEngine;

// Um item de custo: "3 de Enxofre", "1 de Ouro"...
[System.Serializable]
public struct ReagentCost
{
    public ReagentType type;
    public int amount;
}

// Nó da árvore do Grimório. A árvore é uma só, com um galho (coluna) por poder.
// Para criar: botão direito na pasta do Project > Create > Alchemy > Skill Node.
// Depois arraste o nó para a lista "Nodes" do asset GrimoireTreeData.
[CreateAssetMenu(fileName = "NewSkillNode", menuName = "Alchemy/Skill Node")]
public class SkillNode : ScriptableObject
{
    // O que o nó faz quando é comprado.
    // O Unity salva a opção como número: acrescente opções novas só no FIM da lista.
    public enum NodeKind
    {
        Power,   // tier I do galho: ensina o poder
        Upgrade, // tiers II a V: +1 nível no poder (e os bônus de Modifiers)
        Fusion,  // entre dois galhos: ensina o poder de Grants Power
        Slot,    // topo (Ouro ou nível do jogador): abre o espaço extra de poder
        Stone    // topo (Ouro): Pedra Filosofal (Fase 5)
    }

    public const int MaxTier = 5;

    [Header("Identidade")]
    public string nodeName = "Novo Nó";
    public Sprite icon;
    [TextArea(2, 4)] public string description = "O que o nó faz.";
    [Tooltip("História do nó, em itálico abaixo da descrição no Grimório. Nos nós Power aparece a lore do próprio poder.")]
    [TextArea(2, 4)] public string lore = "";

    [Header("Tipo e posição")]
    [Tooltip("Power: aprende o poder (tier I). Upgrade: +1 nível (tiers II a V). Fusion: ensina um poder novo. Slot e Stone: nós de Ouro do topo.")]
    public NodeKind kind;
    [Tooltip("Power e Upgrade: o poder dono do galho. Deixe vazio em Fusion, Slot e Stone.")]
    public PowerData power;
    [Tooltip("Altura no galho: I aprende o poder, II a V são os upgrades. Cada tier exige o anterior do mesmo galho.")]
    [Range(1, MaxTier)] public int tier = 1;

    [Header("Requisitos")]
    [Tooltip("Fusão: nível mínimo de cada poder em Required Powers (o nível de um poder é o tier mais alto comprado no galho dele).")]
    public int requiredLevel = 1;
    [Tooltip("Fusão: os dois poderes pais. Nós de galho deixam vazio.")]
    public PowerData[] requiredPowers;
    [Tooltip("Requisito extra, normalmente vazio (o tier anterior do galho já é exigido sozinho).")]
    public SkillNode[] requiredNodes;
    [Tooltip("Nível do jogador exigido (0 = nenhum). Enquanto o sistema de nível não existir, o nó aparece como \"em breve\".")]
    [Min(0)] public int requiredPlayerLevel;
    [Tooltip("Nível que QUALQUER um dos poderes precisa ter (0 = nenhum). Ex.: a Pedra Filosofal pede um galho no nível 5.")]
    [Min(0)] public int requiredAnyPowerLevel;

    [Header("Custo (pode incluir Ouro)")]
    public ReagentCost[] cost;

    [Header("Efeito")]
    [Tooltip("Upgrade: bônus extra para o poder do galho (ex.: +1 gota, nuvem maior). Somam entre os nós comprados.")]
    public PowerModifiers modifiers;
    [Tooltip("Fusion: o poder novo que o nó ensina. Ele também precisa estar na lista Powers do PowerManager.")]
    public PowerData grantsPower;

    public bool IsFusion => kind == NodeKind.Fusion;

    // nó de galho: Power (tier I) ou Upgrade (tiers II a V)
    public bool IsBranchNode => kind == NodeKind.Power || kind == NodeKind.Upgrade;
}
