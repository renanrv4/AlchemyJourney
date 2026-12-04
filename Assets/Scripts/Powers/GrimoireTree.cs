using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Mapa da árvore do Grimório na página esquerda, desenhado como árvore genealógica:
// a raiz embaixo sobe num tronco até uma barra que se divide em um galho (coluna) por poder,
// os tiers sobem em linha reta (a maestria, IV e V, em roxo), cada fusão pende de uma barra
// que une os dois pais, e os nós de Ouro (losangos) ficam no topo. Só linhas retas e em ângulo reto.
// Passar o mouse mostra o nó na página direita; clicar deixa o nó escolhido.
// Não é um componente: o PowerUI cria esta classe e chama Refresh (algo mudou) e Tick (todo frame).
public class GrimoireTree
{
    // posições em fração da página (0 = esquerda/embaixo, 1 = direita/em cima); índice = tier
    private static readonly float[] TierY = { 0f, 0.09f, 0.2475f, 0.37f, 0.4925f, 0.615f }; // o tier I fica mais perto da barra
    private const float BarY = 0.01f;   // barra onde o tronco se divide nos galhos
    private const float SlotY = 0.725f; // os dois espaços de poder (+1), lado a lado
    private const float StoneY = 0.80f; // a Pedra Filosofal, acima deles

    // as duas páginas se alinham: o título da esquerda na altura do nome da direita,
    // e a raiz da árvore na altura da bolsa de reagentes (pixels, a partir do topo / do pé da página)
    internal const float TitleTop = -34f;
    internal const float TitleHeight = 64f;
    internal const float FootY = -30f; // abaixo da área da página: a raiz desce até a borda do papel

    private const float PowerNodeSize = 80f;
    private const float NodeSize = 58f;
    private const float FusionSize = 50f;
    private const float GoldSize = 54f;
    private const float RootSize = 34f;
    private const float LineWidth = 5f;

    // maestria (tiers IV e V) em roxo: comprado fica roxo forte, o resto leva um tom roxo por cima do status
    private static readonly Color MasteryPurchased = new Color(0.82f, 0.55f, 1f);
    private static readonly Color MasteryTint = new Color(0.80f, 0.62f, 1f);

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private class NodeView
    {
        public SkillNode node;
        public Image frame;
        public Text mark;
        public string label;
        public Text level; // só na base do galho (tier I): "Nv 2"
    }

    // um pedaço reto de linha; fica dourado quando isLit diz que o caminho dele foi comprado
    private class LineView
    {
        public Image image;
        public Func<bool> isLit;
    }

    private readonly PowerUI ui;
    private readonly PowerManager powerManager;
    private readonly RectTransform linesRoot;
    private readonly RectTransform nodesRoot;
    private readonly Image selectionGlow;
    private readonly Vector2 size;
    private readonly List<NodeView> views = new List<NodeView>();
    private readonly List<LineView> lines = new List<LineView>();

    private SkillNode selected;
    private SkillNode hovered;

    // o nó mostrado na página direita: o do mouse, ou o escolhido com clique
    public SkillNode ShownNode => hovered != null ? hovered : selected;
    public event Action<SkillNode> OnShownNodeChanged;

    // nós de baixo para cima (o PowerUI usa para a animação de abrir o livro)
    public IEnumerable<RectTransform> NodeRects =>
        views.Select(v => v.frame.rectTransform).OrderBy(r => r.anchoredPosition.y);

