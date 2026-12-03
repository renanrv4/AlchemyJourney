using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Página direita do Grimório: mostra o nó da árvore que está sob o mouse (ou o escolhido),
// com os números do poder, o custo, o que falta ou por que fechou, e o botão Aprender.
// Embaixo ficam os reagentes. Não é um componente: o PowerUI cria esta classe e chama Show.
public class GrimoireNodePage
{
    private const int DescriptionSize = 28;
    private const int LoreSize = 24;
    private const int StatsSize = 26;
    private const float ContentTop = -122f;
    private const float ButtonY = -476f;

    private static readonly Vector2 Top = new Vector2(0.5f, 1f);

    private readonly PowerUI ui;
    private readonly PowerManager powerManager;

    private readonly Text subtitleText;
    private readonly Text nameText;
    private readonly Text descText;
    private readonly Text loreText;
    private readonly Image statsBox;
    private readonly Text statsText;
    private readonly Button learnButton;
    private readonly Text learnLabel;
    private readonly Button forkGoldButton;
    private readonly Button forkLevelButton;
    private readonly Text forkGoldLabel;
    private readonly Text forkLevelLabel;

    private SkillNode shown;

    // o PowerUI escreve a lista de reagentes aqui
    public Text ReagentsText { get; }

    public GrimoireNodePage(PowerUI ui, PowerManager powerManager, RectTransform page, string reagentsTitle, string closeHint)
    {
        this.ui = ui;
        this.powerManager = powerManager;
        Color ink = ui.InkColor;

        subtitleText = ui.NewText("Subtitle", page, "", 24, ink, TextAnchor.MiddleCenter, FontStyle.Italic);
        PowerUI.PlaceTop(subtitleText.rectTransform, 0f, 34f);

        nameText = ui.NewText("Name", page, "", 46, ink, TextAnchor.MiddleCenter, FontStyle.Bold, ui.TitleFont);
        PowerUI.PlaceTop(nameText.rectTransform, -30f, 64f);
        nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

        ui.AddDivider(page, -94f);

        descText = ui.NewText("Description", page, "", DescriptionSize, ink, TextAnchor.UpperCenter);
        descText.lineSpacing = 0.95f;

        loreText = ui.NewText("Lore", page, "", LoreSize, new Color(ink.r, ink.g, ink.b, 0.72f), TextAnchor.UpperCenter, FontStyle.Italic);
        loreText.lineSpacing = 0.95f;

        statsBox = ui.BoxSprite != null
            ? ui.NewImage("StatsBox", page, Color.white, ui.BoxSprite)
            : ui.NewImage("StatsBox", page, new Color(0.40f, 0.26f, 0.12f, 0.14f));
        statsBox.raycastTarget = false;

        statsText = ui.NewText("Stats", statsBox.transform, "", StatsSize, ink, TextAnchor.UpperLeft);
        PowerUI.Stretch(statsText.rectTransform, 22f);

        learnButton = ui.NewButton("LearnButton", page, "Aprender", 32, out learnLabel);
        PowerUI.PlaceFixed((RectTransform)learnButton.transform, Top, Top, new Vector2(0f, ButtonY), new Vector2(290f, 76f));
        learnButton.onClick.AddListener(() =>
        {
            if (shown != null)
                powerManager.TryPurchaseNode(shown); // o PowerManager avisa a interface, que atualiza tudo
        });

        // bifurcação do 3º espaço (provisório: vira nós de Ouro na 4.2b)
        forkGoldButton = ui.NewButton("ForkGold", page, "", 26, out forkGoldLabel);
        PowerUI.PlaceFixed((RectTransform)forkGoldButton.transform, Top, Top, new Vector2(-124f, ButtonY), new Vector2(232f, 76f));
        forkGoldButton.onClick.AddListener(() => powerManager.TryUnlockGoldSlot());

        forkLevelButton = ui.NewButton("ForkLevel", page, "", 26, out forkLevelLabel);
        PowerUI.PlaceFixed((RectTransform)forkLevelButton.transform, Top, Top, new Vector2(124f, ButtonY), new Vector2(232f, 76f));
        forkLevelButton.onClick.AddListener(() => powerManager.TryUnlockLevelSlot());

        Text reagentsHeader = ui.NewText("ReagentsTitle", page, reagentsTitle, 28, ink, TextAnchor.MiddleCenter, FontStyle.Bold, ui.TitleFont);
        PowerUI.PlaceTop(reagentsHeader.rectTransform, ButtonY - 92f, 34f);

        ReagentsText = ui.NewText("Reagents", page, "", 25, ink, TextAnchor.UpperCenter);
        PowerUI.PlaceTop(ReagentsText.rectTransform, ButtonY - 128f, 70f);

        Text hint = ui.NewText("Hint", page, closeHint, 20, new Color(ink.r, ink.g, ink.b, 0.75f), TextAnchor.MiddleCenter, FontStyle.Italic);
        PowerUI.PlaceFixed(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(500f, 30f));
    }

