using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class PowerUI : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private PowerManager powerManager;

    [Header("Teclas")]
    [SerializeField] private Key toggleKey = Key.Tab;

    [Header("Aparência (tudo opcional)")]
    [SerializeField] private Font font;
    [SerializeField] private Font bodyFont;
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Sprite slotSprite;
    [SerializeField] private Sprite buttonSprite;
    [SerializeField] private Color paperColor = new Color(0.93f, 0.86f, 0.70f);
    [SerializeField] private Color inkColor = new Color(0.20f, 0.12f, 0.07f);
    [SerializeField] private Color readyColor = new Color(1f, 0.82f, 0.30f);
    [SerializeField] private Color notReadyColor = new Color(0.35f, 0.28f, 0.20f);
    [SerializeField] private Color buttonColor = new Color(0.42f, 0.10f, 0.15f);

    [Header("Enfeites do livro (tudo opcional)")]
    [SerializeField] private Sprite coverSprite;
    [SerializeField] private Sprite coverInsideSprite;
    [SerializeField] private Sprite[] writtenPageFronts;
    [SerializeField] private Sprite[] writtenPageBacks;
    [SerializeField] private Sprite ribbonSprite;
    [SerializeField] private Sprite dividerSprite;
    [SerializeField] private Sprite boxSprite;
    [SerializeField] private Sprite glowSprite;
    [SerializeField] private Sprite shadowSprite;

    [Header("Livro")]
    [SerializeField] private float bookWidth = 1500f;
    [Range(0f, 1f)]
    [SerializeField] private float spineX = 0.5f;
    [Tooltip("Área útil da página esquerda dentro da imagem do livro (0 a 1, a partir do canto inferior esquerdo).")]
    [SerializeField] private Rect leftPage = new Rect(0.11f, 0.16f, 0.36f, 0.78f);
    [Tooltip("Área útil da página direita dentro da imagem do livro (0 a 1, a partir do canto inferior esquerdo).")]
    [SerializeField] private Rect rightPage = new Rect(0.55f, 0.16f, 0.35f, 0.78f);
    [SerializeField] private int bookSlots = 9;
    [SerializeField] private float openDuration = 1.4f;
    [SerializeField] private float closeDuration = 0.75f;
    [SerializeField] private int flippingPages = 3;
    [SerializeField] private float perspective = 3800f;

    [Header("Textos")]
    [SerializeField] private string windowTitle = "Livro de Poderes";
    [SerializeField] private string openButtonLabel = "Poderes [Tab]";
    [SerializeField] private string upgradeButtonLabel = "Melhorar";
    [SerializeField] private string maxLevelLabel = "Nível máximo";
    [SerializeField] private string closeHint = "Tab ou Esc para fechar";
    [SerializeField] private string reagentsTitle = "Reagentes";

    private class HotbarSlot
    {
        public Image border;
        public Image cooldownOverlay;
        public Text cooldownText;
        public Text levelText;
        public bool wasReady = true;
        public float pulse;
    }

    private class ListSlot
    {
        public Image border;
        public Image glow;
        public Text levelText;
    }

    private enum WindowAnim { None, Opening, Closing }

    private static readonly ReagentType[] AllReagents =
        (ReagentType[])Enum.GetValues(typeof(ReagentType));

    private readonly List<HotbarSlot> hotbarSlots = new List<HotbarSlot>();
    private readonly List<ListSlot> listSlots = new List<ListSlot>();
    private readonly List<RectTransform> gridCells = new List<RectTransform>();

    private Transform canvasRoot;
    private GameObject windowRoot;
    private Sprite whiteSprite;
    private Sprite plainFrame;
    private bool artSlots;
    private bool artButtons;

    private CanvasGroup windowGroup;
    private RectTransform bookRoot;
    private Image leftHalf;
    private Image inkLeft;
    private Image inkRight;
    private RectTransform leavesRoot;
    private BookLeaf coverLeaf;
    private RectTransform shadow;
    private readonly List<BookLeaf> pageLeaves = new List<BookLeaf>();
    private RectTransform ribbon;
    private CanvasGroup pagesGroup;
    private CanvasGroup decorGroup;
    private float closedOffsetX;
    private float fitScale = 1f;
    private float ribbonRestY;

    private WindowAnim anim = WindowAnim.None;
    private float animTime;

    private Text levelLabel;
    private Text nameText;
    private Text loreText;
    private Text descText;
    private Text statsText;
    private Image statsBox;
    private Text upgradeLabel;
    private Button upgradeButton;
    private Text bookReagentsText;
    private Text hudReagentsText;

    private int selectedIndex;
    private float previousTimeScale = 1f;

    // árvore do poder (aba da página direita) e a bifurcação do 3º espaço
    private GrimoireTree tree;
    private Text treeToggleLabel;
    private Button forkGoldButton;
    private Button forkLevelButton;
    private Text forkGoldLabel;
    private Text forkLevelLabel;

    // usados pela GrimoireTree
    internal Color InkColor => inkColor;
    internal Color ReadyColor => readyColor;
    internal Sprite SlotSprite => slotSprite;
    internal bool ArtSlots => artSlots;

    private bool IsOpen => windowRoot != null && windowRoot.activeSelf;
    private ReagentInventory Inventory => powerManager != null ? powerManager.Inventory : null;

    private void Awake()
    {
        if (powerManager == null)
            powerManager = FindAnyObjectByType<PowerManager>();

        if (font == null)
            font = Resources.Load<Font>("Fonts/IMFellEnglish-Regular");

        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (bodyFont == null)
            bodyFont = Resources.Load<Font>("Fonts/CrimsonText-Regular");

        if (bodyFont == null)
            bodyFont = font;
    }

    private void LoadDefaultArt()
    {
        panelSprite = LoadArt(panelSprite, "GrimoireBook");
        slotSprite = LoadArt(slotSprite, "Frame_Slot");
        buttonSprite = LoadArt(buttonSprite, "Button_Red");
        coverSprite = LoadArt(coverSprite, "Cover");
        coverInsideSprite = LoadArt(coverInsideSprite, "CoverInside");
        writtenPageFronts = LoadSeries(writtenPageFronts, "PageFront");
        writtenPageBacks = LoadSeries(writtenPageBacks, "PageBack");
        ribbonSprite = LoadArt(ribbonSprite, "Ribbon");
        dividerSprite = LoadArt(dividerSprite, "Divider");
        boxSprite = LoadArt(boxSprite, "Frame_Box");
        glowSprite = LoadArt(glowSprite, "Frame_Glow");
        shadowSprite = LoadArt(shadowSprite, "Shadow");
    }

    private static Sprite[] LoadSeries(Sprite[] current, string prefix)
    {
        if (current != null && current.Length > 0)
            return current;

        List<Sprite> found = new List<Sprite>();
        for (int i = 1; i <= 20; i++)
        {
            Sprite sprite = Resources.Load<Sprite>("Grimoire/" + prefix + i);
            if (sprite == null)
                break;
            found.Add(sprite);
        }

        return found.ToArray();
    }

    private static Sprite PickPage(Sprite[] series, int index, Sprite fallback)
    {
        if (series == null || series.Length == 0)
            return fallback;

        Sprite sprite = series[index % series.Length];
        return sprite != null ? sprite : fallback;
    }

    private static Sprite LoadArt(Sprite current, string fileName)
    {
        if (current != null)
            return current;

        Sprite loaded = Resources.Load<Sprite>("Grimoire/" + fileName);
        if (loaded == null)
            Debug.LogWarning("PowerUI: não achei Resources/Grimoire/" + fileName + ".png");

        return loaded;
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

        LoadDefaultArt();

        plainFrame = PowerUIArt.CreateFrame();
        artSlots = slotSprite != null;
        artButtons = buttonSprite != null;
        if (!artSlots) slotSprite = plainFrame;
        if (!artButtons) buttonSprite = plainFrame;

        EnsureEventSystem();
        BuildCanvas();
        BuildHud();
        BuildWindow();

        powerManager.OnPowersChanged += RefreshAll;
        if (Inventory != null)
            Inventory.OnInventoryChanged += OnInventoryChanged;

        SelectPower(0);
        RefreshAll();
        RefreshReagents();

        windowRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (powerManager != null)
        {
            powerManager.OnPowersChanged -= RefreshAll;
            if (Inventory != null)
                Inventory.OnInventoryChanged -= OnInventoryChanged;
        }

        if (IsOpen)
            Time.timeScale = previousTimeScale;
    }

    private Text powerHint;

    private bool AnyPowerAffordable()
    {
        for (int i = 0; i < powerManager.PowerCount; i++)
        {
            if (powerManager.CanAffordPurchase(i))
                return true;
            if (powerManager.IsUnlocked(i) && !powerManager.IsMaxLevel(i) && powerManager.CanAffordUpgrade(i))
                return true;
        }

        return false;
    }

    private void UpdatePowerHint()
    {
        if (powerHint == null || reagentPlate == null)
            return;

        bool show = !IsOpen && Time.timeScale > 0f && AnyPowerAffordable();
        powerHint.gameObject.SetActive(show);

        if (!show)
            return;

        // logo abaixo da placa de reagentes (que cresce quando aparece o ouro)
        RectTransform plate = reagentPlate.rectTransform;
        powerHint.rectTransform.anchoredPosition = new Vector2(plate.anchoredPosition.x, plate.anchoredPosition.y - plate.sizeDelta.y - 8f);

        float pulse = Mathf.Sin(Time.unscaledTime * 6f) * 0.5f + 0.5f;
        powerHint.color = Color.Lerp(readyColor, Color.white, pulse * 0.6f);
        powerHint.rectTransform.localScale = Vector3.one * (1f + 0.06f * pulse);
    }

    private void Update()
    {
        UpdatePowerHint();
        UpdateHotbar();
        UpdateFit();
        UpdateWindowAnimation();
        UpdateIdle();

        if (IsOpen && tree != null)
            tree.Tick();

        if (Keyboard.current == null)
            return;

        if (Keyboard.current[toggleKey].wasPressedThisFrame)
            Toggle();
        else if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    private void OnInventoryChanged()
    {
        RefreshReagents();
        RefreshDetail();
    }

    private void HandlePowersChanged()
    {
        RebuildHotbar();
    }

    private void OnEnable()
    {
        powerManager.OnPowersChanged += HandlePowersChanged;
    }

    private void OnDisable()
    {
        powerManager.OnPowersChanged -= HandlePowersChanged;
    }

    private void Toggle()
    {
        if (PauseMenu.IsPaused) return;

        if (IsOpen && anim != WindowAnim.Closing) Close();
        else Open();
    }

    private void Open()
    {
        if (IsOpen && anim != WindowAnim.Closing)
            return;

        if (!IsOpen)
        {
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            windowRoot.SetActive(true);
            Sound.PlayBookOpen();
        }

        anim = WindowAnim.Opening;
        animTime = 0f;
        UpdateFit();
        ApplyOpening(0f);

        RefreshAll();
        RefreshReagents();
    }

    private void Close()
    {
        if (!IsOpen || anim == WindowAnim.Closing)
            return;

        anim = WindowAnim.Closing;
        animTime = 0f;
        Sound.PlayBookClose();
    }

    private void FinishClose()
    {
        anim = WindowAnim.None;
        windowRoot.SetActive(false);
        Time.timeScale = previousTimeScale;
    }

    private void UpdateWindowAnimation()
    {
        if (!IsOpen || anim == WindowAnim.None)
            return;

        animTime += Time.unscaledDeltaTime;

        if (anim == WindowAnim.Opening)
        {
            ApplyOpening(animTime);
            if (animTime >= openDuration)
                anim = WindowAnim.None;
        }
        else
        {
            ApplyClosing(animTime);
            if (animTime >= closeDuration)
                FinishClose();
        }
    }

    private void ApplyOpening(float time)
    {
        float t = openDuration <= 0f ? 1f : Mathf.Clamp01(time / openDuration);
        bool hasCover = coverLeaf != null;

        float arrive = EaseOut(Mathf.InverseLerp(0f, 0.15f, t));
        windowGroup.alpha = arrive;
        bookRoot.localScale = Vector3.one * (Mathf.Lerp(0.92f, 1f, arrive) * fitScale);

        float coverProgress = EaseInOut(Mathf.InverseLerp(0.12f, 0.55f, t));
        float slide = hasCover ? coverProgress : 1f;
        bookRoot.anchoredPosition = new Vector2(Mathf.Lerp(closedOffsetX, 0f, slide), Mathf.Lerp(-70f, 0f, arrive)) * fitScale;
        ApplyShadow(slide);

        if (hasCover)
            coverLeaf.Angle = 180f * coverProgress;

        float lastPageEnd = 0f;
        for (int i = 0; i < pageLeaves.Count; i++)
        {
            float start = 0.36f + i * 0.10f;
            float end = start + 0.28f;
            lastPageEnd = end;
            pageLeaves[i].Angle = 180f * EaseInOut(Mathf.InverseLerp(start, end, t));
        }

        float settleTime = Mathf.Max(0.55f, lastPageEnd);
        bool settled = !hasCover || t >= settleTime;
        SetLeavesVisible(!settled);
        leftHalf.enabled = settled;
        SortLeaves();

        float content = Mathf.InverseLerp(Mathf.Min(settleTime, 0.84f), 1f, t);
        float ink = 1f - EaseInOut(Mathf.InverseLerp(0f, 0.65f, content));
        SetInk(inkLeft, ink, settled);
        SetInk(inkRight, ink, true);

        ApplyContent(content, true);
    }

    private void ApplyClosing(float time)
    {
        float t = closeDuration <= 0f ? 1f : Mathf.Clamp01(time / closeDuration);
        bool hasCover = coverLeaf != null;

        float fadeOut = Mathf.InverseLerp(0f, 0.25f, t);
        ApplyContent(1f - fadeOut, false);
        SetInk(inkLeft, 0f, false);
        SetInk(inkRight, EaseInOut(fadeOut), true);

        for (int i = 0; i < pageLeaves.Count; i++)
            pageLeaves[i].gameObject.SetActive(false);

        float coverProgress = EaseInOut(Mathf.InverseLerp(0.15f, 0.7f, t));
        if (hasCover)
        {
            coverLeaf.gameObject.SetActive(true);
            coverLeaf.Angle = 180f * (1f - coverProgress);
            leftHalf.enabled = false;
            SortLeaves();
        }

        float leave = Mathf.InverseLerp(0.7f, 1f, t);
        float leaveEased = leave * leave;
        windowGroup.alpha = 1f - leaveEased;
        bookRoot.localScale = Vector3.one * (Mathf.Lerp(1f, 0.92f, leaveEased) * fitScale);
        float x = hasCover ? Mathf.Lerp(0f, closedOffsetX, coverProgress) : 0f;
        bookRoot.anchoredPosition = new Vector2(x, Mathf.Lerp(0f, -70f, leaveEased)) * fitScale;
        ApplyShadow(hasCover ? 1f - coverProgress : 1f);
    }

    private void ApplyContent(float progress, bool animateIn)
    {
        float content = EaseOut(progress);
        pagesGroup.alpha = content;
        pagesGroup.interactable = content > 0.5f;
        pagesGroup.blocksRaycasts = content > 0.5f;
        decorGroup.alpha = content;

        if (!animateIn)
            return;

        if (ribbon != null)
            ribbon.anchoredPosition = new Vector2(0f, Mathf.Lerp(ribbonRestY + 140f, ribbonRestY, EaseOutBack(progress)));

        for (int i = 0; i < gridCells.Count; i++)
        {
            float start = i * 0.05f;
            float pop = EaseOutBack(Mathf.InverseLerp(start, start + 0.5f, progress));
            gridCells[i].localScale = Vector3.one * Mathf.Max(0f, pop);
        }
    }

    private void SetLeavesVisible(bool visible)
    {
        if (coverLeaf != null)
            coverLeaf.gameObject.SetActive(visible);

        for (int i = 0; i < pageLeaves.Count; i++)
            pageLeaves[i].gameObject.SetActive(visible);
    }

    private void SortLeaves()
    {
        if (leavesRoot == null)
            return;

        int index = 0;

        if (coverLeaf != null && coverLeaf.Angle >= 90f)
            coverLeaf.transform.SetSiblingIndex(index++);

        for (int i = 0; i < pageLeaves.Count; i++)
        {
            if (pageLeaves[i].Angle >= 90f)
                pageLeaves[i].transform.SetSiblingIndex(index++);
        }

        for (int i = pageLeaves.Count - 1; i >= 0; i--)
        {
            if (pageLeaves[i].Angle < 90f)
                pageLeaves[i].transform.SetSiblingIndex(index++);
        }

        if (coverLeaf != null && coverLeaf.Angle < 90f)
            coverLeaf.transform.SetSiblingIndex(index);
    }

    private void UpdateFit()
    {
        if (!IsOpen || bookRoot == null)
            return;

        Rect screen = ((RectTransform)canvasRoot).rect;
        Vector2 book = bookRoot.sizeDelta;
        float available = Mathf.Min((screen.width - 60f) / book.x, (screen.height - 90f) / book.y);
        fitScale = Mathf.Clamp(available, 0.3f, 1f);

        if (anim == WindowAnim.None)
        {
            bookRoot.localScale = Vector3.one * fitScale;
            bookRoot.anchoredPosition = Vector2.zero;
        }
    }

    private void UpdateIdle()
    {
        if (!IsOpen)
            return;

        if (ribbon != null && anim == WindowAnim.None)
            ribbon.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(Time.unscaledTime * 1.3f) * 1.6f);

        float alpha = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
        for (int i = 0; i < listSlots.Count; i++)
        {
            Image glow = listSlots[i].glow;
            if (glow != null && glow.enabled)
                glow.color = new Color(1f, 1f, 1f, alpha);
        }
    }

    private static float EaseOut(float x) => 1f - (1f - x) * (1f - x) * (1f - x);
    private static float EaseInOut(float x) => x * x * (3f - 2f * x);

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    private void EnsureEventSystem()
    {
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
        Vector2 topRight = new Vector2(1f, 1f);

        Button openButton = NewButton("OpenButton", canvasRoot, openButtonLabel, 32, out _);
        PlaceFixed((RectTransform)openButton.transform, topRight, topRight, new Vector2(-30f, -30f), new Vector2(300f, 80f));
        openButton.onClick.AddListener(Open);

        reagentPlate = NewImage("ReagentCounter", canvasRoot, new Color(0.09f, 0.06f, 0.05f, 0.92f), plainFrame);
        PlaceFixed(reagentPlate.rectTransform, topRight, topRight, new Vector2(-30f, -122f), new Vector2(300f, 158f));
        reagentPlate.raycastTarget = false;

        hudReagentsText = NewText("Text", reagentPlate.transform, "", 25, new Color(1f, 0.93f, 0.75f), TextAnchor.MiddleLeft);
        Stretch(hudReagentsText.rectTransform, 20f);
        hudReagentsText.lineSpacing = 0.95f;
        AddOutline(hudReagentsText);

        // aviso pulsante: há poder para comprar/melhorar (muita gente não descobre o Tab)
        powerHint = NewText("PowerHint", canvasRoot, "Poder disponível!  [Tab]", 30, readyColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        PlaceFixed(powerHint.rectTransform, topRight, topRight, new Vector2(-30f, -290f), new Vector2(300f, 44f));
        powerHint.raycastTarget = false;
        AddOutline(powerHint);
        powerHint.gameObject.SetActive(false);

        BuildHotbar();
    }

    private void RebuildHotbar()
    {
        hotbarSlots.Clear();

        Transform oldHotbar = canvasRoot.Find("Hotbar");

        if (oldHotbar != null)
            Destroy(oldHotbar.gameObject);

        BuildHotbar();
    }

    private void BuildHotbar()
    {
        int count = powerManager.UnlockedPowerCount;
        const float size = 110f;
        const float gap = 18f;
        float inset = artSlots ? 15f : 9f;

        RectTransform bar = NewRect("Hotbar", canvasRoot);
        PlaceFixed(
            bar,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 42f), new Vector2(Mathf.Max(1, count) * (size + gap), size)
        );

        Image plate = NewImage("Plate", bar, new Color(0.09f, 0.06f, 0.05f, 0.95f), plainFrame);
        PlaceFixed(
            plate.rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(Mathf.Max(1, count) * (size + gap) + 24f, size + 36f)
        );
        plate.raycastTarget = false;

        for (int i = 0; i < count; i++)
        {
            int index = i;
            PowerData data = powerManager.GetUnlockedPower(i);

            Image border = NewImage("Slot" + (i + 1), bar, SlotTint(false), slotSprite);
            float x = (i - (count - 1) / 2f) * (size + gap);
            PlaceFixed(
                border.rectTransform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x, 0f), new Vector2(size, size)
            );

            Button button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = border;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => powerManager.TryUseSlot(index));

            if (!artSlots)
            {
                Image background = NewImage("Bg", border.transform, new Color(0.10f, 0.08f, 0.06f));
                Stretch(background.rectTransform, 6f);
                background.raycastTarget = false;
            }

            AddIcon(border.transform, data, inset, 16);

            Image overlay = NewImage("Cooldown", border.transform, new Color(0f, 0f, 0f, 0.68f), whiteSprite);
            Stretch(overlay.rectTransform, inset - 2f);
            overlay.type = Image.Type.Filled;
            overlay.fillMethod = Image.FillMethod.Radial360;
            overlay.fillOrigin = (int)Image.Origin360.Top;
            overlay.fillClockwise = false;
            overlay.fillAmount = 0f;
            overlay.raycastTarget = false;

            Text cooldownText = NewText("CooldownText", border.transform, "", 36, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(cooldownText.rectTransform);
            AddOutline(cooldownText);

            Text levelText = AddLevelBadge(border.transform, new Vector2(1f, 1f), new Vector2(10f, 10f));

            Image keyBadge = NewImage("KeyBadge", border.transform, new Color(0.30f, 0.22f, 0.14f), plainFrame);
            PlaceFixed(
                keyBadge.rectTransform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -8f), new Vector2(i < 4 ? 62f : 40f, 40f)
            );
            keyBadge.raycastTarget = false;

            Text keyText = NewText("Key", keyBadge.transform, PowerManager.KeyLabel(i), 23, readyColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(keyText.rectTransform);
            AddOutline(keyText);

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
        Vector2 center = new Vector2(0.5f, 0.5f);

        Image dim = NewImage("Window", canvasRoot, new Color(0.04f, 0.02f, 0.02f, 0.78f));
        Stretch(dim.rectTransform);
        windowRoot = dim.gameObject;
        windowGroup = windowRoot.AddComponent<CanvasGroup>();

        bool hasBook = panelSprite != null;
        float aspect = hasBook ? panelSprite.rect.height / panelSprite.rect.width : 0.6f;
        Vector2 bookSize = new Vector2(bookWidth, bookWidth * aspect);

        bookRoot = NewRect("Book", windowRoot.transform);
        PlaceFixed(bookRoot, center, center, Vector2.zero, bookSize);

        closedOffsetX = coverSprite != null ? -spineX * 0.5f * bookWidth : 0f;

        if (shadowSprite != null)
        {
            Image shadowImage = NewImage("Shadow", bookRoot, new Color(1f, 1f, 1f, 0.8f), shadowSprite);
            PlaceFixed(shadowImage.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(bookSize.x * 1.02f, 110f));
            shadowImage.raycastTarget = false;
            shadow = shadowImage.rectTransform;
        }

        leftHalf = NewBookHalf("LeftHalf", 0f, spineX);
        NewBookHalf("RightHalf", spineX, 1f);

        Sprite coverBack = coverInsideSprite != null ? coverInsideSprite : leftHalf.sprite;
        Sprite lastBack = coverBack;
        Sprite underRight = null;

        bool hasPages = coverSprite != null && flippingPages > 0
            && writtenPageFronts.Length > 0 && writtenPageBacks.Length > 0;

        if (hasPages)
        {
            lastBack = PickPage(writtenPageBacks, flippingPages - 1, null);
            underRight = PickPage(writtenPageFronts, flippingPages, null);
        }

        if (coverSprite != null)
        {
            inkLeft = NewInkPage("InkLeft", 0f, spineX, lastBack);
            inkRight = NewInkPage("InkRight", spineX, 1f, underRight);
        }

        leavesRoot = NewRect("Leaves", bookRoot);
        Stretch(leavesRoot);

        if (coverSprite != null)
        {
            if (hasPages)
            {
                for (int i = 0; i < flippingPages; i++)
                {
                    Sprite front = PickPage(writtenPageFronts, i, null);
                    Sprite back = PickPage(writtenPageBacks, i, null);
                    pageLeaves.Add(NewLeaf("Page" + (i + 1), front, back));
                }
            }

            coverLeaf = NewLeaf("Cover", coverSprite, coverBack);
        }

        RectTransform pages = NewRect("Pages", bookRoot);
        Stretch(pages);
        pagesGroup = pages.gameObject.AddComponent<CanvasGroup>();

        RectTransform left = NewPage("LeftPage", pages, leftPage);
        RectTransform right = NewPage("RightPage", pages, rightPage);
        BuildPowerList(left);
        BuildDetail(right);

        RectTransform decor = NewRect("Decor", bookRoot);
        Stretch(decor);
        decorGroup = decor.gameObject.AddComponent<CanvasGroup>();

        if (ribbonSprite != null)
        {
            Image ribbonImage = NewImage("Ribbon", decor, Color.white, ribbonSprite);
            float ribbonWidth = 72f;
            float ribbonHeight = ribbonWidth * ribbonSprite.rect.height / ribbonSprite.rect.width;
            ribbonRestY = 14f;
            PlaceFixed(ribbonImage.rectTransform, new Vector2(spineX, 1f), new Vector2(0.5f, 1f), new Vector2(0f, ribbonRestY), new Vector2(ribbonWidth, ribbonHeight));
            ribbonImage.raycastTarget = false;
            ribbon = ribbonImage.rectTransform;
        }

        Button closeButton = NewButton("CloseButton", decor, "X", 30, out _);
        PlaceFixed(
            (RectTransform)closeButton.transform,
            new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(-104f, -96f), new Vector2(56f, 56f)
        );
        closeButton.onClick.AddListener(Close);
    }

    private BookLeaf NewLeaf(string objectName, Sprite frontSprite, Sprite backSprite)
    {
        RectTransform rect = NewRect(objectName, leavesRoot);
        rect.anchorMin = new Vector2(spineX, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        BookLeaf leaf = rect.gameObject.AddComponent<BookLeaf>();
        leaf.SetSprites(frontSprite, backSprite);
        leaf.CameraDistance = perspective;
        leaf.raycastTarget = false;
        return leaf;
    }

    private void ApplyShadow(float openAmount)
    {
        if (shadow == null)
            return;

        float closedWidth = bookRoot.sizeDelta.x * (1f - spineX);
        float width = Mathf.Lerp(closedWidth, bookRoot.sizeDelta.x, openAmount) * 1.02f;
        float x = Mathf.Lerp(bookRoot.sizeDelta.x * spineX * 0.5f, 0f, openAmount);
        shadow.sizeDelta = new Vector2(width, shadow.sizeDelta.y);
        shadow.anchoredPosition = new Vector2(x, shadow.anchoredPosition.y);
    }

    private Image NewInkPage(string objectName, float fromX, float toX, Sprite sprite)
    {
        if (sprite == null)
            return null;

        Image image = NewImage(objectName, bookRoot, Color.white, sprite);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(fromX, 0f);
        rect.anchorMax = new Vector2(toX, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        image.raycastTarget = false;
        return image;
    }

    private static void SetInk(Image ink, float alpha, bool visible)
    {
        if (ink == null)
            return;

        ink.enabled = visible && alpha > 0.001f;
        ink.color = new Color(1f, 1f, 1f, alpha);
    }

    private Image NewBookHalf(string objectName, float fromX, float toX)
    {
        Sprite half = null;

        if (panelSprite != null)
        {
            Rect r = panelSprite.textureRect;
            half = Sprite.Create(
                panelSprite.texture,
                new Rect(r.x + r.width * fromX, r.y, r.width * (toX - fromX), r.height),
                new Vector2(0.5f, 0.5f),
                panelSprite.pixelsPerUnit
            );
        }

        Image image = NewImage(objectName, bookRoot, half != null ? Color.white : paperColor, half);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(fromX, 0f);
        rect.anchorMax = new Vector2(toX, 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        image.raycastTarget = false;
        return image;
    }

    private void BuildPowerList(RectTransform page)
    {
        Vector2 top = new Vector2(0.5f, 1f);

        Text title = NewText("Title", page, windowTitle, 48, inkColor, TextAnchor.MiddleCenter, FontStyle.Bold, font);
        PlaceTop(title.rectTransform, 0f, 62f);

        AddDivider(page, -60f);

        const float cell = 128f;
        const float spacing = 22f;
        const int columns = 3;
        float gridWidth = columns * cell + (columns - 1) * spacing;
        float inset = artSlots ? 17f : 9f;

        RectTransform grid = NewRect("PowerList", page);
        PlaceFixed(grid, top, top, new Vector2(0f, -94f), new Vector2(gridWidth, gridWidth));

        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(cell, cell);
        layout.spacing = new Vector2(spacing, spacing);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = columns;
        layout.childAlignment = TextAnchor.UpperCenter;

        int total = Mathf.Max(bookSlots, powerManager.PowerCount);

        for (int i = 0; i < total; i++)
        {
            if (i >= powerManager.PowerCount)
            {
                Color lockedTint = artSlots ? new Color(0.62f, 0.55f, 0.48f, 0.55f) : new Color(0.45f, 0.36f, 0.25f, 0.45f);
                Image empty = NewImage("Locked" + i, grid, lockedTint, slotSprite);
                empty.raycastTarget = false;

                Text mark = NewText("Mark", empty.transform, "?", 44, artSlots ? new Color(0.85f, 0.75f, 0.55f, 0.6f) : new Color(0.30f, 0.21f, 0.13f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
                Stretch(mark.rectTransform);
                gridCells.Add(empty.rectTransform);
                continue;
            }

            int index = i;
            PowerData data = powerManager.GetPower(i);

            Image border = NewImage("Power" + i, grid, Color.white, slotSprite);
            Button button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = border;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.86f, 0.86f, 0.86f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            button.colors = colors;
            button.onClick.AddListener(() => SelectPower(index));

            if (!artSlots)
            {
                Image background = NewImage("Bg", border.transform, new Color(0.10f, 0.08f, 0.06f));
                Stretch(background.rectTransform, 6f);
                background.raycastTarget = false;
            }

            AddIcon(border.transform, data, inset, 18);

            Image glow = null;
            if (glowSprite != null)
            {
                glow = NewImage("Glow", border.transform, Color.white, glowSprite);
                Stretch(glow.rectTransform, -16f);
                glow.raycastTarget = false;
            }

            Text levelText = AddLevelBadge(border.transform, new Vector2(1f, 0f), new Vector2(10f, -10f));

            listSlots.Add(new ListSlot { border = border, glow = glow, levelText = levelText });
            gridCells.Add(border.rectTransform);
        }

        Text reagentsHeader = NewText("ReagentsTitle", page, reagentsTitle, 32, inkColor, TextAnchor.MiddleCenter, FontStyle.Bold, font);
        PlaceTop(reagentsHeader.rectTransform, -540f, 38f);

        bookReagentsText = NewText("Reagents", page, "", 27, inkColor, TextAnchor.UpperCenter);
        PlaceTop(bookReagentsText.rectTransform, -580f, 76f);

        Text hint = NewText("Hint", page, closeHint, 22, new Color(inkColor.r, inkColor.g, inkColor.b, 0.75f), TextAnchor.MiddleCenter, FontStyle.Italic);
        PlaceFixed(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(500f, 30f));
    }

    private void BuildDetail(RectTransform page)
    {
        Vector2 top = new Vector2(0.5f, 1f);

        levelLabel = NewText("LevelLabel", page, "", 26, inkColor, TextAnchor.MiddleCenter, FontStyle.Italic);
        PlaceTop(levelLabel.rectTransform, 0f, 34f);

        nameText = NewText("Name", page, "", 50, inkColor, TextAnchor.MiddleCenter, FontStyle.Bold, font);
        PlaceTop(nameText.rectTransform, -30f, 64f);

        AddDivider(page, -94f);

        descText = NewText("Description", page, "", DescriptionSize, inkColor, TextAnchor.UpperCenter);
        descText.lineSpacing = 0.95f;

        loreText = NewText("Lore", page, "", LoreSize, new Color(inkColor.r, inkColor.g, inkColor.b, 0.72f), TextAnchor.UpperCenter, FontStyle.Italic);
        loreText.lineSpacing = 0.95f;

        statsBox = boxSprite != null
            ? NewImage("StatsBox", page, Color.white, boxSprite)
            : NewImage("StatsBox", page, new Color(0.40f, 0.26f, 0.12f, 0.14f));
        statsBox.raycastTarget = false;

        statsText = NewText("Stats", statsBox.transform, "", StatsSize, inkColor, TextAnchor.UpperLeft);
        Stretch(statsText.rectTransform, 22f);

        upgradeButton = NewButton("UpgradeButton", page, upgradeButtonLabel, 32, out upgradeLabel);
        PlaceFixed((RectTransform)upgradeButton.transform, top, top, new Vector2(0f, UpgradeButtonY), new Vector2(290f, 76f));
        upgradeButton.onClick.AddListener(() =>
        {
            if (powerManager.IsUnlocked(selectedIndex))
                powerManager.TryUpgrade(selectedIndex);
            else
                powerManager.TryPurchase(selectedIndex);
        });

        // bifurcação do 3º espaço: aparece no lugar do botão Comprar quando os espaços acabam
        forkGoldButton = NewButton("ForkGold", page, "", 26, out forkGoldLabel);
        PlaceFixed((RectTransform)forkGoldButton.transform, top, top, new Vector2(-124f, UpgradeButtonY), new Vector2(232f, 76f));
        forkGoldButton.onClick.AddListener(() => powerManager.TryUnlockGoldSlot());

        forkLevelButton = NewButton("ForkLevel", page, "", 26, out forkLevelLabel);
        PlaceFixed((RectTransform)forkLevelButton.transform, top, top, new Vector2(124f, UpgradeButtonY), new Vector2(232f, 76f));
        forkLevelButton.onClick.AddListener(() => powerManager.TryUnlockLevelSlot());

        // botão no canto de cima: alterna entre os detalhes e a árvore do poder
        Button treeToggle = NewButton("TreeToggle", page, "Árvore", 24, out treeToggleLabel);
        PlaceFixed((RectTransform)treeToggle.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 4f), new Vector2(130f, 46f));
        treeToggle.onClick.AddListener(ToggleTree);

        tree = new GrimoireTree(this, powerManager, page);
    }

    private void ToggleTree()
    {
        tree.Visible = !tree.Visible;
        Sound.Play("page");
        RefreshDetail();
    }

    private const int DescriptionSize = 29;
    private const int LoreSize = 25;
    private const int StatsSize = 27;
    private const float DetailTop = -122f;
    private const float UpgradeButtonY = -584f;

    private void LayoutDetail()
    {
        float limit = UpgradeButtonY - 16f;

        for (int shrink = 0; shrink <= 6; shrink++)
        {
            descText.fontSize = DescriptionSize - shrink;
            loreText.fontSize = LoreSize - shrink;
            statsText.fontSize = StatsSize - Mathf.Min(shrink, 3);

            float y = DetailTop;
            y = PlaceFlow(descText, y, 6f) - 12f;
            y = string.IsNullOrEmpty(loreText.text) ? y : PlaceFlow(loreText, y, 22f) - 18f;

            float statsHeight = statsText.preferredHeight + 44f;
            PlaceTop(statsBox.rectTransform, y, statsHeight);

            if (y - statsHeight >= limit)
                return;
        }
    }

    private static float PlaceFlow(Text text, float y, float sideInset)
    {
        PlaceTop(text.rectTransform, y, 10f, sideInset);
        float height = text.preferredHeight;
        text.rectTransform.sizeDelta = new Vector2(-2f * sideInset, height);
        return y - height;
    }

    private Color SlotTint(bool ready)
    {
        if (artSlots)
            return ready ? Color.white : new Color(0.5f, 0.5f, 0.5f);

        return ready ? readyColor : notReadyColor;
    }

    private void UpdateHotbar()
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
        {
            HotbarSlot slot = hotbarSlots[i];
            float remaining = powerManager.GetUnlockedCooldownRemaining(i);
            float total = Mathf.Max(0.01f, powerManager.GetUnlockedCooldown(i));
            bool ready = remaining <= 0f;

            if (ready && !slot.wasReady)
            {
                slot.pulse = 1f;
                Sound.Play("ready");
            }
            slot.wasReady = ready;

            slot.pulse = Mathf.Max(0f, slot.pulse - Time.unscaledDeltaTime * 4f);
            slot.border.rectTransform.localScale = Vector3.one * (1f + 0.15f * slot.pulse);

            slot.cooldownOverlay.enabled = !ready;
            slot.cooldownOverlay.fillAmount = ready ? 0f : Mathf.Clamp01(remaining / total);
            slot.cooldownText.text = ready ? "" : remaining.ToString(remaining >= 10f ? "0" : "0.0");
            slot.border.color = SlotTint(ready);
        }
    }

    private void SelectPower(int index)
    {
        if (powerManager.PowerCount == 0)
            return;

        int newIndex = Mathf.Clamp(index, 0, powerManager.PowerCount - 1);
        if (newIndex != selectedIndex) Sound.Play("page");
        selectedIndex = newIndex;
        RefreshAll();
    }

    private void RefreshAll()
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
            hotbarSlots[i].levelText.text = "Nv " + powerManager.GetUnlockedPowerLevel(i);

        for (int i = 0; i < listSlots.Count; i++)
        {
            ListSlot slot = listSlots[i];
            bool selected = i == selectedIndex;

            int level = powerManager.GetLevel(i);

            slot.levelText.text = level > 0 ? "Nv " + level : "Bloqueado";

            if (slot.glow != null)
                slot.glow.enabled = selected;
            else
                slot.border.color = selected ? readyColor : notReadyColor;
        }

        RefreshDetail();
    }

    private Image reagentPlate;

    private void RefreshReagents()
    {
        // o ouro só aparece depois de encontrado: a placa cresce uma linha
        if (reagentPlate != null)
        {
            bool hasGold = Inventory != null && Inventory.GetQuantity(ReagentType.Gold) > 0;
            Vector2 size = reagentPlate.rectTransform.sizeDelta;
            reagentPlate.rectTransform.sizeDelta = new Vector2(size.x, hasGold ? 192f : 158f);
        }

        if (hudReagentsText != null)
            hudReagentsText.text = ReagentList(true, "\n");

        if (bookReagentsText != null)
            bookReagentsText.text = ReagentList(false, "     ");
    }

    private string ReagentList(bool onDark, string separator)
    {
        string result = "";

        for (int i = 0; i < AllReagents.Length; i++)
        {
            ReagentType type = AllReagents[i];
            int have = Inventory != null ? Inventory.GetQuantity(type) : 0;

            if (type == ReagentType.Gold && have <= 0)
                continue;

            if (i > 0)
                result += (!onDark && i % 2 == 0) ? "\n" : separator;

            result += "<color=" + ReagentColor(type, onDark) + ">" + ReagentName(type) + "</color>  " + have;
        }

        return result;
    }

    private void RefreshDetail()
    {
        if (!IsOpen || powerManager.PowerCount == 0)
            return;

        int i = selectedIndex;
        PowerData data = powerManager.GetPower(i);
        int level = powerManager.GetLevel(i);

        bool unlocked = powerManager.IsUnlocked(i);
        bool max = unlocked && powerManager.IsMaxLevel(i);

        levelLabel.text = unlocked
            ? "Nível " + level + " de " + data.maxLevel
            : "Bloqueado";

        nameText.text = data.powerName;

        // aba da árvore: esconde os detalhes e deixa a árvore desenhar a página
        bool showTree = tree.Visible;
        treeToggleLabel.text = showTree ? "Detalhes" : "Árvore";
        descText.gameObject.SetActive(!showTree);
        loreText.gameObject.SetActive(!showTree);
        statsBox.gameObject.SetActive(!showTree);
        upgradeButton.gameObject.SetActive(!showTree);
        forkGoldButton.gameObject.SetActive(false);
        forkLevelButton.gameObject.SetActive(false);

        if (showTree)
        {
            tree.Show(i);
            return;
        }

        loreText.text = data.lore;
        descText.text = data.description;

        string statName = string.IsNullOrEmpty(data.statLabel) ? "Dano" : data.statLabel;
        string stats;

        if (!unlocked)
        {
            stats =
                statName + ":  <b>" + Format(data.baseDamage) + "</b>\n" +
                "Recarga:  <b>" + Format(data.baseCooldown) + "s</b>\n";

            if (data.fusionOnly)
            {
                stats += "<i>Só se aprende por uma fusão na árvore.</i>";
                upgradeButton.interactable = false;
                upgradeLabel.text = "Fusão";
            }
            else if (!powerManager.HasFreeSlot)
            {
                stats += SlotsFullText();
                ShowForkOrFull();
            }
            else
            {
                powerManager.GetUpgradeCost(i, out int first, out int second);

                stats += "<i>Custo para desbloquear:</i>\n" + CostLines(data, first, second) + "\n" +
                         "<i>Espaços usados: " + powerManager.LearnedPowerCount + " de " + powerManager.MaxPowers + "</i>";

                upgradeButton.interactable = powerManager.CanAffordPurchase(i);
                upgradeLabel.text = "Comprar";
            }
        }
        else
        {
            // valores do PowerManager: já incluem os bônus da árvore
            stats =
                statName + ":  <b>" + Format(powerManager.GetDamage(i)) + "</b>" +
                (max ? "" : "   →   " + Format(powerManager.GetDamageAt(i, level + 1))) + "\n" +
                "Recarga:  <b>" + Format(powerManager.GetCooldown(i)) + "s</b>" +
                (max ? "" : "   →   " + Format(powerManager.GetCooldownAt(i, level + 1)) + "s") + "\n";

            if (max)
            {
                stats += "<b>" + maxLevelLabel + "!</b>";
                upgradeButton.interactable = false;
                upgradeLabel.text = maxLevelLabel;
            }
            else
            {
                powerManager.GetUpgradeCost(i, out int first, out int second);

                stats += "<i>Custo do próximo nível:</i>\n" + CostLines(data, first, second);

                upgradeButton.interactable = powerManager.CanAffordUpgrade(i);
                upgradeLabel.text = upgradeButtonLabel;
            }
        }

        statsText.text = stats;
        LayoutDetail();
    }

    private string CostLines(PowerData data, int first, int second)
    {
        return data.firstReagent == data.secondReagent
            ? CostLine(data.firstReagent, first + second)
            : CostLine(data.firstReagent, first) + "\n" + CostLine(data.secondReagent, second);
    }

    private string SlotsFullText()
    {
        string text = "<i>Seus " + powerManager.MaxPowers + " espaços de poder estão ocupados.</i>\n";

        if (powerManager.ChosenExtraSlot == PowerManager.ExtraSlot.None)
            text += "Abra um 3º espaço com <b>Ouro</b> ou pelo <b>nível</b>.\n<i>Só dá para escolher um dos dois.</i>";
        else
            text += "<i>Este poder fica para a próxima partida.</i>";

        return text;
    }

    // espaços cheios: mostra a bifurcação (se ainda não escolheu) ou avisa que acabou
    private void ShowForkOrFull()
    {
        if (powerManager.ChosenExtraSlot != PowerManager.ExtraSlot.None)
        {
            upgradeButton.interactable = false;
            upgradeLabel.text = "Sem espaço";
            return;
        }

        upgradeButton.gameObject.SetActive(false);
        forkGoldButton.gameObject.SetActive(true);
        forkLevelButton.gameObject.SetActive(true);

        forkGoldLabel.text = powerManager.GoldSlotCost + " de Ouro";
        forkGoldButton.interactable = powerManager.CanUnlockGoldSlot();

        forkLevelLabel.text = PlayerLevelBridge.IsAvailable
            ? "Nível " + powerManager.LevelSlotRequirement
            : "Nível (em breve)";
        forkLevelButton.interactable = powerManager.CanUnlockLevelSlot();
    }

    internal string CostLine(ReagentType type, int needed)
    {
        int have = Inventory != null ? Inventory.GetQuantity(type) : 0;
        string color = have >= needed ? "#2E6B2E" : "#A01828";

        return "<color=" + color + ">   • " + needed + " " + ReagentName(type) +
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
            case ReagentType.Gold: return "Ouro";
            default: return type.ToString();
        }
    }

    private static string ReagentColor(ReagentType type, bool onDark)
    {
        switch (type)
        {
            case ReagentType.Sulfur: return onDark ? "#F2CF4A" : "#8A5A00";
            case ReagentType.Mercury: return onDark ? "#C9D6E2" : "#3F4E5E";
            case ReagentType.Salt: return onDark ? "#F4EFE6" : "#6B5A45";
            case ReagentType.Dew: return onDark ? "#7FD8FF" : "#17607E";
            case ReagentType.Gold: return onDark ? "#FFD34D" : "#9A6A00";
            default: return onDark ? "#FFFFFF" : "#000000";
        }
    }

    private static string Format(float value)
    {
        return value.ToString("0.#");
    }

    private void AddIcon(Transform slot, PowerData data, float inset, int fallbackFontSize)
    {
        bool hasIcon = data.icon != null;

        Image icon = NewImage(
            "Icon", slot,
            hasIcon ? Color.white : new Color(0.55f, 0.25f, 0.12f),
            data.icon
        );
        Stretch(icon.rectTransform, inset);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        if (!hasIcon)
        {
            Text fallback = NewText("NameFallback", slot, data.powerName, fallbackFontSize, Color.white, TextAnchor.MiddleCenter);
            Stretch(fallback.rectTransform, inset);
            AddOutline(fallback);
        }
    }

    private Text AddLevelBadge(Transform slot, Vector2 corner, Vector2 offset)
    {
        Image badge = NewImage("LevelBadge", slot, new Color(0.22f, 0.14f, 0.09f), plainFrame);
        PlaceFixed(badge.rectTransform, corner, corner, offset, new Vector2(72f, 38f));
        badge.raycastTarget = false;

        Text text = NewText("Level", badge.transform, "", 26, readyColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(text.rectTransform);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        AddOutline(text);
        return text;
    }

    private void AddDivider(RectTransform page, float y)
    {
        Vector2 top = new Vector2(0.5f, 1f);

        if (dividerSprite != null)
        {
            Image ornament = NewImage("Divider", page, Color.white, dividerSprite);
            PlaceFixed(ornament.rectTransform, top, top, new Vector2(0f, y), new Vector2(340f, 30f));
            ornament.raycastTarget = false;
            return;
        }

        Image line = NewImage("Divider", page, new Color(inkColor.r, inkColor.g, inkColor.b, 0.35f));
        PlaceTop(line.rectTransform, y - 12f, 3f, 70f);
        line.raycastTarget = false;
    }

    private RectTransform NewPage(string objectName, Transform parent, Rect area)
    {
        RectTransform page = NewRect(objectName, parent);
        page.anchorMin = new Vector2(area.xMin, area.yMin);
        page.anchorMax = new Vector2(area.xMax, area.yMax);
        page.offsetMin = Vector2.zero;
        page.offsetMax = Vector2.zero;
        return page;
    }

    internal RectTransform NewRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    internal Image NewImage(string objectName, Transform parent, Color color, Sprite sprite = null)
    {
        RectTransform rect = NewRect(objectName, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;

        if (sprite != null && sprite.border.sqrMagnitude > 0f)
            image.type = Image.Type.Sliced;

        return image;
    }

    internal Text NewText(
        string objectName, Transform parent, string content, int fontSize,
        Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal, Font textFont = null)
    {
        RectTransform rect = NewRect(objectName, parent);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = textFont != null ? textFont : bodyFont;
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

    internal Button NewButton(string objectName, Transform parent, string label, int fontSize, out Text labelText)
    {
        Image image = NewImage(objectName, parent, artButtons ? Color.white : buttonColor, buttonSprite);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        if (artButtons)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.disabledColor = new Color(0.55f, 0.5f, 0.5f, 0.75f);
            button.colors = colors;
        }

        labelText = NewText("Label", image.transform, label, fontSize, new Color(1f, 0.93f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Bold, font);
        Stretch(labelText.rectTransform);
        AddOutline(labelText);

        return button;
    }

    internal static void AddOutline(Text text)
    {
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    internal static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    internal static void PlaceTop(RectTransform rect, float y, float height, float sideInset = 0f)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(-2f * sideInset, height);
    }

    internal static void PlaceFixed(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}