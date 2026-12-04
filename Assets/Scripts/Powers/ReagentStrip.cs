using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Fileira de reagentes desenhada com os símbolos: [símbolo] 12   [símbolo] 40 ...
// Usada na placa do HUD, no custo do nó e na bolsa da página direita do Grimório.
// O símbolo de cada reagente vem do PowerUI (campo Reagent Icons; sem arte, um losango na cor do reagente).
// Não é um componente: quem usa cria a fileira e chama Set com o que mostrar.
public class ReagentStrip
{
    public struct Entry
    {
        public ReagentType type;
        public string text;
        public Color color;

        public Entry(ReagentType type, string text, Color color)
        {
            this.type = type;
            this.text = text;
            this.color = color;
        }
    }

    private class Cell
    {
        public GameObject root;
        public Image icon;
        public Text label;
    }

    private const float Spacing = 8f;

    private readonly PowerUI ui;
    private readonly RectTransform root;
    private readonly GridLayoutGroup grid;
    private readonly Vector2 cellSize;
    private readonly int columns;
    private readonly int fontSize;
    private readonly bool onDark;
    private readonly List<Cell> cells = new List<Cell>();
    private readonly List<ReagentType> cellTypes = new List<ReagentType>();

    // nome do reagente ao passar o mouse no símbolo
    private Image tooltip;
    private Text tooltipText;

    public RectTransform Rect => root;

    // columns = quantos por linha; onDark = fundo escuro (HUD), com contorno nas letras
    public ReagentStrip(PowerUI ui, Transform parent, string name, Vector2 cellSize, int columns, int fontSize, bool onDark)
    {
        this.ui = ui;
        this.cellSize = cellSize;
        this.columns = Mathf.Max(1, columns);
        this.fontSize = fontSize;
        this.onDark = onDark;

        root = ui.NewRect(name, parent);
        grid = root.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = cellSize;
        grid.spacing = new Vector2(Spacing, Spacing * 0.5f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = this.columns;
        grid.childAlignment = TextAnchor.MiddleCenter;
    }

    // altura que a fileira ocupa com 'count' reagentes
    public float HeightFor(int count)
    {
        int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)columns));
        return rows * cellSize.y + (rows - 1) * grid.spacing.y;
    }

    public void Set(IList<Entry> entries)
    {
        while (cells.Count < entries.Count)
        {
            cells.Add(NewCell(cells.Count));
            cellTypes.Add(default);
        }

        for (int i = 0; i < cells.Count; i++)
        {
            bool used = i < entries.Count;
            cells[i].root.SetActive(used);
            if (!used)
                continue;

            cellTypes[i] = entries[i].type;
            ui.PaintReagentIcon(cells[i].icon, entries[i].type, onDark);
            cells[i].label.text = entries[i].text;
            cells[i].label.color = entries[i].color;
        }
    }

    private Cell NewCell(int index)
    {
        // fundo invisível: a célula inteira recebe o mouse
        Image hitArea = ui.NewImage("Reagent", root, Color.clear);
        RectTransform cell = hitArea.rectTransform;
        float iconSize = cellSize.y;

        GrimoireNodeHover hover = cell.gameObject.AddComponent<GrimoireNodeHover>();
        hover.OnEnter = () => ShowTooltip(cell, PowerUI.ReagentName(cellTypes[index]));
        hover.OnExit = HideTooltip;

        Image icon = ui.NewImage("Icon", cell, Color.white);
        PowerUI.PlaceFixed(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(iconSize * 0.5f, 0f), Vector2.one * iconSize);
        icon.raycastTarget = false;

        Text label = ui.NewText("Amount", cell, "", fontSize, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(iconSize + 6f, 0f);
        rect.offsetMax = Vector2.zero;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (onDark)
            PowerUI.AddOutline(label);

        return new Cell { root = cell.gameObject, icon = icon, label = label };
    }

    // etiqueta com o nome: acima da célula no livro, abaixo no HUD (que fica colado no topo da tela)
    private void ShowTooltip(RectTransform cell, string text)
    {
        if (tooltip == null)
        {
            tooltip = ui.NewImage("Tooltip", root, new Color(0.12f, 0.08f, 0.05f, 0.92f));
            tooltip.raycastTarget = false;
            tooltip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // fora da grade

            tooltipText = ui.NewText("Text", tooltip.transform, "", 22, new Color(1f, 0.93f, 0.75f), TextAnchor.MiddleCenter);
            PowerUI.Stretch(tooltipText.rectTransform);
            tooltipText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        tooltipText.text = text;
        RectTransform rect = tooltip.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, onDark ? 1f : 0f);
        rect.sizeDelta = new Vector2(tooltipText.preferredWidth + 24f, 34f);

        Vector2 center = root.InverseTransformPoint(cell.TransformPoint(cell.rect.center));
        float edge = cellSize.y * 0.5f + 4f;
        rect.anchoredPosition = center + new Vector2(0f, onDark ? -edge : edge) - root.rect.center;

        tooltip.transform.SetAsLastSibling(); // desenha por cima das outras células
        tooltip.gameObject.SetActive(true);
    }

    private void HideTooltip()
    {
        if (tooltip != null)
            tooltip.gameObject.SetActive(false);
    }
}
