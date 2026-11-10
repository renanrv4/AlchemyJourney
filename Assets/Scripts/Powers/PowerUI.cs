using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Cria TODA a interface de poderes por código, então não precisa montar Canvas no Unity:
//  - botão "Poderes" no canto superior direito (abre a janela e pausa o jogo)
//  - barra de poderes embaixo da tela (acende quando o poder está pronto)
//  - janela com a lista de poderes, história, status, custo e botão "Melhorar"
// Coloque este script em um GameObject vazio chamado "PowerUI".
public class PowerUI : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private PowerManager powerManager; // se ficar vazio, procura sozinho

    [Header("Teclas")]
    [SerializeField] private Key toggleKey = Key.Tab;   // abre/fecha a janela (Esc também fecha)

    [Header("Aparência (tudo opcional)")]
    [SerializeField] private Font font;                 // vazio = fonte padrão do Unity
    [SerializeField] private Sprite panelSprite;        // fundo do livro/janela
    [SerializeField] private Sprite slotSprite;         // moldura dos slots
    [SerializeField] private Sprite buttonSprite;       // fundo dos botões
    [SerializeField] private Color paperColor = new Color(0.93f, 0.86f, 0.70f);
    [SerializeField] private Color inkColor = new Color(0.20f, 0.12f, 0.07f);
    [SerializeField] private Color readyColor = new Color(1f, 0.82f, 0.30f);
    [SerializeField] private Color notReadyColor = new Color(0.35f, 0.28f, 0.20f);
    [SerializeField] private Color buttonColor = new Color(0.42f, 0.10f, 0.15f);

    [Header("Textos")]
    [SerializeField] private string windowTitle = "Livro de Poderes";
    [SerializeField] private string openButtonLabel = "Poderes [Tab]";
    [SerializeField] private string upgradeButtonLabel = "Melhorar";
    [SerializeField] private string maxLevelLabel = "Nível máximo";
    [SerializeField] private string closeHint = "Tab ou Esc para fechar";

    private class HotbarSlot
    {
        public Image border;
        public Image cooldownOverlay;
        public Text cooldownText;
        public Text levelText;
    }

    private class ListSlot
    {
        public Image border;
        public Text levelText;
    }

    private readonly List<HotbarSlot> hotbarSlots = new List<HotbarSlot>();
    private readonly List<ListSlot> listSlots = new List<ListSlot>();

    private Transform canvasRoot;
    private GameObject windowRoot;
    private Sprite whiteSprite;

    private Text levelLabel;
    private Text nameText;
    private Text loreText;
    private Text descText;
    private Text statsText;
    private Text upgradeLabel;
    private Button upgradeButton;

    private int selectedIndex;
    private float previousTimeScale = 1f;

    private bool IsOpen => windowRoot != null && windowRoot.activeSelf;

    // ------------------------------------------------------------------
    // Ciclo de vida
    // ------------------------------------------------------------------

    private void Awake()
    {
        if (powerManager == null)
            powerManager = FindAnyObjectByType<PowerManager>();

        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private void Start()
    {
        if (powerManager == null)
        {
            Debug.LogError("PowerUI: não achei o PowerManager. Adicione-o ao Player.");
            enabled = false;
            return;
        }

        whiteSprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
            new Vector2(0.5f, 0.5f)
        );

        EnsureEventSystem();
        BuildCanvas();
        BuildHud();
        BuildWindow();

        powerManager.OnPowersChanged += RefreshAll;
        if (powerManager.Inventory != null)
            powerManager.Inventory.OnInventoryChanged += RefreshDetail;

        SelectPower(0);
        RefreshAll();

        windowRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (powerManager != null)
        {
            powerManager.OnPowersChanged -= RefreshAll;
            if (powerManager.Inventory != null)
                powerManager.Inventory.OnInventoryChanged -= RefreshDetail;
        }

        if (IsOpen)
            Time.timeScale = previousTimeScale;
    }

    private void Update()
    {
        UpdateHotbar();

        if (Keyboard.current == null)
            return;

        if (Keyboard.current[toggleKey].wasPressedThisFrame)
            Toggle();
        else if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    // ------------------------------------------------------------------
    // Abrir / fechar (pausa o jogo)
    // ------------------------------------------------------------------

    private void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    private void Open()
    {
        if (IsOpen)
            return;

        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;

        windowRoot.SetActive(true);
        RefreshAll();
    }

    private void Close()
    {
        if (!IsOpen)
            return;

        windowRoot.SetActive(false);
        Time.timeScale = previousTimeScale;
    }

    // ------------------------------------------------------------------
    // Construção da interface
    // ------------------------------------------------------------------

    private void EnsureEventSystem()
    {
        // sem EventSystem os botões não recebem clique
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject eventSystem = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule)
        );

        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject(
            "PowerCanvas",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasRoot = canvasObject.transform;
    }

    private void BuildHud()
    {
        // botão que abre a janela
        Button openButton = NewButton("OpenButton", canvasRoot, openButtonLabel, 30, out _);
        PlaceFixed(
            (RectTransform)openButton.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-30f, -30f), new Vector2(300f, 80f)
        );
        openButton.onClick.AddListener(Open);

        // barra de poderes
        int count = powerManager.PowerCount;
        const float size = 110f;
        const float gap = 18f;

        RectTransform bar = NewRect("Hotbar", canvasRoot);
        PlaceFixed(
            bar,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 30f), new Vector2(Mathf.Max(1, count) * (size + gap), size)
        );

        for (int i = 0; i < count; i++)
        {
            int index = i;
            PowerData data = powerManager.GetPower(i);

            Image border = NewImage("Slot" + (i + 1), bar, notReadyColor, slotSprite);
            float x = (i - (count - 1) / 2f) * (size + gap);
            PlaceFixed(
                border.rectTransform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x, 0f), new Vector2(size, size)
            );

            Button button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = border;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => powerManager.TryUse(index));

            Image background = NewImage("Bg", border.transform, new Color(0.10f, 0.08f, 0.06f));
            Stretch(background.rectTransform, 6f);
            background.raycastTarget = false;

            bool hasIcon = data.icon != null;
            Image icon = NewImage(
                "Icon", border.transform,
                hasIcon ? Color.white : new Color(0.55f, 0.25f, 0.12f),
                data.icon
            );
            Stretch(icon.rectTransform, 12f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            if (!hasIcon)
            {
                Text fallback = NewText("NameFallback", border.transform, data.powerName, 16, Color.white, TextAnchor.MiddleCenter);
                Stretch(fallback.rectTransform, 8f);
            }

            Image overlay = NewImage("Cooldown", border.transform, new Color(0f, 0f, 0f, 0.65f), whiteSprite);
            Stretch(overlay.rectTransform, 6f);
            overlay.type = Image.Type.Filled;
            overlay.fillMethod = Image.FillMethod.Radial360;
            overlay.fillOrigin = (int)Image.Origin360.Top;
            overlay.fillClockwise = false;
            overlay.fillAmount = 0f;
            overlay.raycastTarget = false;

            Text cooldownText = NewText("CooldownText", border.transform, "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(cooldownText.rectTransform);
            AddOutline(cooldownText);

            Text keyText = NewText("Key", border.transform, i < 9 ? (i + 1).ToString() : "", 22, readyColor, TextAnchor.LowerLeft, FontStyle.Bold);
            Stretch(keyText.rectTransform, 8f);
            AddOutline(keyText);

            Text levelText = NewText("Level", border.transform, "", 20, Color.white, TextAnchor.UpperRight, FontStyle.Bold);
            Stretch(levelText.rectTransform, 8f);
            AddOutline(levelText);

            hotbarSlots.Add(new HotbarSlot
            {
                border = border,
                cooldownOverlay = overlay,
                cooldownText = cooldownText,
                levelText = levelText
            });
        }
    }

    private void BuildWindow()
    {
        Vector2 topLeft = new Vector2(0f, 1f);
        Vector2 center = new Vector2(0.5f, 0.5f);

        // fundo escurecido (também bloqueia cliques no resto do jogo)
        Image dim = NewImage("Window", canvasRoot, new Color(0f, 0f, 0f, 0.65f));
        Stretch(dim.rectTransform);
        windowRoot = dim.gameObject;

        Image panel = NewImage("Panel", windowRoot.transform, paperColor, panelSprite);
        PlaceFixed(panel.rectTransform, center, center, Vector2.zero, new Vector2(1200f, 700f));

        Text title = NewText("Title", panel.transform, windowTitle, 40, inkColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        PlaceFixed(title.rectTransform, topLeft, topLeft, new Vector2(50f, -30f), new Vector2(520f, 60f));

        Text hint = NewText("Hint", panel.transform, closeHint, 20, inkColor, TextAnchor.MiddleLeft);
        PlaceFixed(hint.rectTransform, Vector2.zero, Vector2.zero, new Vector2(50f, 25f), new Vector2(520f, 40f));

        Button closeButton = NewButton("CloseButton", panel.transform, "X", 32, out _);
        PlaceFixed(
            (RectTransform)closeButton.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-20f, -20f), new Vector2(60f, 60f)
        );
        closeButton.onClick.AddListener(Close);

        BuildPowerList(panel.transform);
        BuildDetail(panel.transform);
    }

    private void BuildPowerList(Transform parent)
    {
        Vector2 topLeft = new Vector2(0f, 1f);

        RectTransform grid = NewRect("PowerList", parent);
        PlaceFixed(grid, topLeft, topLeft, new Vector2(50f, -110f), new Vector2(520f, 520f));

        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(140f, 140f);
        layout.spacing = new Vector2(24f, 24f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 3;

        for (int i = 0; i < powerManager.PowerCount; i++)
        {
            int index = i;
            PowerData data = powerManager.GetPower(i);

            Image border = NewImage("Power" + i, grid, notReadyColor, slotSprite);
            Button button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = border;
            button.onClick.AddListener(() => SelectPower(index));

            bool hasIcon = data.icon != null;
            Image icon = NewImage(
                "Icon", border.transform,
                hasIcon ? Color.white : new Color(0.55f, 0.25f, 0.12f),
                data.icon
            );
            Stretch(icon.rectTransform, 10f);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            if (!hasIcon)
            {
                Text fallback = NewText("NameFallback", border.transform, data.powerName, 18, Color.white, TextAnchor.MiddleCenter);
                Stretch(fallback.rectTransform, 10f);
            }

            Text levelText = NewText("Level", border.transform, "", 22, Color.white, TextAnchor.LowerRight, FontStyle.Bold);
            Stretch(levelText.rectTransform, 10f);
            AddOutline(levelText);

            listSlots.Add(new ListSlot { border = border, levelText = levelText });
        }
    }

    private void BuildDetail(Transform parent)
    {
        Vector2 topLeft = new Vector2(0f, 1f);

        RectTransform detail = NewRect("Detail", parent);
        PlaceFixed(detail, topLeft, topLeft, new Vector2(620f, -40f), new Vector2(530f, 620f));

        levelLabel = NewText("LevelLabel", detail, "", 28, inkColor, TextAnchor.MiddleCenter);
        PlaceFixed(levelLabel.rectTransform, topLeft, topLeft, new Vector2(0f, 0f), new Vector2(530f, 36f));

        nameText = NewText("Name", detail, "", 46, inkColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        PlaceFixed(nameText.rectTransform, topLeft, topLeft, new Vector2(0f, -36f), new Vector2(530f, 64f));

        loreText = NewText("Lore", detail, "", 22, inkColor, TextAnchor.UpperCenter, FontStyle.Italic);
        PlaceFixed(loreText.rectTransform, topLeft, topLeft, new Vector2(0f, -115f), new Vector2(530f, 120f));

        descText = NewText("Description", detail, "", 24, inkColor, TextAnchor.UpperCenter);
        PlaceFixed(descText.rectTransform, topLeft, topLeft, new Vector2(0f, -240f), new Vector2(530f, 90f));

        Image statsBox = NewImage("StatsBox", detail, new Color(0.35f, 0.25f, 0.12f, 0.15f));
        PlaceFixed(statsBox.rectTransform, topLeft, topLeft, new Vector2(0f, -340f), new Vector2(530f, 190f));
        statsBox.raycastTarget = false;

        statsText = NewText("Stats", statsBox.transform, "", 25, inkColor, TextAnchor.UpperLeft);
        Stretch(statsText.rectTransform, 14f);

        upgradeButton = NewButton("UpgradeButton", detail, upgradeButtonLabel, 30, out upgradeLabel);
        PlaceFixed(
            (RectTransform)upgradeButton.transform,
            topLeft, topLeft,
            new Vector2(135f, -545f), new Vector2(260f, 70f)
        );
        upgradeButton.onClick.AddListener(() => powerManager.TryUpgrade(selectedIndex));
    }

    // ------------------------------------------------------------------
    // Atualização da interface
    // ------------------------------------------------------------------

    private void UpdateHotbar()
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
        {
            HotbarSlot slot = hotbarSlots[i];
            float remaining = powerManager.GetCooldownRemaining(i);
            float total = Mathf.Max(0.01f, powerManager.GetCooldown(i));
            bool ready = remaining <= 0f;

            slot.cooldownOverlay.enabled = !ready;
            slot.cooldownOverlay.fillAmount = ready ? 0f : Mathf.Clamp01(remaining / total);
            slot.cooldownText.text = ready ? "" : remaining.ToString("0.0");
            slot.border.color = ready ? readyColor : notReadyColor;
        }
    }

    private void SelectPower(int index)
    {
        if (powerManager.PowerCount == 0)
            return;

        selectedIndex = Mathf.Clamp(index, 0, powerManager.PowerCount - 1);
        RefreshAll();
    }

    private void RefreshAll()
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
            hotbarSlots[i].levelText.text = "Lv" + powerManager.GetLevel(i);

        for (int i = 0; i < listSlots.Count; i++)
        {
            listSlots[i].levelText.text = "Lv" + powerManager.GetLevel(i);
            listSlots[i].border.color = i == selectedIndex ? readyColor : notReadyColor;
        }

        RefreshDetail();
    }

    private void RefreshDetail()
    {
        if (!IsOpen || powerManager.PowerCount == 0)
            return;

        int i = selectedIndex;
        PowerData data = powerManager.GetPower(i);
        int level = powerManager.GetLevel(i);

        levelLabel.text = "Nv " + level;
        nameText.text = data.powerName;
        loreText.text = data.lore;
        descText.text = data.description;

        string stats =
            "Dano: " + Format(data.GetDamage(level)) +
            (powerManager.IsMaxLevel(i) ? "" : "  →  " + Format(data.GetDamage(level + 1))) + "\n" +
            "Recarga: " + Format(data.GetCooldown(level)) + "s" +
            (powerManager.IsMaxLevel(i) ? "" : "  →  " + Format(data.GetCooldown(level + 1)) + "s") + "\n";

        if (powerManager.IsMaxLevel(i))
        {
            stats += "\n" + maxLevelLabel + "!";
            upgradeButton.interactable = false;
            upgradeLabel.text = maxLevelLabel;
        }
        else
        {
            powerManager.GetUpgradeCost(i, out int first, out int second);

            stats += "Custo do próximo nível:\n";

            if (data.firstReagent == data.secondReagent)
            {
                stats += CostLine(data.firstReagent, first + second);
            }
            else
            {
                stats += CostLine(data.firstReagent, first) + "\n";
                stats += CostLine(data.secondReagent, second);
            }

            upgradeButton.interactable = powerManager.CanAffordUpgrade(i);
            upgradeLabel.text = upgradeButtonLabel;
        }

        statsText.text = stats;
    }

    private string CostLine(ReagentType type, int needed)
    {
        int have = powerManager.Inventory != null ? powerManager.Inventory.GetQuantity(type) : 0;
        string color = have >= needed ? "#2E6B2E" : "#B00020";

        return "<color=" + color + ">   " + needed + "x " + ReagentName(type) +
               "  (você tem " + have + ")</color>";
    }

    private static string ReagentName(ReagentType type)
    {
        switch (type)
        {
            case ReagentType.Sulfur: return "Enxofre";
            case ReagentType.Mercury: return "Mercúrio";
            case ReagentType.Salt: return "Sal";
            case ReagentType.Dew: return "Orvalho";
            default: return type.ToString();
        }
    }

    private static string Format(float value)
    {
        return value.ToString("0.#");
    }

    // ------------------------------------------------------------------
    // Ajudantes para criar elementos de UI
    // ------------------------------------------------------------------

    private RectTransform NewRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private Image NewImage(string objectName, Transform parent, Color color, Sprite sprite = null)
    {
        RectTransform rect = NewRect(objectName, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        return image;
    }

    private Text NewText(
        string objectName, Transform parent, string content, int fontSize,
        Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
    {
        RectTransform rect = NewRect(objectName, parent);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = anchor;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private Button NewButton(string objectName, Transform parent, string label, int fontSize, out Text labelText)
    {
        Image image = NewImage(objectName, parent, buttonColor, buttonSprite);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        labelText = NewText("Label", image.transform, label, fontSize, new Color(1f, 0.93f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(labelText.rectTransform);

        return button;
    }

    private static void AddOutline(Text text)
    {
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void PlaceFixed(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
