using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A árvore inteira do Grimório: as colunas (um galho por poder) e todos os nós.
// Para criar: botão direito na pasta do Project > Create > Alchemy > Grimoire Tree.
// Para conferir a montagem: ⋮ no Inspector do asset > Verificar árvore.
[CreateAssetMenu(fileName = "GrimoireTreeData", menuName = "Alchemy/Grimoire Tree")]
public class GrimoireTreeData : ScriptableObject
{
    [Tooltip("Galhos da árvore, da esquerda para a direita: um poder por coluna. Fusões ficam entre colunas vizinhas.")]
    public PowerData[] branches;

    [Tooltip("Todos os nós da árvore: galhos (Power e Upgrade), fusões e os nós de Ouro do topo (Slot e Stone).")]
    public SkillNode[] nodes;

    // nós da lista, sem os espaços vazios e sem repetidos
    public IEnumerable<SkillNode> AllNodes =>
        nodes != null ? nodes.Where(n => n != null).Distinct() : Enumerable.Empty<SkillNode>();

    // coluna do galho do poder (-1 se o poder não é um galho)
    public int ColumnOf(PowerData power)
    {
        return power != null && branches != null ? System.Array.IndexOf(branches, power) : -1;
    }

    // nós do galho do poder (Power e Upgrade), do tier I ao V
    public IEnumerable<SkillNode> BranchNodes(PowerData power)
    {
        return AllNodes.Where(n => n.IsBranchNode && n.power == power).OrderBy(n => n.tier);
    }

    // nó de um tier do galho (null se não existe)
    public SkillNode GetBranchNode(PowerData power, int tier)
    {
        return BranchNodes(power).FirstOrDefault(n => n.tier == tier);
    }

    // ---------- verificação (para quem monta a árvore no Inspector) ----------

    [ContextMenu("Verificar árvore")]
    private void CheckTree()
    {
        int problems = 0;

        // aviso no Console; clicar nele seleciona o asset com o problema
        void Problem(string message, Object context)
        {
            problems++;
            Debug.LogWarning("Árvore do Grimório: " + message, context);
        }

        if (branches == null || branches.Length == 0)
            Problem("a lista Branches está vazia.", this);
        else
            for (int i = 0; i < branches.Length; i++)
            {
                PowerData power = branches[i];
                if (power == null)
                    Problem($"a coluna {i} de Branches está vazia.", this);
                else if (System.Array.IndexOf(branches, power) != i)
                    Problem($"'{power.powerName}' aparece duas vezes em Branches.", this);
                else if (power.fusionOnly)
                    Problem($"'{power.powerName}' é um poder de fusão: ele vem de um nó Fusion e não tem galho.", this);
            }

        if (nodes != null)
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null)
                    Problem($"a posição {i} de Nodes está vazia.", this);
                else if (System.Array.IndexOf(nodes, nodes[i]) != i)
                    Problem($"'{nodes[i].name}' aparece duas vezes em Nodes.", nodes[i]);
            }

        foreach (SkillNode node in AllNodes)
            CheckNode(node, Problem);

        List<string> emptyBranches = new List<string>();
        if (branches != null)
            foreach (PowerData power in branches.Where(p => p != null).Distinct())
                if (!CheckBranch(power, Problem))
                    emptyBranches.Add(power.powerName);

        string summary = $"{(branches != null ? branches.Length : 0)} galhos, {AllNodes.Count()} nós";
        if (emptyBranches.Count > 0)
            summary += ". Galhos ainda sem nós: " + string.Join(", ", emptyBranches);

        Debug.Log(problems == 0
            ? $"Árvore do Grimório OK: {summary}."
            : $"Árvore do Grimório: {problems} problema(s), veja os avisos. {summary}.", this);
    }

    // o nó está montado de acordo com o tipo dele?
    private void CheckNode(SkillNode node, System.Action<string, Object> problem)
    {
        string who = $"'{node.name}'";

        switch (node.kind)
        {
            case SkillNode.NodeKind.Power:
            case SkillNode.NodeKind.Upgrade:
                if (node.power == null)
                    problem($"{who} é {node.kind}, mas o campo Power (o galho) está vazio.", node);
                else if (ColumnOf(node.power) < 0)
                    problem($"{who} está no galho de '{node.power.powerName}', que não está em Branches.", node);

                if (node.kind == SkillNode.NodeKind.Power && node.tier != 1)
                    problem($"{who} é Power, então deve ser tier 1 (está no {node.tier}).", node);
                if (node.kind == SkillNode.NodeKind.Upgrade && node.tier == 1)
                    problem($"{who} é Upgrade, então deve ser tier 2 a 5 (o tier 1 é o Power).", node);
                break;

            case SkillNode.NodeKind.Fusion:
                if (node.grantsPower == null)
                    problem($"{who} é Fusion, mas Grants Power está vazio.", node);
                else if (!node.grantsPower.fusionOnly)
                    problem($"{who} ensina '{node.grantsPower.powerName}': marque Fusion Only nesse poder para ele não ocupar espaço.", node);

                PowerData[] parents = node.requiredPowers != null
                    ? node.requiredPowers.Where(p => p != null).Distinct().ToArray()
                    : new PowerData[0];

                if (parents.Length != 2)
                {
                    problem($"{who} é Fusion e precisa de 2 poderes pais diferentes em Required Powers (tem {parents.Length}).", node);
                }
                else
                {
                    int a = ColumnOf(parents[0]);
                    int b = ColumnOf(parents[1]);
                    if (a < 0 || b < 0)
                        problem($"{who}: os dois poderes pais precisam estar em Branches.", node);
                    else if (Mathf.Abs(a - b) != 1)
                        problem($"{who}: '{parents[0].powerName}' e '{parents[1].powerName}' precisam ser colunas vizinhas em Branches.", node);
                }
                break;

            case SkillNode.NodeKind.Slot:
                if (!CostsGold(node) && node.requiredPlayerLevel <= 0)
                    problem($"{who} é Slot, mas não custa Ouro nem pede nível do jogador.", node);
                break;

            case SkillNode.NodeKind.Stone:
                if (!CostsGold(node))
                    problem($"{who} é Stone, mas não custa Ouro.", node);
                break;
        }

        if (!node.IsBranchNode && node.power != null)
            problem($"{who} é {node.kind}: deixe o campo Power vazio (ele é só para nós de galho).", node);
        if (node.kind != SkillNode.NodeKind.Fusion && node.grantsPower != null)
            problem($"{who} tem Grants Power, mas só nós Fusion ensinam poderes.", node);
    }

    // um nó por tier, sem buracos (o tier 3 exige o 2, que exige o 1).
    // Devolve false se o galho ainda não tem nenhum nó.
    private bool CheckBranch(PowerData power, System.Action<string, Object> problem)
    {
        List<SkillNode> branch = BranchNodes(power).ToList();
        if (branch.Count == 0)
            return false;

        foreach (IGrouping<int, SkillNode> sameTier in branch.GroupBy(n => n.tier).Where(g => g.Count() > 1))
            problem($"o galho de '{power.powerName}' tem {sameTier.Count()} nós no tier {sameTier.Key}.", sameTier.First());

        int highest = branch.Max(n => n.tier);
        for (int tier = 1; tier < highest; tier++)
            if (!branch.Any(n => n.tier == tier))
                problem($"o galho de '{power.powerName}' não tem nó no tier {tier}, então os tiers acima dele nunca abrem.", this);

        return true;
    }

    private static bool CostsGold(SkillNode node)
    {
        return node.cost != null && node.cost.Any(c => c.type == ReagentType.Gold && c.amount > 0);
    }
}