    public GrimoireTree(PowerUI ui, PowerManager powerManager, RectTransform page)
    {
        this.ui = ui;
        this.powerManager = powerManager;

        RectTransform root = ui.NewRect("Tree", page);
        PowerUI.Stretch(root);
        size = page.rect.size; // o livro tem tamanho fixo, então a página já sabe o dela

        // ordem importa: faixas e linhas atrás, depois o brilho da seleção, depois os nós
        linesRoot = ui.NewRect("Lines", root);
        PowerUI.Stretch(linesRoot);

        selectionGlow = ui.NewImage("Selection", root, ui.ReadyColor, ui.SlotSprite);
        selectionGlow.raycastTarget = false;
        selectionGlow.enabled = false;

        nodesRoot = ui.NewRect("Nodes", root);
        PowerUI.Stretch(nodesRoot);

        Build();

        // começa mostrando a base do primeiro galho
        selected = views.Select(v => v.node).FirstOrDefault(n => n.kind == SkillNode.NodeKind.Power)
                   ?? views.Select(v => v.node).FirstOrDefault();
    }

    // ---------- montagem ----------

    private void Build()
    {
        GrimoireTreeData data = powerManager.Tree;
        if (data == null || data.branches == null || data.branches.Length == 0)
        {
            Text empty = ui.NewText("Empty", nodesRoot, "<i>A árvore ainda não foi montada.</i>", 24, ui.InkColor, TextAnchor.MiddleCenter);
            PowerUI.Stretch(empty.rectTransform);
            return;
        }

        int columns = data.branches.Length;
        Vector2 rootPos = new Vector2(0.5f * size.x, FootY);

        // base de cada galho (tier I), para acender o tronco e a barra
        SkillNode[] bases = data.branches.Select(p => p != null ? data.GetBranchNode(p, 1) : null).ToArray();

        // tronco: raiz → barra (aceso quando qualquer poder foi aprendido)
        AddLine(rootPos, Pos(0.5f, BarY), () => bases.Any(Bought));

        // barra: um pedaço entre cada par de pontos vizinhos (raiz e colunas), sem sobrepor.
        // Cada pedaço acende se algum galho além dele, do mesmo lado da raiz, já foi aprendido.
        for (int c = 0; c < columns; c++)
        {
            float x = ColumnX(c, columns);
            if (Mathf.Approximately(x, 0.5f))
                continue;

            int column = c;
            bool left = x < 0.5f;
            float inner = left ? Mathf.Min(0.5f, ColumnX(c + 1, columns)) : Mathf.Max(0.5f, ColumnX(c - 1, columns));
            AddLine(Pos(inner, BarY), Pos(x, BarY),
                () => Enumerable.Range(0, columns).Any(i => (left ? i <= column : i >= column) && Bought(bases[i])));
        }

        // galhos: barra → tier I → II → ... → V, em linha reta (o nome do poder aparece ao passar o mouse)
        for (int c = 0; c < columns; c++)
        {
            PowerData power = data.branches[c];
            if (power == null)
                continue;

            float x = ColumnX(c, columns);
            float fromY = BarY;
            foreach (SkillNode node in data.BranchNodes(power))
            {
                float y = TierY[Mathf.Clamp(node.tier, 1, SkillNode.MaxTier)];
                SkillNode current = node;
                AddLine(Pos(x, fromY), Pos(x, y), () => Bought(current));

                bool isBase = node.kind == SkillNode.NodeKind.Power;
                Sprite icon = node.icon != null ? node.icon : isBase ? power.icon : null;
                AddNode(node, Pos(x, y), isBase ? PowerNodeSize : NodeSize, GrimoireTree.Roman(node.tier), icon, false);
                fromY = y;
            }
        }

        // fusões: uma barra une os dois pais no tier pedido, e a fusão pende do meio dela,
        // entre aquele tier e o de cima
        foreach (SkillNode fusion in data.AllNodes.Where(n => n.IsFusion))
        {
            PowerData[] parents = (fusion.requiredPowers ?? new PowerData[0]).Where(p => p != null).Distinct().ToArray();
            int[] parentColumns = parents.Select(data.ColumnOf).Where(c => c >= 0).ToArray();
            int tier = Mathf.Clamp(fusion.requiredLevel, 1, SkillNode.MaxTier - 1);

            float x = parentColumns.Length > 0 ? parentColumns.Average(c => ColumnX(c, columns)) : 0.5f;
            float barY = TierY[tier];
            float y = (TierY[tier] + TierY[tier + 1]) * 0.5f;

            SkillNode[] anchors = parents.Select(p => data.BranchNodes(p).LastOrDefault(n => n.tier <= tier)).ToArray();
            foreach (SkillNode anchor in anchors)
            {
                int column = data.ColumnOf(anchor != null ? anchor.power : null);
                if (column < 0)
                    continue;

                SkillNode parentNode = anchor;
                AddLine(Pos(ColumnX(column, columns), barY), Pos(x, barY), () => Bought(parentNode));
            }

            SkillNode fusionNode = fusion;
            AddLine(Pos(x, barY), Pos(x, y), () => Bought(fusionNode));

            Sprite icon = fusion.icon != null ? fusion.icon : fusion.grantsPower != null ? fusion.grantsPower.icon : null;
            AddNode(fusion, Pos(x, y), FusionSize, "F", icon, true);
        }

        // nós de Ouro no topo, em losango como as fusões: os espaços (+1) lado a lado, a Pedra acima deles
        List<SkillNode> slots = data.AllNodes.Where(n => n.kind == SkillNode.NodeKind.Slot).ToList();
        for (int i = 0; i < slots.Count; i++)
        {
            float x = slots.Count == 1 ? 0.5f : Mathf.Lerp(0.3f, 0.7f, i / (slots.Count - 1f));
            AddNode(slots[i], Pos(x, SlotY), GoldSize, "+1", slots[i].icon, true);
        }

        List<SkillNode> stones = data.AllNodes.Where(n => n.kind == SkillNode.NodeKind.Stone).ToList();
        for (int i = 0; i < stones.Count; i++)
            AddNode(stones[i], Pos((i + 1f) / (stones.Count + 1f), StoneY), GoldSize, "P", stones[i].icon, true);

        // a raiz por cima das linhas que saem dela
        Image rootImage = ui.NewImage("Root", nodesRoot, ui.ReadyColor, ui.SlotSprite);
        PowerUI.PlaceFixed(rootImage.rectTransform, Vector2.zero, Center, rootPos, Vector2.one * RootSize);
        rootImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
        rootImage.raycastTarget = false;
    }

