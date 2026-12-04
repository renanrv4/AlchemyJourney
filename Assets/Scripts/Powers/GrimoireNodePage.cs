using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Página direita do Grimório: mostra o nó da árvore que está sob o mouse (ou o escolhido).
// Um bloco só, de cima para baixo: nome, enfeite, descrição (e a história, nos poderes),
// a caixa com os números, o custo em símbolos e o botão. O bloco fica centrado na altura livre,
// e a bolsa de reagentes fica no pé da página. Não é um componente: o PowerUI cria esta classe e chama Show.
public class GrimoireNodePage
{
    private const int DescriptionSize = 28;
    private const int LoreSize = 24;
    private const int StatsSize = 26;

    // margem de cada lado: o conteúdo ocupa uma coluna de uns 410 px no meio da página
    private const float SideInset = 58f;

    // alturas e folgas do bloco
    private const float NameHeight = 64f;
    private const float DividerHeight = 30f;
    private const float CostHeight = 40f;
    private const float ButtonHeight = 70f;
    private const float StatsPadding = 14f;
    private const float Gap = 14f;

    // pé da página, medido a partir de baixo: a bolsa fica centrada na altura da raiz da árvore
    private const float BagHeight = 38f;
    private const float BagBottom = GrimoireTree.FootY - BagHeight * 0.5f;
    private const float BagDividerBottom = BagBottom + BagHeight + 16f + DividerHeight; // 16 de folga + o enfeite

    private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
    private static readonly Color Affordable = new Color(0.18f, 0.42f, 0.18f);
    private static readonly Color Missing = new Color(0.63f, 0.09f, 0.16f);

    private readonly PowerUI ui;
    private readonly PowerManager powerManager;
    private readonly float pageHeight;

    private readonly Text nameText;
    private readonly RectTransform divider;
    private readonly float dividerOffset; // o enfeite sem arte é uma linha um pouco mais baixa
    private readonly Text descText;
    private readonly Text loreText;
    private readonly Image statsBox;
    private readonly Text statsText;
    private readonly ReagentStrip costStrip;
    private readonly Text costNote; // "Grátis" quando o nó não custa nada
    private readonly Button learnButton;
    private readonly Text learnLabel;
    private readonly Image buttonTooltip; // "Requer ..." ao passar o mouse no botão Bloqueado
    private readonly Text buttonTooltipText;
    private readonly ReagentStrip bag;
    private string blockedReason = "";

    private SkillNode shown;

    public GrimoireNodePage(PowerUI ui, PowerManager powerManager, RectTransform pageArea)
    {
        this.ui = ui;
        this.powerManager = powerManager;
        pageHeight = pageArea.rect.height; // o livro tem tamanho fixo, então a página já sabe o dela

        // tudo fica numa coluna mais estreita, no meio da página
        RectTransform page = ui.NewRect("Content", pageArea);
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        page.offsetMin = new Vector2(SideInset, 0f);
        page.offsetMax = new Vector2(-SideInset, 0f);
        Color ink = ui.InkColor;

        // as posições na vertical saem do Layout, a cada nó mostrado
        nameText = ui.NewText("Name", page, "", 46, ink, TextAnchor.MiddleCenter, FontStyle.Bold, ui.TitleFont);
        nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

        divider = ui.AddDivider(page, 0f);
        dividerOffset = divider.anchoredPosition.y;

        descText = ui.NewText("Description", page, "", DescriptionSize, ink, TextAnchor.UpperCenter);
        descText.lineSpacing = 0.95f;

        loreText = ui.NewText("Lore", page, "", LoreSize, new Color(ink.r, ink.g, ink.b, 0.72f), TextAnchor.UpperCenter, FontStyle.Italic);
        loreText.lineSpacing = 0.95f;

        statsBox = ui.BoxSprite != null
            ? ui.NewImage("StatsBox", page, Color.white, ui.BoxSprite)
            : ui.NewImage("StatsBox", page, new Color(0.40f, 0.26f, 0.12f, 0.14f));
        statsBox.raycastTarget = false;

        // os números ficam colados no custo e no botão: o que você ganha, quanto custa, comprar
        statsText = ui.NewText("Stats", statsBox.transform, "", StatsSize, ink, TextAnchor.MiddleCenter);
        PowerUI.Stretch(statsText.rectTransform, StatsPadding);

        // custo: uma fileira de símbolos logo acima do botão
        costStrip = new ReagentStrip(ui, page, "Cost", new Vector2(96f, CostHeight), 4, 30, false);
        costNote = ui.NewText("CostNote", page, "", 26, ink, TextAnchor.MiddleCenter, FontStyle.Italic);

        learnButton = ui.NewButton("LearnButton", page, "Aprender", 32, out learnLabel);
        learnButton.onClick.AddListener(() =>
        {
            if (shown != null)
                powerManager.TryPurchaseNode(shown); // o PowerManager avisa a interface, que atualiza tudo
        });

        // etiqueta acima do botão: o que falta para desbloquear
        buttonTooltip = ui.NewImage("Tooltip", learnButton.transform, new Color(0.12f, 0.08f, 0.05f, 0.92f));
        buttonTooltip.raycastTarget = false;
        PowerUI.PlaceFixed(buttonTooltip.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(300f, 40f));
        buttonTooltipText = ui.NewText("Text", buttonTooltip.transform, "", 22, new Color(1f, 0.93f, 0.75f), TextAnchor.MiddleCenter);
        PowerUI.Stretch(buttonTooltipText.rectTransform, 10f);
        buttonTooltip.gameObject.SetActive(false);

        GrimoireNodeHover buttonHover = learnButton.gameObject.AddComponent<GrimoireNodeHover>();
        buttonHover.OnEnter = ShowButtonTooltip;
        buttonHover.OnExit = () => buttonTooltip.gameObject.SetActive(false);

        // bolsa: o que você tem, no pé da página
        ui.AddDivider(page, -(pageHeight - BagDividerBottom));
        bag = new ReagentStrip(ui, page, "Bag", new Vector2(74f, BagHeight), 5, 26, false);
        PowerUI.PlaceFixed(bag.Rect, Bottom, Bottom, new Vector2(0f, BagBottom), new Vector2(5 * 82f, BagHeight));
    }

