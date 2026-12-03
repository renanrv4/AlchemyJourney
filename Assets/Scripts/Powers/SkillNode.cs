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
// Depois arraste o nó para a lista "Nodes" do poder em cuja árvore ele aparece
// (nó de fusão: na lista dos dois poderes pais).
[CreateAssetMenu(fileName = "NewSkillNode", menuName = "Alchemy/Skill Node")]
public class SkillNode : ScriptableObject
{
    [Header("Identidade")]
    public string nodeName = "Novo Nó";
    public Sprite icon;
    [TextArea(2, 4)] public string description = "O que o nó faz.";

    [Header("Requisitos")]
    [Tooltip("Poderes que precisam estar aprendidos. Nó comum: só o dono. Fusão: os dois pais.")]
    public PowerData[] requiredPowers;
    [Tooltip("Nível mínimo de cada poder em Required Powers.")]
    public int requiredLevel = 1;
    [Tooltip("Nós que precisam ter sido comprados antes (o galho de onde este sai).")]
    public SkillNode[] requiredNodes;

    [Header("Custo (pode incluir Ouro)")]
    public ReagentCost[] cost;

    [Header("Efeito")]
    [Tooltip("Bônus para o poder em cuja árvore o nó está.")]
    public PowerModifiers modifiers;
    [Tooltip("Fusão: poder novo que o nó ensina. Ele também precisa estar na lista Powers do PowerManager.")]
    public PowerData grantsPower;
}