    private Vector2 Pos(float x, float y) => new Vector2(x * size.x, y * size.y);

    private static float ColumnX(int column, int columns) => (column + 0.5f) / columns;

    private void AddNode(SkillNode node, Vector2 position, float nodeSize, string label, Sprite icon, bool diamond)
    {
        Image frame = ui.NewImage("Node_" + node.name, nodesRoot, Color.white, ui.SlotSprite);
        PowerUI.PlaceFixed(frame.rectTransform, Vector2.zero, Center, position, Vector2.one * nodeSize);
        if (diamond)
            frame.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);

        Button button = frame.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.transition = Selectable.Transition.None; // a cor vem do status do nó
        button.onClick.AddListener(() => Select(node));

        GrimoireNodeHover hover = frame.gameObject.AddComponent<GrimoireNodeHover>();
        hover.OnEnter = () => SetHovered(node);
        hover.OnExit = () => { if (hovered == node) SetHovered(null); };

        if (!ui.ArtSlots)
        {
            Image background = ui.NewImage("Bg", frame.transform, new Color(0.10f, 0.08f, 0.06f));
            PowerUI.Stretch(background.rectTransform, 5f);
            background.raycastTarget = false;
        }

        if (icon != null)
        {
            Image iconImage = ui.NewImage("Icon", frame.transform, Color.white, icon);
            PowerUI.Stretch(iconImage.rectTransform, nodeSize * 0.16f);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            if (diamond)
                iconImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, -45f);
        }

        Text mark = ui.NewText("Mark", frame.transform, "", Mathf.RoundToInt(nodeSize * 0.4f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        PowerUI.Stretch(mark.rectTransform);
        PowerUI.AddOutline(mark);
        if (diamond)
            mark.rectTransform.localEulerAngles = new Vector3(0f, 0f, -45f);

        // base do galho: selo com o nível do poder no canto
        Text level = null;
        if (node.kind == SkillNode.NodeKind.Power)
            level = ui.AddLevelBadge(frame.transform, new Vector2(1f, 0f), new Vector2(14f, -12f));

        views.Add(new NodeView { node = node, frame = frame, mark = mark, label = icon != null ? "" : label, level = level });
    }

    private bool Bought(SkillNode node) => node != null && powerManager.IsNodePurchased(node);

    // pedaço de linha reta de a até b (os nós ficam por cima e escondem as pontas)
    private void AddLine(Vector2 a, Vector2 b, Func<bool> isLit)
    {
        Image line = ui.NewImage("Line", linesRoot, Color.white);
        RectTransform rect = line.rectTransform;
        Vector2 delta = b - a;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = a - delta.normalized * (LineWidth * 0.5f); // começa meia espessura antes
        rect.sizeDelta = new Vector2(delta.magnitude + LineWidth, LineWidth); // + espessura: os cantos se fecham
        rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        line.raycastTarget = false;

        lines.Add(new LineView { image = line, isLit = isLit });
    }

    // ---------- seleção e mouse ----------

    private void Select(SkillNode node)
    {
        if (selected != node)
            Sound.Play("page");

        selected = node;
        Refresh();
        OnShownNodeChanged?.Invoke(ShownNode);
    }

    private void SetHovered(SkillNode node)
    {
        if (hovered == node)
            return;

        hovered = node;
        OnShownNodeChanged?.Invoke(ShownNode);
    }

    // livro fechou: esquece o mouse (senão o último nó fica "preso")
    public void ClearHover()
    {
        hovered = null;
    }

    // ---------- estado ----------

    public void Refresh()
    {
        Color dim = new Color(ui.InkColor.r, ui.InkColor.g, ui.InkColor.b, 0.3f);

        foreach (LineView line in lines)
        {
            line.image.color = line.isLit() ? ui.ReadyColor : dim;
        }

        foreach (NodeView view in views)
        {
            PowerManager.NodeStatus status = powerManager.GetNodeStatus(view.node);
            bool mastery = view.node.IsBranchNode && view.node.tier >= powerManager.MasteryTier;

            if (mastery && status == PowerManager.NodeStatus.Purchased)
                view.frame.color = MasteryPurchased;
            else
                view.frame.color = mastery ? StatusTint(status) * MasteryTint : StatusTint(status);

            view.mark.text = status == PowerManager.NodeStatus.Sealed ? "X" : view.label;

            if (view.level != null)
            {
                int level = powerManager.GetLevel(powerManager.IndexOf(view.node.power));
                view.level.text = "Nv " + level;
                view.level.transform.parent.gameObject.SetActive(level > 0); // o selo só aparece depois de aprender
            }
        }

        NodeView current = views.FirstOrDefault(v => v.node == selected);
        selectionGlow.enabled = current != null;

        if (current != null)
        {
            RectTransform rect = current.frame.rectTransform;
            PowerUI.PlaceFixed(selectionGlow.rectTransform, Vector2.zero, Center, rect.anchoredPosition, rect.sizeDelta + Vector2.one * 18f);
            selectionGlow.rectTransform.localEulerAngles = rect.localEulerAngles;
        }
    }

    // os nós que dá para comprar pulsam; o nó do mouse cresce um pouco
    public void Tick()
    {
        float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f);

        foreach (NodeView view in views)
        {
            bool available = powerManager.GetNodeStatus(view.node) == PowerManager.NodeStatus.Available;
            float scale = view.node == hovered ? 1.1f : available ? pulse : 1f;
            view.frame.rectTransform.localScale = Vector3.one * scale;
        }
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

    internal static string Roman(int tier)
    {
        switch (tier)
        {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            case 4: return "IV";
            case 5: return "V";
            default: return tier.ToString();
        }
    }
}