    public void Show(SkillNode node)
    {
        shown = node;
        Refresh();
    }

    // ---------- conteúdo ----------

    public void Refresh()
    {
        bag.Set(ui.InventoryEntries(ui.InkColor));

        if (shown == null)
        {
            nameText.text = "";
            descText.text = "<i>Passe o mouse sobre um nó da árvore.</i>";
            loreText.text = "";
            statsBox.gameObject.SetActive(false);
            learnButton.gameObject.SetActive(false);
            ShowCost(null, false);
            Layout();
            return;
        }

        PowerData power = PowerOf(shown);
        int index = powerManager.IndexOf(power);
        bool isBase = shown.kind == SkillNode.NodeKind.Power && power != null;
        PowerManager.NodeStatus status = powerManager.GetNodeStatus(shown);

        nameText.text = isBase ? power.powerName : shown.nodeName;
        descText.text = isBase ? power.description : shown.description;
        loreText.text = isBase ? power.lore : "";

        statsText.text = Stats(shown, power, index);
        statsBox.gameObject.SetActive(!string.IsNullOrEmpty(statsText.text));

        // custo: escondido depois de comprar e quando o nó fechou de vez
        bool showCost = status != PowerManager.NodeStatus.Purchased && status != PowerManager.NodeStatus.Sealed;
        ShowCost(shown, showCost);

        // o botão diz o estado; o motivo de Bloqueado/Fechado aparece ao passar o mouse nele
        learnButton.gameObject.SetActive(true);
        learnButton.interactable = status == PowerManager.NodeStatus.Available;
        learnLabel.text = ButtonLabel(status);
        blockedReason = BlockedReason(shown, status, index);
        if (string.IsNullOrEmpty(blockedReason))
            buttonTooltip.gameObject.SetActive(false);
        else if (buttonTooltip.gameObject.activeSelf)
            ShowButtonTooltip(); // o mouse já está no botão: atualiza o texto

        Layout();
    }

    // símbolos do custo, verdes se dá para pagar e vermelhos se falta
    private void ShowCost(SkillNode node, bool visible)
    {
        bool hasCost = node != null && node.cost != null && node.cost.Any(c => c.amount > 0);

        costStrip.Rect.gameObject.SetActive(visible && hasCost);
        costNote.gameObject.SetActive(visible && !hasCost && node != null);
        costNote.text = "Grátis";

        if (!visible || !hasCost)
            return;

        // o mesmo reagente repetido no custo vira um só
        List<ReagentStrip.Entry> entries = node.cost
            .Where(c => c.amount > 0)
            .GroupBy(c => c.type)
            .Select(g =>
            {
                int needed = g.Sum(c => c.amount);
                return new ReagentStrip.Entry(g.Key, needed.ToString(), ui.Have(g.Key) >= needed ? Affordable : Missing);
            })
            .ToList();

        costStrip.Set(entries);
    }

    // poder ligado ao nó: o do galho, ou o que a fusão ensina
    private static PowerData PowerOf(SkillNode node)
    {
        if (node.IsBranchNode) return node.power;
        if (node.IsFusion) return node.grantsPower;
        return null;
    }

