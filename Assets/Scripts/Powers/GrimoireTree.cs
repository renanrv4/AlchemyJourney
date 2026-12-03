using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Árvore de um poder no Grimório: 3 galhos (colunas) x 3 tiers (linhas) e, embaixo, as fusões.
// Não é um componente: o PowerUI cria esta classe dentro da página direita
// e chama Show (trocou de poder / algo mudou) e Tick (todo frame com o livro aberto).
public class GrimoireTree
{
    private const float NodeSize = 70f;
    private const float ColumnGap = 150f;
    private const float FirstTierY = -112f;
    private const float TierGap = 86f;
    private const float FusionTitleY = -364f;
    private const float FusionSize = 60f;
    private const float FusionY = -394f;
    private const float InfoY = -462f;
    private const float InfoHeight = 116f;
    private const float BuyY = -584f;

    private static readonly Vector2 Top = new Vector2(0.5f, 1f);

    private class NodeView
    {
        public SkillNode node;
        public Image frame;
        public Text mark;
        public string label;
    }

    private readonly PowerUI ui;
    private readonly PowerManager powerManager;
    private readonly RectTransform root;
    private readonly RectTransform linesRoot;
    private readonly RectTransform nodesRoot;
    private readonly Image selectionGlow;
    private readonly Text fusionTitle;
    private readonly Text infoText;
    private readonly Button buyButton;
    private readonly Text buyLabel;
    private readonly List<NodeView> views = new List<NodeView>();

    private int powerIndex = -1;
    private SkillNode selected;

    public GrimoireTree(PowerUI ui, PowerManager powerManager, RectTransform page)
    {
        this.ui = ui;
        this.powerManager = powerManager;

        root = ui.NewRect("Tree", page);
        PowerUI.Stretch(root);

        // ordem importa: linhas atrás, depois o brilho da seleção, depois os nós
        linesRoot = ui.NewRect("Lines", root);
        PowerUI.Stretch(linesRoot);

        selectionGlow = ui.NewImage("Selection", root, ui.ReadyColor);
        selectionGlow.raycastTarget = false;
        selectionGlow.enabled = false;

        nodesRoot = ui.NewRect("Nodes", root);
        PowerUI.Stretch(nodesRoot);

        fusionTitle = ui.NewText("FusionTitle", root, "Fusão (só uma por partida)", 21, ui.InkColor, TextAnchor.MiddleCenter, FontStyle.Italic);
        PowerUI.PlaceTop(fusionTitle.rectTransform, FusionTitleY, 28f);

        infoText = ui.NewText("Info", root, "", 21, ui.InkColor, TextAnchor.UpperCenter);
        infoText.lineSpacing = 0.95f;
        PowerUI.PlaceTop(infoText.rectTransform, InfoY, InfoHeight, 10f);

        buyButton = ui.NewButton("BuyNode", root, "Aprender", 30, out buyLabel);
        PowerUI.PlaceFixed((RectTransform)buyButton.transform, Top, Top, new Vector2(0f, BuyY), new Vector2(290f, 76f));
        buyButton.onClick.AddListener(() =>
        {
            if (selected != null)
                powerManager.TryPurchaseNode(selected); // o PowerManager avisa a interface, que chama Show de novo
        });

        root.gameObject.SetActive(false);
    }

    public bool Visible
    {
        get => root.gameObject.activeSelf;
        set => root.gameObject.SetActive(value);
    }

    // mostra a árvore do poder; só remonta os botões quando o poder muda
    public void Show(int index)
    {
        if (index != powerIndex)
        {
            powerIndex = index;
            Rebuild();
        }

        Refresh();
    }

    // os nós disponíveis pulsam de leve
    public void Tick()
    {
        if (!Visible)
            return;

        float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f);