    public void Show(SkillNode node)
    {
        shown = node;
        Refresh();
    }

    // ---------- conteúdo ----------

    public void Refresh()
    {
        forkGoldButton.gameObject.SetActive(false);
        forkLevelButton.gameObject.SetActive(false);

        if (shown == null)
        {
            subtitleText.text = "";
            nameText.text = "";
            descText.text = "<i>Passe o mouse sobre um nó da árvore.</i>";
            loreText.text = "";
            statsBox.gameObject.SetActive(false);
            learnButton.gameObject.SetActive(false);
            Layout();
            return;
        }

        PowerData power = PowerOf(shown);
        int index = powerManager.IndexOf(power);
        bool isBase = shown.kind == SkillNode.NodeKind.Power && power != null;
        PowerManager.NodeStatus status = powerManager.GetNodeStatus(shown);

        subtitleText.text = Subtitle(shown, power);
        nameText.text = isBase ? power.powerName : shown.nodeName;
        descText.text = isBase ? power.description : shown.description;
        loreText.text = isBase ? power.lore : "";

        string stats = Stats(shown, power, index);
        string state = State(shown, status, index);
        statsText.text = string.IsNullOrEmpty(stats) ? state : stats + "\n" + state;
        statsBox.gameObject.SetActive(true);

        learnButton.gameObject.SetActive(true);
        learnButton.interactable = status == PowerManager.NodeStatus.Available;
        learnLabel.text = status == PowerManager.NodeStatus.Purchased ? "Aprendido" : "Aprender";

        // base de galho fechada por falta de espaço: oferece a bifurcação no lugar do botão
        if (isBase && status == PowerManager.NodeStatus.Sealed && !powerManager.IsUnlocked(index)
            && powerManager.ChosenExtraSlot == PowerManager.ExtraSlot.None)
            ShowFork();

        Layout();
    }

    // poder ligado ao nó: o do galho, ou o que a fusão ensina
    private static PowerData PowerOf(SkillNode node)
    {
        if (node.IsBranchNode) return node.power;
        if (node.IsFusion) return node.grantsPower;
        return null;
    }