    // números do poder: no nível do nó (Power), antes → depois (Upgrade), ou do poder novo (Fusion)
    private string Stats(SkillNode node, PowerData power, int index)
    {
        if (power == null)
            return "";

        string statName = string.IsNullOrEmpty(power.statLabel) ? "Dano" : power.statLabel;
        string text;

        if (node.kind == SkillNode.NodeKind.Upgrade && index >= 0)
        {
            int before = Mathf.Max(1, node.tier - 1);
            text = statName + ":  " + PowerUI.Format(powerManager.GetDamageAt(index, before)) +
                   "  →  <b>" + PowerUI.Format(powerManager.GetDamageAt(index, node.tier)) + "</b>\n" +
                   "Recarga:  " + PowerUI.Format(powerManager.GetCooldownAt(index, before)) +
                   "s  →  <b>" + PowerUI.Format(powerManager.GetCooldownAt(index, node.tier)) + "s</b>";
        }
        else
        {
            float damage = index >= 0 ? powerManager.GetDamageAt(index, 1) : power.GetDamage(1);
            float cooldown = index >= 0 ? powerManager.GetCooldownAt(index, 1) : power.GetCooldown(1);
            text = statName + "  <b>" + PowerUI.Format(damage) + "</b>      " +
                   "Recarga  <b>" + PowerUI.Format(cooldown) + "s</b>"; // cabe numa linha só
        }

        string bonus = Bonuses(node.modifiers);
        return string.IsNullOrEmpty(bonus) ? text : text + "\n" + bonus;
    }

    // bônus extras do nó, em uma linha: "+20% dano · +1 extra"
    private static string Bonuses(PowerModifiers m)
    {
        List<string> parts = new List<string>();
        if (m.damage != 0f) parts.Add(Percent(m.damage) + " dano");
        if (m.cooldown != 0f) parts.Add("-" + Mathf.RoundToInt(m.cooldown * 100f) + "% recarga");
        if (m.radius != 0f) parts.Add(Percent(m.radius) + " área");
        if (m.duration != 0f) parts.Add(Percent(m.duration) + " duração");
        if (m.extraCount != 0) parts.Add("+" + m.extraCount + " extra");

        return parts.Count > 0 ? "<i>Bônus: " + string.Join(" · ", parts) + "</i>" : "";
    }

    private static string Percent(float value) => (value > 0f ? "+" : "") + Mathf.RoundToInt(value * 100f) + "%";

    private static string ButtonLabel(PowerManager.NodeStatus status)
    {
        switch (status)
        {
            case PowerManager.NodeStatus.Purchased: return "Aprendido";
            case PowerManager.NodeStatus.Locked: return "Bloqueado";
            case PowerManager.NodeStatus.Sealed: return "Fechado";
            default: return "Aprender";
        }
    }

    // por que o botão não compra: travado (o que falta) ou fechado (por quê). Nos outros casos, nada.
    private string BlockedReason(SkillNode node, PowerManager.NodeStatus status, int index)
    {
        switch (status)
        {
            case PowerManager.NodeStatus.Sealed: return SealedReason(node, index);
            case PowerManager.NodeStatus.Locked: return Requirement(node);
            default: return "";
        }
    }

    private void ShowButtonTooltip()
    {
        if (string.IsNullOrEmpty(blockedReason))
            return;

        buttonTooltipText.text = blockedReason;
        RectTransform rect = buttonTooltip.rectTransform;
        float width = Mathf.Min(buttonTooltipText.preferredWidth + 24f, 400f);
        rect.sizeDelta = new Vector2(width, 40f);
        rect.sizeDelta = new Vector2(width, Mathf.Max(40f, buttonTooltipText.preferredHeight + 16f)); // textos longos quebram linha
        buttonTooltip.gameObject.SetActive(true);
    }

    private string SealedReason(SkillNode node, int index)
    {
        if (node.IsFusion)
            return "Fechado: só uma fusão por partida, e você já escolheu outra.";

        if (node.kind == SkillNode.NodeKind.Slot)
            return "Fechado: você já abriu o espaço extra pela outra opção.";

        if (!powerManager.IsUnlocked(index))
            return powerManager.ExtraSlotOpened
                ? "Fechado: seus espaços de poder estão ocupados."
                : "Seus " + powerManager.MaxPowers + " espaços de poder estão ocupados.\nAbra mais um no topo da árvore.";

        return "Fechado: outro galho já tem a maestria (só um passa do tier " +
               GrimoireTree.Roman(powerManager.MasteryTier - 1) + ").";
    }