        foreach (NodeView view in views)
        {
            bool available = powerManager.GetNodeStatus(view.node) == PowerManager.NodeStatus.Available;
            view.frame.rectTransform.localScale = Vector3.one * (available ? pulse : 1f);
        }
    }

    // ---------- montagem ----------

    private void Rebuild()
    {
        foreach (Transform child in linesRoot)
            Object.Destroy(child.gameObject);
        foreach (Transform child in nodesRoot)
            Object.Destroy(child.gameObject);
        views.Clear();
        selected = null;

        List<SkillNode> nodes = powerManager.NodesOf(powerIndex).ToList();
        List<SkillNode> branchNodes = nodes.Where(n => !n.IsFusion).ToList();
        List<SkillNode> fusions = nodes.Where(n => n.IsFusion).ToList();

        // linhas ligando cada tier ao anterior do mesmo galho
        foreach (SkillNode node in branchNodes)
            if (node.tier > 1 && branchNodes.Any(n => n.branch == node.branch && n.tier == node.tier - 1))
                AddLine(node.branch, node.tier);

        foreach (SkillNode node in branchNodes)
            AddNode(node, BranchPosition(node.branch, node.tier), NodeSize, Roman(node.tier));

        // fusões centralizadas numa linha embaixo
        fusionTitle.gameObject.SetActive(fusions.Count > 0);
        for (int i = 0; i < fusions.Count; i++)
        {
            float x = (i - (fusions.Count - 1) * 0.5f) * (FusionSize + 26f);
            AddNode(fusions[i], new Vector2(x, FusionY), FusionSize, "F");
        }

        if (views.Count > 0)
            selected = views[0].node;
    }

    private static Vector2 BranchPosition(int branch, int tier)
    {
        return new Vector2((branch - 1) * ColumnGap, FirstTierY - (tier - 1) * TierGap);
    }

    private void AddNode(SkillNode node, Vector2 position, float size, string label)
    {
        Image frame = ui.NewImage("Node_" + node.nodeName, nodesRoot, Color.white, ui.SlotSprite);
        PowerUI.PlaceFixed(frame.rectTransform, Top, Top, position, Vector2.one * size);

        Button button = frame.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.onClick.AddListener(() =>
        {
            selected = node;
            Sound.Play("page");
            Refresh();
        });

        if (!ui.ArtSlots)
        {
            Image background = ui.NewImage("Bg", frame.transform, new Color(0.10f, 0.08f, 0.06f));
            PowerUI.Stretch(background.rectTransform, 5f);
            background.raycastTarget = false;
        }

        if (node.icon != null)
        {
            Image icon = ui.NewImage("Icon", frame.transform, Color.white, node.icon);
            PowerUI.Stretch(icon.rectTransform, size * 0.16f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        Text mark = ui.NewText("Mark", frame.transform, "", Mathf.RoundToInt(size * 0.4f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        PowerUI.Stretch(mark.rectTransform);
        PowerUI.AddOutline(mark);

        views.Add(new NodeView { node = node, frame = frame, mark = mark, label = node.icon != null ? "" : label });
    }

    private void AddLine(int branch, int tier)
    {
        Vector2 below = BranchPosition(branch, tier);
        Vector2 above = BranchPosition(branch, tier - 1);

        Image line = ui.NewImage("Line", linesRoot, new Color(ui.InkColor.r, ui.InkColor.g, ui.InkColor.b, 0.45f));
        float top = above.y - NodeSize;   // base do nó de cima
        float length = top - below.y;     // até o topo do nó de baixo
        PowerUI.PlaceFixed(line.rectTransform, Top, Top, new Vector2(above.x, top), new Vector2(4f, length));
        line.raycastTarget = false;
    }

    // ---------- estado ----------

    private void Refresh()
    {
        if (powerIndex < 0)
            return;

        foreach (NodeView view in views)
        {
            PowerManager.NodeStatus status = powerManager.GetNodeStatus(view.node);
            view.frame.color = StatusTint(status);
            view.mark.text = status == PowerManager.NodeStatus.Sealed ? "X" : view.label;
        }

        NodeView current = views.FirstOrDefault(v => v.node == selected);
        selectionGlow.enabled = current != null;

        if (current != null)
        {
            RectTransform rect = current.frame.rectTransform;
            PowerUI.PlaceFixed(selectionGlow.rectTransform, Top, Top,
                rect.anchoredPosition + new Vector2(0f, 8f), rect.sizeDelta + Vector2.one * 16f);
        }

        if (views.Count == 0)
        {
            infoText.text = "<i>Este poder ainda não tem árvore.</i>";
            buyButton.gameObject.SetActive(false);
            return;
        }

        infoText.text = selected != null ? Describe(selected) : "";

        buyButton.gameObject.SetActive(selected != null);
        buyButton.interactable = selected != null && powerManager.CanPurchaseNode(selected);
        buyLabel.text = selected != null && powerManager.IsNodePurchased(selected) ? "Aprendido" : "Aprender";
    }

    private static Color StatusTint(PowerManager.NodeStatus status)
    {
        switch (status)
        {
            case PowerManager.NodeStatus.Purchased: return new Color(1f, 0.85f, 0.4f);
            case PowerManager.NodeStatus.Available: return Color.white;
            case PowerManager.NodeStatus.CannotAfford: return new Color(0.75f, 0.72f, 0.68f);
            case PowerManager.NodeStatus.Locked: return new Color(0.5f, 0.45f, 0.4f, 0.85f);
            default: return new Color(0.28f, 0.22f, 0.18f, 0.7f); // Sealed
        }
    }

    // ---------- textos ----------

    private string Describe(SkillNode node)
    {
        string text = "<b>" + node.nodeName + "</b>\n" + node.description + "\n";

        switch (powerManager.GetNodeStatus(node))
        {
            case PowerManager.NodeStatus.Purchased:
                return text + "<color=#2E6B2E><i>Aprendido</i></color>";

            case PowerManager.NodeStatus.Sealed:
                return text + "<color=#A01828><i>" +
                       (node.IsFusion ? "Fechado: você já escolheu outra fusão." : "Fechado: você escolheu outros galhos.") +
                       "</i></color>";

            case PowerManager.NodeStatus.Locked:
                return text + "<i>" + Requirement(node) + "</i>";

            default:
                return text + Costs(node);
        }
    }

    private string Costs(SkillNode node)
    {
        if (node.cost == null || node.cost.Length == 0)
            return "<i>Grátis</i>";

        return string.Join("\n", node.cost.Select(c => ui.CostLine(c.type, c.amount)));
    }

    // lista só o que ainda falta
    private string Requirement(SkillNode node)
    {
        List<string> missing = new List<string>();
        int level = Mathf.Max(1, node.requiredLevel);

        if (!node.IsFusion)
        {
            if (powerManager.GetLevel(powerIndex) < level)
                missing.Add(powerManager.GetPower(powerIndex).powerName + " nível " + level);

            bool previousBought = node.tier <= 1 || powerManager.NodesOf(powerIndex).Any(n =>
                !n.IsFusion && n.branch == node.branch && n.tier == node.tier - 1 && powerManager.IsNodePurchased(n));

            if (!previousBought)
                missing.Add("o nó " + Roman(node.tier - 1) + " deste galho");
        }

        if (node.requiredPowers != null)
            foreach (PowerData power in node.requiredPowers)
                if (power != null && LevelOf(power) < level)
                    missing.Add(power.powerName + " nível " + level);

        return missing.Count > 0 ? "Requer: " + string.Join(", ", missing.Distinct()) : "";
    }

    private int LevelOf(PowerData power)
    {
        for (int i = 0; i < powerManager.PowerCount; i++)
            if (powerManager.GetPower(i) == power)
                return powerManager.GetLevel(i);

        return 0;
    }

    private static string Roman(int tier)
    {
        switch (tier)
        {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            default: return tier.ToString();
        }
    }
}