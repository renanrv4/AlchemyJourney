using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Menu Alchemy > Gerar nós do Grimório: cria os nós da árvore (galhos I a V, a fusão e a fileira de Ouro)
// a partir da tabela abaixo e preenche o GrimoireTreeData (colunas na ordem certa + lista de nós).
// Só roda no Editor. Depois de gerar, ajuste nomes, custos e bônus direto no Inspector de cada nó.
// Os custos são provisórios: o balanceamento é na Fase 7.
public static class GrimoireNodeGenerator
{
    private const string PowersFolder = "Assets/Powers";
    private const string NodesFolder = "Assets/Powers/Nodes/Grimoire";
    private const string TreePath = "Assets/Powers/GrimoireTreeData.asset";

    // custo base por tier (reagente principal, reagente secundário): I = 5 + 2 ... V = 12 + 6
    private static readonly int[,] TierCost = { { 0, 0 }, { 5, 2 }, { 4, 2 }, { 6, 3 }, { 9, 4 }, { 12, 6 } };

    // um galho da árvore: o poder, seus reagentes e os nós II a V
    private class Branch
    {
        public string asset;          // nome do asset do PowerData em Assets/Powers
        public string prefix;         // prefixo dos arquivos dos nós
        public ReagentType main;
        public ReagentType? second;   // null = galho de um reagente só (paga a soma no principal)
        public Upgrade[] upgrades;    // tiers II, III, IV, V
    }

    private class Upgrade
    {
        public string name;
        public string description;
        public PowerModifiers mods;
        public Upgrade(string name, string description, PowerModifiers mods)
        {
            this.name = name;
            this.description = description;
            this.mods = mods;
        }
    }

    private static PowerModifiers Mods(float damage = 0, float cooldown = 0, float radius = 0, float duration = 0, int extra = 0)
    {
        return new PowerModifiers { damage = damage, cooldown = cooldown, radius = radius, duration = duration, extraCount = extra };
    }

    // ordem das colunas, da esquerda para a direita: Lança · Orvalho · Chama · Frasco · Elixir
    private static Branch[] Branches()
    {
        return new[]
        {
            new Branch
            {
                asset = "LancaDeMercurio", prefix = "Lanca", main = ReagentType.Mercury, second = null,
                upgrades = new[]
                {
                    new Upgrade("Gota Extra", "A lança solta uma gota de mercúrio a mais.", Mods(extra: 1)),
                    new Upgrade("Ponta Afiada", "A ponta da lança corta mais fundo: +20% de dano.", Mods(damage: 0.20f)),
                    new Upgrade("Chuva de Agulhas", "Mais duas gotas caem a cada lançamento.", Mods(extra: 2)),
                    new Upgrade("Lança Viva", "O mercúrio obedece à sua mão: +25% de dano e recarga 15% mais rápida.", Mods(damage: 0.25f, cooldown: 0.15f)),
                },
            },
            new Branch
            {
                asset = "OrvalhoMercurial", prefix = "Orvalho", main = ReagentType.Dew, second = ReagentType.Mercury,
                upgrades = new[]
                {
                    new Upgrade("Névoa Densa", "O orvalho pesa sobre os inimigos: +20% de dano.", Mods(damage: 0.20f)),
                    new Upgrade("Orvalho Ligeiro", "O orvalho se condensa mais rápido: recarga 15% menor.", Mods(cooldown: 0.15f)),
                    new Upgrade("Maré de Mercúrio", "A chuva se espalha: +30% de área.", Mods(radius: 0.30f)),
                    new Upgrade("Céu de Prata", "O céu inteiro chove prata: +25% de dano e +20% de área.", Mods(damage: 0.25f, radius: 0.20f)),
                },
            },
            new Branch
            {
                asset = "ChamaFilosofal", prefix = "Chama", main = ReagentType.Sulfur, second = null,
                upgrades = new[]
                {
                    new Upgrade("Brasa Viva", "O enxofre queima mais quente: +15% de dano.", Mods(damage: 0.15f)),
                    new Upgrade("Labareda Larga", "A explosão de fogo alcança mais longe: +25% de área.", Mods(radius: 0.25f)),
                    new Upgrade("Fogo Purificador", "A chama queima o impuro: +25% de dano e recarga 15% menor.", Mods(damage: 0.25f, cooldown: 0.15f)),
                    new Upgrade("Sol Interior", "Um pequeno sol nasce das suas mãos: +40% de área e +20% de dano.", Mods(damage: 0.20f, radius: 0.40f)),
                },
            },
            new Branch
            {
                asset = "PocaoInstavel", prefix = "Pocao", main = ReagentType.Salt, second = ReagentType.Sulfur,
                upgrades = new[]
                {
                    new Upgrade("Nuvem Maior", "A nuvem tóxica se espalha mais: +25% de área.", Mods(radius: 0.25f)),
                    new Upgrade("Vapor Persistente", "A nuvem demora a se dissipar: +40% de duração.", Mods(duration: 0.40f)),
                    new Upgrade("Mistura Volátil", "Uma receita mais perigosa: +30% de dano e +25% de área.", Mods(damage: 0.30f, radius: 0.25f)),
                    new Upgrade("Reação em Cadeia", "A mistura nunca para de reagir: +50% de duração e recarga 15% menor.", Mods(duration: 0.50f, cooldown: 0.15f)),
                },
            },
            new Branch
            {
                asset = "ElixirVital", prefix = "Elixir", main = ReagentType.Salt, second = ReagentType.Dew,
                upgrades = new[]
                {
                    new Upgrade("Dose Dupla", "Um gole mais generoso: +20% de cura.", Mods(damage: 0.20f)),
                    new Upgrade("Gole Rápido", "Você aprende a preparar o elixir mais rápido: recarga 15% menor.", Mods(cooldown: 0.15f)),
                    new Upgrade("Essência Vital", "A essência da vida, destilada: +30% de cura.", Mods(damage: 0.30f)),
                    new Upgrade("Panaceia", "O remédio para todos os males: +25% de cura e recarga 20% menor.", Mods(damage: 0.25f, cooldown: 0.20f)),
                },
            },
        };
    }