    private string Subtitle(SkillNode node, PowerData power)
    {
        switch (node.kind)
        {
            case SkillNode.NodeKind.Power:
                return "Tier I · aprende o poder";
            case SkillNode.NodeKind.Upgrade:
                string where = (power != null ? power.powerName + " · " : "") + "tier " + GrimoireTree.Roman(node.tier);
                return node.tier >= powerManager.MasteryTier ? where + " · maestria" : where;
            case SkillNode.NodeKind.Fusion:
                return "Fusão · só uma por partida";
            case SkillNode.NodeKind.Slot:
                return "Ouro · espaço de poder";
            default:
                return "Ouro · Pedra Filosofal";
        }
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
            text = statName + ":  <b>" + PowerUI.Format(damage) + "</b>\n" +
                   "Recarga:  <b>" + PowerUI.Format(cooldown) + "s</b>";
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

    // situação do nó: aprendido, fechado (por quê), travado (o que falta) ou o custo
    private string State(SkillNode node, PowerManager.NodeStatus status, int index)
    {
        switch (status)
        {
            case PowerManager.NodeStatus.Purchased:
                return "<color=#2E6B2E><i>Aprendido</i></color>";

            case PowerManager.NodeStatus.Sealed:
                return "<color=#A01828><i>" + SealedReason(node, index) + "</i></color>";

            case PowerManager.NodeStatus.Locked:
                return "<i>" + Requirement(node) + "</i>";

            default:
                string cost = node.cost == null || node.cost.Length == 0
                    ? "<i>Grátis</i>"
                    : "<i>Custo:</i>\n" + string.Join("\n", node.cost.Select(c => ui.CostLine(c.type, c.amount)));

                if (node.kind == SkillNode.NodeKind.Power)
                    cost += "\n<i>Espaços de poder: " + powerManager.LearnedPowerCount + " de " + powerManager.MaxPowers + "</i>";

                return cost;
        }
    }

    private string SealedReason(SkillNode node, int index)
    {
        if (node.IsFusion)
            return "Fechado: você já escolheu outra fusão.";

        if (!powerManager.IsUnlocked(index))
            return powerManager.ChosenExtraSlot == PowerManager.ExtraSlot.None
                ? "Seus " + powerManager.MaxPowers + " espaços de poder estão ocupados.\nAbra um 3º com Ouro ou pelo nível (só um dos dois)."
                : "Fechado: seus espaços de poder estão ocupados.";

        return "Fechado: outro galho já tem a maestria (só um passa do tier " +
               GrimoireTree.Roman(powerManager.MasteryTier - 1) + ").";
    }

    // lista só o que ainda falta
    private string Requirement(SkillNode node)
    {
        if (node.kind == SkillNode.NodeKind.Slot || node.kind == SkillNode.NodeKind.Stone)
            return "Em breve.";

        List<string> missing = new List<string>();

        if (node.IsBranchNode && node.tier > 1 && !powerManager.IsNodePurchased(powerManager.PreviousTier(node)))
            missing.Add("o tier " + GrimoireTree.Roman(node.tier - 1) + " deste galho");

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

        return missing.Count > 0 ? "Requer: " + string.Join(", ", missing.Distinct()) : "";
    }

    // espaços cheios e a bifurcação ainda livre: Ouro ou Nível no lugar do Aprender
    private void ShowFork()
    {
        learnButton.gameObject.SetActive(false);
        forkGoldButton.gameObject.SetActive(true);
        forkLevelButton.gameObject.SetActive(true);

        forkGoldLabel.text = powerManager.GoldSlotCost + " de Ouro";
        forkGoldButton.interactable = powerManager.CanUnlockGoldSlot();

        forkLevelLabel.text = PlayerLevelBridge.IsAvailable
            ? "Nível " + powerManager.LevelSlotRequirement
            : "Nível (em breve)";
        forkLevelButton.interactable = powerManager.CanUnlockLevelSlot();
    }

    // ---------- arrumação ----------

    // empilha descrição, lore e a caixa de números; diminui a letra se não couber acima do botão
    private void Layout()
    {
        float limit = ButtonY - 16f;

        for (int shrink = 0; shrink <= 6; shrink++)
        {
            descText.fontSize = DescriptionSize - shrink;
            loreText.fontSize = LoreSize - shrink;
            statsText.fontSize = StatsSize - Mathf.Min(shrink, 3);

            float y = ContentTop;
            y = PlaceFlow(descText, y, 6f) - 12f;
            y = string.IsNullOrEmpty(loreText.text) ? y : PlaceFlow(loreText, y, 22f) - 18f;

            float statsHeight = statsText.preferredHeight + 44f;
            PowerUI.PlaceTop(statsBox.rectTransform, y, statsHeight);

            if (y - statsHeight >= limit)
                return;
        }
    }

    private static float PlaceFlow(Text text, float y, float sideInset)
    {
        PowerUI.PlaceTop(text.rectTransform, y, 10f, sideInset);
        float height = text.preferredHeight;
        text.rectTransform.sizeDelta = new Vector2(-2f * sideInset, height);
        return y - height;
    }
}