    // lista só o que ainda falta
    private string Requirement(SkillNode node)
    {
        List<string> missing = new List<string>();

        if (node.IsBranchNode && node.tier > 1 && !powerManager.IsNodePurchased(powerManager.PreviousTier(node)))
            missing.Add("Tier " + GrimoireTree.Roman(node.tier - 1) + " desbloqueado");

        int level = Mathf.Max(1, node.requiredLevel);
        if (node.requiredPowers != null)
            foreach (PowerData power in node.requiredPowers)
                if (power != null && powerManager.GetLevel(powerManager.IndexOf(power)) < level)
                    missing.Add(power.powerName + " nível " + level);

        if (node.requiredNodes != null)
            foreach (SkillNode required in node.requiredNodes)
                if (required != null && !powerManager.IsNodePurchased(required))
                    missing.Add(required.nodeName);

        if (node.requiredPlayerLevel > 0 &&
            (!PlayerLevelBridge.IsAvailable || PlayerLevelBridge.Current < node.requiredPlayerLevel))
            missing.Add(PlayerLevelBridge.IsAvailable
                ? "nível do jogador " + node.requiredPlayerLevel
                : "nível do jogador (em breve)");

        if (!powerManager.HasAnyBranchAtLevel(node.requiredAnyPowerLevel))
            missing.Add("um poder no nível " + node.requiredAnyPowerLevel);

        string text = missing.Count > 0 ? "Requer " + string.Join(", ", missing.Distinct()) : "";

        // a Pedra Filosofal ainda não faz nada (Fase 5)
        if (node.kind == SkillNode.NodeKind.Stone)
            text = string.IsNullOrEmpty(text) ? "Em breve." : text + "\nEm breve.";

        return text;
    }

    // ---------- arrumação ----------

    // empilha o bloco todo (nome → botão) sem buracos e centra na altura livre acima da bolsa.
    // Se não couber, a letra diminui até caber.
    private void Layout()
    {
        float areaTop = -16f;
        float areaBottom = -(pageHeight - BagDividerBottom) + 16f; // um respiro acima do enfeite da bolsa
        float available = areaTop - areaBottom;

        for (int shrink = 0; shrink <= 6; shrink++)
        {
            descText.fontSize = DescriptionSize - shrink;
            loreText.fontSize = LoreSize - shrink;
            statsText.fontSize = StatsSize - Mathf.Min(shrink, 3);

            float height = -Stack(0f); // 1ª passada: só mede
            if (height <= available || shrink == 6)
            {
                Stack(areaTop - Mathf.Max(0f, (available - height) * 0.5f));
                return;
            }
        }
    }

    // põe cada parte logo abaixo da anterior, a partir de 'top'; devolve onde o bloco termina
    private float Stack(float top)
    {
        Vector2 center = new Vector2(0.5f, 1f);
        float y = top;

        PowerUI.PlaceTop(nameText.rectTransform, y, NameHeight);
        y -= NameHeight;

        divider.anchoredPosition = new Vector2(divider.anchoredPosition.x, y + dividerOffset);
        y -= DividerHeight + 8f;

        if (!string.IsNullOrEmpty(descText.text))
            y = PlaceFlow(descText, y, 6f) - 10f;
        if (!string.IsNullOrEmpty(loreText.text))
            y = PlaceFlow(loreText, y, 22f) - 4f;
        y -= Gap;

        if (statsBox.gameObject.activeSelf)
        {
            RectTransform box = statsBox.rectTransform;
            PowerUI.PlaceTop(box, y, 10f); // a largura precisa existir antes de medir o texto
            float statsHeight = statsText.preferredHeight + StatsPadding * 2f + 8f;
            box.sizeDelta = new Vector2(0f, statsHeight);
            y -= statsHeight + 10f;
        }

        if (costStrip.Rect.gameObject.activeSelf || costNote.gameObject.activeSelf)
        {
            PowerUI.PlaceFixed(costStrip.Rect, center, center, new Vector2(0f, y), new Vector2(400f, CostHeight));
            PowerUI.PlaceFixed(costNote.rectTransform, center, center, new Vector2(0f, y), new Vector2(400f, CostHeight));
            y -= CostHeight + 10f;
        }

        if (learnButton.gameObject.activeSelf)
        {
            PowerUI.PlaceFixed((RectTransform)learnButton.transform, center, center, new Vector2(0f, y), new Vector2(280f, ButtonHeight));
            y -= ButtonHeight;
        }

        return y;
    }

    private static float PlaceFlow(Text text, float y, float sideInset)
    {
        PowerUI.PlaceTop(text.rectTransform, y, 10f, sideInset);
        float height = text.preferredHeight;
        text.rectTransform.sizeDelta = new Vector2(-2f * sideInset, height);
        return y - height;
    }
}