    [MenuItem("Alchemy/Gerar nós do Grimório")]
    public static void Generate()
    {
        GrimoireTreeData tree = AssetDatabase.LoadAssetAtPath<GrimoireTreeData>(TreePath);
        if (tree == null)
        {
            EditorUtility.DisplayDialog("Gerar nós do Grimório", "Não achei o GrimoireTreeData em " + TreePath + ".", "OK");
            return;
        }

        bool overwrite = false;
        if (Directory.Exists(NodesFolder) && Directory.GetFiles(NodesFolder, "*.asset").Length > 0)
        {
            int choice = EditorUtility.DisplayDialogComplex("Gerar nós do Grimório",
                "Já existem nós em " + NodesFolder + ".\n\nSobrescrever apaga os ajustes feitos no Inspector desses nós. " +
                "Manter só cria os que faltam e refaz a lista da árvore.",
                "Manter os ajustes", "Cancelar", "Sobrescrever");
            if (choice == 1)
                return;
            overwrite = choice == 2;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Powers/Nodes"))
            AssetDatabase.CreateFolder(PowersFolder, "Nodes");
        if (!AssetDatabase.IsValidFolder(NodesFolder))
            AssetDatabase.CreateFolder("Assets/Powers/Nodes", "Grimoire");

        var nodes = new List<SkillNode>();
        var columns = new List<PowerData>();
        PowerData chama = null, orvalho = null;

        foreach (Branch b in Branches())
        {
            PowerData power = LoadPower(b.asset);
            if (power == null)
            {
                Debug.LogError("Gerar nós: não achei o poder " + b.asset + ".asset em " + PowersFolder + ". Galho pulado.");
                continue;
            }
            columns.Add(power);
            if (b.asset == "ChamaFilosofal") chama = power;
            if (b.asset == "OrvalhoMercurial") orvalho = power;

            for (int tier = 1; tier <= SkillNode.MaxTier; tier++)
            {
                string file = b.prefix + "_" + tier + (tier == 1 ? "_Aprender" : "_" + FileSafe(b.upgrades[tier - 2].name));
                SkillNode node = GetOrCreate(file, overwrite, out bool fresh);
                if (fresh)
                {
                    node.power = power;
                    node.tier = tier;
                    node.cost = BranchCost(b, tier);
                    if (tier == 1)
                    {
                        node.kind = SkillNode.NodeKind.Power;
                        node.nodeName = power.powerName;
                        node.description = "Aprende " + power.powerName + ".";
                    }
                    else
                    {
                        Upgrade u = b.upgrades[tier - 2];
                        node.kind = SkillNode.NodeKind.Upgrade;
                        node.nodeName = u.name;
                        node.description = u.description;
                        node.modifiers = u.mods;
                    }
                    EditorUtility.SetDirty(node);
                }
                nodes.Add(node);
            }
        }

        // fusão: Chama + Orvalho (os dois no tier III) ensinam o Vapor Escaldante
        PowerData vapor = LoadPower("VaporEscaldante");
        if (vapor == null)
        {
            Debug.Log("Gerar nós: o poder VaporEscaldante ainda não existe, a fusão ficou de fora. Rode o menu de novo depois de criá-lo.");
        }
        else if (chama != null && orvalho != null)
        {
            SkillNode fusion = GetOrCreate("Fusao_VaporEscaldante", overwrite, out bool fresh);
            if (fresh)
            {
                fusion.kind = SkillNode.NodeKind.Fusion;
                fusion.nodeName = vapor.powerName;
                fusion.description = "Funde a Chama Filosofal com o Orvalho Mercurial: aprende " + vapor.powerName + ".";
                fusion.requiredPowers = new[] { chama, orvalho };
                fusion.requiredLevel = 3;
                fusion.grantsPower = vapor;
                fusion.cost = new[] { Cost(ReagentType.Sulfur, 8), Cost(ReagentType.Dew, 8) };
                EditorUtility.SetDirty(fusion);
            }
            nodes.Add(fusion);
        }

        // fileira de Ouro do topo
        SkillNode slotGold = GetOrCreate("Ouro_EspacoOuro", overwrite, out bool f1);
        if (f1)
        {
            slotGold.kind = SkillNode.NodeKind.Slot;
            slotGold.nodeName = "Espaço de Ouro";
            slotGold.description = "Abre mais um espaço de poder, pago em Ouro. Escolha este ou o Espaço do Nível: só um dos dois.";
            slotGold.requiredPlayerLevel = 5;
            slotGold.cost = new[] { Cost(ReagentType.Gold, 2) };
            EditorUtility.SetDirty(slotGold);
        }
        nodes.Add(slotGold);

        SkillNode slotLevel = GetOrCreate("Ouro_EspacoNivel", overwrite, out bool f2);
        if (f2)
        {
            slotLevel.kind = SkillNode.NodeKind.Slot;
            slotLevel.nodeName = "Espaço do Nível";
            slotLevel.description = "Abre mais um espaço de poder de graça, mas pede um nível alto. Escolha este ou o Espaço de Ouro: só um dos dois.";
            slotLevel.requiredPlayerLevel = 10;
            slotLevel.cost = new ReagentCost[0];
            EditorUtility.SetDirty(slotLevel);
        }
        nodes.Add(slotLevel);

        SkillNode stone = GetOrCreate("Ouro_PedraFilosofal", overwrite, out bool f3);
        if (f3)
        {
            stone.kind = SkillNode.NodeKind.Stone;
            stone.nodeName = "Pedra Filosofal";
            stone.description = "O fim da Grande Obra. Use com X: 3 segundos sem levar dano. A Pedra se gasta, mas pode ser comprada de novo.";
            stone.requiredPlayerLevel = 8;
            stone.requiredAnyPowerLevel = SkillNode.MaxTier; // algum galho no tier V
            stone.cost = new[] { Cost(ReagentType.Gold, 3) };
            EditorUtility.SetDirty(stone);
        }
        nodes.Add(stone);

        // a árvore passa a ter só estes nós (os nós de teste saem da lista, mas os arquivos continuam)
        Undo.RecordObject(tree, "Gerar nós do Grimório");
        tree.branches = columns.ToArray();
        tree.nodes = nodes.ToArray();
        EditorUtility.SetDirty(tree);
        AssetDatabase.SaveAssets();

        Selection.activeObject = tree;
        Debug.Log("Gerar nós: " + nodes.Count + " nós na árvore, " + columns.Count + " colunas. Confira com ⋮ > Verificar árvore.");
    }

    private static PowerData LoadPower(string assetName)
    {
        return AssetDatabase.LoadAssetAtPath<PowerData>(PowersFolder + "/" + assetName + ".asset");
    }

    // carrega o nó se já existe (fresh = false), ou cria um novo (fresh = true).
    // Com overwrite, o nó existente é zerado e preenchido de novo (o arquivo e as referências continuam os mesmos).
    private static SkillNode GetOrCreate(string file, bool overwrite, out bool fresh)
    {
        string path = NodesFolder + "/" + file + ".asset";
        SkillNode node = AssetDatabase.LoadAssetAtPath<SkillNode>(path);
        if (node != null)
        {
            fresh = overwrite;
            if (overwrite)
            {
                SkillNode blank = ScriptableObject.CreateInstance<SkillNode>();
                EditorUtility.CopySerialized(blank, node);
                Object.DestroyImmediate(blank);
                node.name = file;
            }
            return node;
        }

        node = ScriptableObject.CreateInstance<SkillNode>();
        AssetDatabase.CreateAsset(node, path);
        fresh = true;
        return node;
    }

    private static ReagentCost[] BranchCost(Branch b, int tier)
    {
        int main = TierCost[tier, 0];
        int second = TierCost[tier, 1];
        if (b.second == null)
            return new[] { Cost(b.main, main + second) };
        return new[] { Cost(b.main, main), Cost(b.second.Value, second) };
    }

    private static ReagentCost Cost(ReagentType type, int amount)
    {
        return new ReagentCost { type = type, amount = amount };
    }

    // nome de arquivo sem acento nem espaço: "Névoa Densa" -> "NevoaDensa"
    private static string FileSafe(string text)
    {
        string normalized = text.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (char c in normalized)
        {
            if (char.IsLetterOrDigit(c) && c < 128)
                sb.Append(c);
        }
        return sb.ToString();
    }
}
