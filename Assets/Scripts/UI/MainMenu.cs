using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tela inicial. Toda a UI é montada em código (mesmo estilo do PowerUI);
// a arte vem de Resources/MainMenu (gerada em pixel art) e das fontes de Resources/Fonts.
public class MainMenu : MonoBehaviour
{
    [Header("Jogo")]
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Personagem na tela (opcional)")]
    [Tooltip("Idle de lado (olhando para a direita no sprite; o código inverte).")]
    [SerializeField] private Sprite[] heroIdleFrames;
    [Tooltip("Idle de frente.")]
    [SerializeField] private Sprite[] heroFrontFrames;
    [SerializeField] private Sprite[] slimeFramesA;
    [SerializeField] private Sprite[] slimeFramesB;
    [SerializeField] private Sprite[] fireFrames;
    [SerializeField] private Sprite[] iceFrames;
    [SerializeField] private Sprite[] slashFrames;

    [Header("Textos")]
    [SerializeField] private string gameTitle = "Alchemy Journey";
    [SerializeField] private string subtitle = "a jornada do alquimista";
    [SerializeField] private string versionLabel = "v0.1 - em desenvolvimento";

    // Ordem alfabética.
    private static readonly string[] CreditNames =
    {
        "Giovanna Marques Mafra",
        "Joab Henrique Marques da Silva",
        "Leticia Andrade de Oliveira Barros",
        "Luiz Eduardo de Andrade Lins",
        "Luma Rios",
        "Mariana Sousa Freire",
        "Renan Santana Costa",
    };

    private const float Px = 4f; // 1 pixel de arte = 4 unidades do canvas (referência 1920x1080 / arte 480x270)

    private static readonly Color Gold = new Color(0.93f, 0.70f, 0.26f);
    private static readonly Color GoldLight = new Color(1f, 0.88f, 0.51f);
    private static readonly Color Paper = new Color(0.93f, 0.86f, 0.70f);
    private static readonly Color Ink = new Color(0.11f, 0.05f, 0.06f);

    private Font titleFont;
    private Font bodyFont;
    private Sprite btnNormal, btnHover, btnPressed, btnDisabled, btnStart, btnStartHover, panelSprite, whiteSprite;

    private RectTransform canvasRect;
    private GameObject mainGroup;
    private GameObject settingsPanel;
    private GameObject creditsPanel;
    private Image fade;
    private Image heroImage;
    private bool starting;

    private Button startButton;
    private Button settingsBackButton;
    private Button creditsBackButton;
    private Text fullscreenLabel;
    private Text bestTimeLabel;
    private Text resetRecordLabel;
    private bool confirmingReset;

    private struct Ember { public RectTransform rt; public Image img; public float speed, sway, phase, baseX; }
    private readonly List<Ember> embers = new List<Ember>();

    // ---------- preferências ----------
    private const string KeyMaster = "menu_volume_master";
    private const string KeyMusic = "menu_volume_music";
    private const string KeySfx = "menu_volume_sfx";
    private const string KeyFullscreen = "menu_fullscreen";

    public static float MusicVolume => PlayerPrefs.GetFloat(KeyMusic, 0.8f);
    public static float SfxVolume => PlayerPrefs.GetFloat(KeySfx, 0.8f);

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.volume = PlayerPrefs.GetFloat(KeyMaster, 1f);
        if (PlayerPrefs.HasKey(KeyFullscreen))
            Screen.fullScreen = PlayerPrefs.GetInt(KeyFullscreen) == 1;

        titleFont = Resources.Load<Font>("Fonts/IMFellEnglish-Regular");
        bodyFont = Resources.Load<Font>("Fonts/CrimsonText-Regular");
        if (titleFont == null) titleFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (bodyFont == null) bodyFont = titleFont;

        btnNormal = LoadSprite("Button_Normal");
        btnHover = LoadSprite("Button_Hover");
        btnPressed = LoadSprite("Button_Pressed");
        btnDisabled = LoadSprite("Button_Disabled");
        btnStart = LoadSprite("Button_Start");
        btnStartHover = LoadSprite("Button_StartHover");
        panelSprite = LoadSprite("Panel");

        Texture2D white = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(0.5f, 0.5f));
    }

    private void Start()
    {
        EnsureEventSystem();
        BuildCanvas();
        BuildBackground();
        BuildEmbers();
        BuildHero();
        BuildMain();
        BuildSettings();
        BuildCredits();
        BuildFade();

        settingsPanel.SetActive(false);
        creditsPanel.SetActive(false);

        EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        StartCoroutine(Fade(1f, 0f, 0.8f, null));
    }

    private void Update()
    {
        AnimateEmbers();
        AnimateHero();

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !starting)
        {
            if (settingsPanel.activeSelf || creditsPanel.activeSelf) ShowMain();
        }

        // Se o mouse clicou fora de um botão, devolve a seleção para o teclado continuar funcionando.
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && kb != null &&
            (kb.downArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
        {
            Button first = settingsPanel.activeSelf ? settingsBackButton : creditsPanel.activeSelf ? creditsBackButton : startButton;
            EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }

    // ---------- ações ----------
    private void StartGame()
    {
        if (starting) return;
        starting = true;
        Sound.Play("start");
        StartCoroutine(Fade(0f, 1f, 0.6f, () => SceneManager.LoadScene(gameSceneName)));
    }

    private void ShowMain()
    {
        settingsPanel.SetActive(false);
        creditsPanel.SetActive(false);
        mainGroup.SetActive(true);
        EventSystem.current.SetSelectedGameObject(startButton.gameObject);
    }

    private void ShowSettings()
    {
        mainGroup.SetActive(false);
        settingsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(settingsBackButton.gameObject);
        confirmingReset = false;
        resetRecordLabel.text = "Apagar recorde";
    }

    private void ShowCredits()
    {
        mainGroup.SetActive(false);
        creditsPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(creditsBackButton.gameObject);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator Fade(float from, float to, float duration, System.Action done)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(fade, Mathf.Lerp(from, to, Mathf.Clamp01(t / duration)));
            yield return null;
        }

        SetAlpha(fade, to);
        fade.raycastTarget = to > 0.01f;
        done?.Invoke();
    }

    // ---------- construção ----------
    private Sprite LoadSprite(string name)
    {
        Sprite s = Resources.Load<Sprite>("MainMenu/" + name);
        if (s == null) Debug.LogWarning("MainMenu: não achei Resources/MainMenu/" + name + ".png");
        return s;
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void BuildCanvas()
    {
        GameObject go = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasRect = go.GetComponent<RectTransform>();
    }

    private void BuildBackground()
    {
        Sprite bg = LoadSprite("Background");
        RectTransform root = NewRect("Background", canvasRect);
        Stretch(root);

        Image img = root.gameObject.AddComponent<Image>();
        img.sprite = bg;
        img.color = Color.white;
        img.raycastTarget = false;

        // cobre a tela inteira mantendo a proporção 16:9 da arte (corta o excesso em vez de esticar)
        AspectRatioFitter fit = root.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.sizeDelta = Vector2.zero;
    }

    private void BuildEmbers()
    {
        RectTransform layer = NewRect("Embers", canvasRect);
        Stretch(layer);

        Color[] palette = { new Color(1f, 0.78f, 0.35f), new Color(1f, 0.55f, 0.25f), new Color(0.95f, 0.30f, 0.30f), new Color(1f, 0.92f, 0.65f) };
        for (int i = 0; i < 46; i++)
        {
            RectTransform rt = NewRect("Ember", layer);
            float size = Random.value < 0.25f ? 2f * Px : Px;
            rt.sizeDelta = new Vector2(size, size);

            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = whiteSprite;
            img.raycastTarget = false;
            Color c = palette[Random.Range(0, palette.Length)];
            img.color = new Color(c.r, c.g, c.b, 0f);

            Ember e = new Ember
            {
                rt = rt,
                img = img,
                speed = Random.Range(25f, 70f),
                sway = Random.Range(10f, 40f),
                phase = Random.Range(0f, 10f),
                baseX = Random.Range(-980f, 980f),
            };
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(e.baseX, Random.Range(-560f, 560f));
            embers.Add(e);
        }
    }

    private void AnimateEmbers()
    {
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        for (int i = 0; i < embers.Count; i++)
        {
            Ember e = embers[i];
            Vector2 p = e.rt.anchoredPosition;
            p.y += e.speed * dt;
            if (p.y > 580f) { p.y = -580f; e.baseX = Random.Range(-980f, 980f); embers[i] = e; }
            p.x = e.baseX + Mathf.Sin(t * 0.8f + e.phase) * e.sway;
            e.rt.anchoredPosition = p;

            // aparece e some suavemente, piscando de leve
            float life = Mathf.InverseLerp(-580f, 580f, p.y);
            float a = Mathf.Sin(life * Mathf.PI) * (0.55f + 0.3f * Mathf.Sin(t * 5f + e.phase));
            Color c = e.img.color; c.a = Mathf.Clamp01(a);
            e.img.color = c;
        }
    }

    private const float HeroX = 640f;
    private const float HeroY = -90f;
    private const float AttackX = -690f;   // no meio dos dois slimes
    private const float AttackY = -20f;    // mais alto: fica atras deles
    private const float BehindScale = 0.85f; // menor = mais longe da camera
    private const int IdleFrameCount = 4;

    private RectTransform heroRect;
    private Vector2 heroBase = new Vector2(HeroX, HeroY);
    [Tooltip("Marque se o Baixim de lado estiver olhando para o lado errado (para a direita, longe dos slimes).")]
    [SerializeField] private bool flipSideSprite = true;
    private float heroScale = 1f;
    private float heroSizeMul = 1f;
    private bool heroSide;
    private Image fxImage;
    private Image slashImage;
    private Sprite glowSprite;
    private readonly List<Image> slimes = new List<Image>();
    private readonly List<Sprite[]> slimeSets = new List<Sprite[]>();
    private readonly List<float> slimeBaseY = new List<float>();
    private readonly List<bool> slimeFrozen = new List<bool>();

    private void BuildHero()
    {
        glowSprite = LoadSprite("Glow");
        if (glowSprite != null)
        {
            RectTransform g = NewRect("HeroGlow", canvasRect);
            Place(g, new Vector2(HeroX, HeroY - 60f), new Vector2(800f, 800f));
            Image gi = g.gameObject.AddComponent<Image>();
            gi.sprite = glowSprite;
            gi.raycastTarget = false;
        }

        AddSlime(slimeFramesA, new Vector2(-780f, -380f), 300f);
        AddSlime(slimeFramesB, new Vector2(-600f, -420f), 240f);

        if (heroIdleFrames == null || heroIdleFrames.Length == 0 || heroIdleFrames[0] == null) return;

        heroRect = NewRect("Hero", canvasRect);
        heroRect.anchorMin = heroRect.anchorMax = new Vector2(0.5f, 0.5f);
        heroRect.sizeDelta = new Vector2(620f, 840f);
        heroRect.anchoredPosition = heroBase;

        heroImage = heroRect.gameObject.AddComponent<Image>();
        heroImage.sprite = heroIdleFrames[0];
        heroImage.preserveAspect = true;
        heroImage.raycastTarget = false;

        fxImage = MakeFxImage("SkillFx");
        slashImage = MakeFxImage("SwordSlash");

        // o heroi desenha atras dos slimes (que ficam na frente quando ele teleporta para tras deles)
        if (slimes.Count > 0) heroRect.SetSiblingIndex(slimes[0].transform.GetSiblingIndex());

        StartCoroutine(DemoLoop());
    }

    private Image MakeFxImage(string name)
    {
        RectTransform rt = NewRect(name, canvasRect);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        Image img = rt.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        img.enabled = false;
        return img;
    }

    private void AddSlime(Sprite[] frames, Vector2 pos, float size)
    {
        if (frames == null || frames.Length == 0 || frames[0] == null) return;

        RectTransform rt = NewRect("Slime", canvasRect);
        Place(rt, pos, new Vector2(size, size));
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = frames[0];
        img.preserveAspect = true;
        img.raycastTarget = false;

        slimes.Add(img);
        slimeSets.Add(frames);
        slimeBaseY.Add(pos.y);
        slimeFrozen.Add(false);
    }

    private void AnimateHero()
    {
        float t = Time.unscaledTime;

        if (heroImage != null)
        {
            Sprite[] hs = (heroSide || heroFrontFrames == null || heroFrontFrames.Length == 0) ? heroIdleFrames : heroFrontFrames;
            heroImage.sprite = hs[Mathf.FloorToInt(t * 2f) % hs.Length];
            float bob = Mathf.Round(Mathf.Sin(t * 2f) * 2f) * Px;
            heroRect.anchoredPosition = heroBase + new Vector2(0f, bob);
            // os slimes ficam a esquerda; flipSideSprite inverte o sprite de lado se ele estiver olhando para o outro lado
            heroRect.localScale = new Vector3((heroSide && flipSideSprite) ? -heroScale * heroSizeMul : heroScale * heroSizeMul, heroScale * heroSizeMul, 1f);
        }

        for (int i = 0; i < slimes.Count; i++)
        {
            Vector2 p = slimes[i].rectTransform.anchoredPosition;
            p.y = slimeBaseY[i] + (slimeFrozen[i] ? 0f : Mathf.Round(Mathf.Abs(Mathf.Sin(t * 2.5f + i)) * 5f) * Px);
            slimes[i].rectTransform.anchoredPosition = p;

            if (slimeFrozen[i]) continue;
            Sprite[] set = slimeSets[i];
            int n = Mathf.Min(IdleFrameCount, set.Length);
            slimes[i].sprite = set[Mathf.FloorToInt(t * 5f + i * 2) % n];
        }
    }

    // ---------- ciclo de demonstração: skill -> teleporte -> golpe -> slimes morrem -> repete ----------
    private static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);

    private IEnumerator DemoLoop()
    {
        heroSide = false;
        yield return Wait(2.2f);

        while (true)
        {
            // 1) olha para os slimes
            yield return Pulse(0.3f);
            heroSide = true;
            yield return Wait(0.9f);

            // 2) teleporta para perto deles
            yield return Teleport(new Vector2(AttackX, AttackY), false, BehindScale);
            yield return Wait(0.3f);

            // 3) skill de fogo em cima dos slimes: eles queimam e morrem
            yield return Pulse(0.35f);
            Sound.Play("fire");
            if (fireFrames != null && fireFrames.Length > 0)
                yield return PlayFrames(fxImage, fireFrames, new Vector2(-690f, -400f), 6f, 0.07f, false, 4, BurnSlimes);
            else
                BurnSlimes();
            yield return Wait(1.0f);

            // 4) volta para o lugar de origem, olhando para frente, e tudo recomeça
            yield return Teleport(new Vector2(HeroX, HeroY), false, 1f);
            yield return Wait(0.4f);
            yield return RespawnSlimes();
            yield return Wait(2.2f);
        }
    }

    private void BurnSlimes()
    {
        StartCoroutine(TintSlimes(new Color(1f, 0.6f, 0.45f)));
        KillSlimes();
    }

    private IEnumerator Pulse(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            heroScale = 1f + Mathf.Sin(t / duration * Mathf.PI) * 0.07f;
            yield return null;
        }
        heroScale = 1f;
    }

    private IEnumerator PlayFrames(Image img, Sprite[] frames, Vector2 pos, float scale, float frameTime, bool flipX, int callbackFrame, System.Action callback)
    {
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
        img.enabled = true;

        for (int i = 0; i < frames.Length; i++)
        {
            img.sprite = frames[i];
            img.rectTransform.sizeDelta = frames[i].rect.size * scale;
            if (i == callbackFrame) callback?.Invoke();
            yield return Wait(frameTime);
        }

        img.enabled = false;
    }

    private IEnumerator Teleport(Vector2 to, bool sideAfter, float sizeAfter)
    {
        Sound.Play("teleport", 0.7f);
        StartCoroutine(Flash(heroBase));

        float t = 0f;
        while (t < 0.16f)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(t / 0.16f);
            heroScale = k;
            SetAlpha(heroImage, k);
            yield return null;
        }

        heroBase = to;
        heroSide = sideAfter;
        heroSizeMul = sizeAfter;
        StartCoroutine(Flash(to));

        t = 0f;
        while (t < 0.16f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.16f);
            heroScale = k;
            SetAlpha(heroImage, k);
            yield return null;
        }

        heroScale = 1f;
        SetAlpha(heroImage, 1f);
    }

    private IEnumerator Flash(Vector2 pos)
    {
        if (glowSprite == null) yield break;

        RectTransform rt = NewRect("TeleportFlash", canvasRect);
        Place(rt, pos, new Vector2(500f, 500f));
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = glowSprite;
        img.raycastTarget = false;

        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.unscaledDeltaTime;
            float k = t / 0.4f;
            rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.3f, k);
            SetAlpha(img, 1f - k);
            yield return null;
        }

        Destroy(rt.gameObject);
    }

    private IEnumerator TintSlimes(Color tint)
    {
        for (int i = 0; i < slimes.Count; i++)
            if (!slimeFrozen[i]) SetRgb(slimes[i], tint);

        yield return Wait(0.6f);

        for (int i = 0; i < slimes.Count; i++)
            if (!slimeFrozen[i]) SetRgb(slimes[i], Color.white);
    }

    private void KillSlimes()
    {
        Sound.Play("slime_die");
        for (int i = 0; i < slimes.Count; i++)
            StartCoroutine(Die(i));
    }

    private IEnumerator Die(int i)
    {
        slimeFrozen[i] = true;
        SetRgb(slimes[i], Color.white);

        Sprite[] set = slimeSets[i];
        for (int f = IdleFrameCount; f < Mathf.Min(set.Length, IdleFrameCount + 4); f++)
        {
            slimes[i].sprite = set[f];
            yield return Wait(0.09f);
        }

        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(slimes[i], 1f - t / 0.4f);
            yield return null;
        }
        SetAlpha(slimes[i], 0f);
    }

    private IEnumerator RespawnSlimes()
    {
        for (int i = 0; i < slimes.Count; i++)
            slimes[i].sprite = slimeSets[i][0];

        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < slimes.Count; i++) SetAlpha(slimes[i], t / 0.5f);
            yield return null;
        }

        for (int i = 0; i < slimes.Count; i++)
        {
            SetAlpha(slimes[i], 1f);
            slimeFrozen[i] = false;
        }
    }

    private static void SetRgb(Graphic g, Color c)
    {
        g.color = new Color(c.r, c.g, c.b, g.color.a);
    }

    private const float ColX = 0f;

    private void BuildMain()
    {
        RectTransform group = NewRect("Main", canvasRect);
        Stretch(group);
        mainGroup = group.gameObject;

        Sprite emblemSprite = LoadSprite("Emblem");
        if (emblemSprite != null)
        {
            RectTransform em = NewRect("Emblem", group);
            Place(em, new Vector2(ColX, 430f), new Vector2(160f, 160f));
            Image ei = em.gameObject.AddComponent<Image>();
            ei.sprite = emblemSprite;
            ei.raycastTarget = false;
        }

        MakeText(group, gameTitle, titleFont, 148, TextAnchor.MiddleCenter, GoldLight, new Vector2(ColX, 270f), new Vector2(1500f, 190f), true);
        MakeText(group, subtitle, bodyFont, 46, TextAnchor.MiddleCenter, Paper, new Vector2(ColX, 165f), new Vector2(1000f, 70f), true, FontStyle.Italic);

        startButton = MakeButton(group, "Começar", new Vector2(ColX, 40f), true, StartGame);
        MakeButton(group, "Configurações", new Vector2(ColX, -110f), false, ShowSettings);
        MakeButton(group, "Créditos", new Vector2(ColX, -210f), false, ShowCredits);
        MakeButton(group, "Sair", new Vector2(ColX, -310f), false, Quit);
        bestTimeLabel = MakeText(group, "", bodyFont, 34, TextAnchor.MiddleCenter, GoldLight, new Vector2(ColX, -400f), new Vector2(700f, 50f), true, FontStyle.Italic);
        RefreshBestTimeLabel();
        MakeText(group, versionLabel, bodyFont, 28, TextAnchor.LowerLeft, new Color(Paper.r, Paper.g, Paper.b, 0.6f), new Vector2(-640f, -500f), new Vector2(640f, 50f), true);
        MakeText(group, "Setas / mouse para navegar  -  Enter para escolher", bodyFont, 28, TextAnchor.LowerRight, new Color(Paper.r, Paper.g, Paper.b, 0.6f), new Vector2(560f, -500f), new Vector2(760f, 50f), true);
    }

    private void BuildSettings()
    {
        RectTransform panel = MakePanel("Settings", new Vector2(1060f, 780f));
        settingsPanel = panel.parent.gameObject;

        MakeText(panel, "Configurações", titleFont, 84, TextAnchor.MiddleCenter, GoldLight, new Vector2(0f, 290f), new Vector2(900f, 110f), true);

        MakeSliderRow(panel, "Volume geral", new Vector2(0f, 150f), KeyMaster, 1f, v => Sound.ApplyVolumes());
        MakeSliderRow(panel, "Música", new Vector2(0f, 40f), KeyMusic, 0.8f, v => Sound.ApplyVolumes());
        MakeSliderRow(panel, "Efeitos sonoros", new Vector2(0f, -70f), KeySfx, 0.8f, v => Sound.ApplyVolumes());

        Button fs = MakeButton(panel, "", new Vector2(-150f, -190f), false, ToggleFullscreen);
        fullscreenLabel = fs.GetComponentInChildren<Text>();
        RefreshFullscreenLabel();

        Button reset = MakeButton(panel, "Apagar recorde", new Vector2(150f, -190f), false, ResetRecord);
        resetRecordLabel = reset.GetComponentInChildren<Text>();

        settingsBackButton = MakeButton(panel, "Voltar", new Vector2(0f, -300f), false, ShowMain);
    }

    private void BuildCredits()
    {
        RectTransform panel = MakePanel("Credits", new Vector2(1060f, 880f));
        creditsPanel = panel.parent.gameObject;

        MakeText(panel, "Créditos", titleFont, 84, TextAnchor.MiddleCenter, GoldLight, new Vector2(0f, 345f), new Vector2(900f, 110f), true);
        MakeText(panel, "feito com carinho por", bodyFont, 38, TextAnchor.MiddleCenter, Paper, new Vector2(0f, 265f), new Vector2(900f, 60f), true, FontStyle.Italic);

        float y = 185f;
        foreach (string n in CreditNames)
        {
            MakeText(panel, n, titleFont, 46, TextAnchor.MiddleCenter, Paper, new Vector2(0f, y), new Vector2(900f, 70f), true);
            y -= 72f;
        }

        creditsBackButton = MakeButton(panel, "Voltar", new Vector2(0f, -375f), false, ShowMain);
    }

    private void BuildFade()
    {
        RectTransform rt = NewRect("Fade", canvasRect);
        Stretch(rt);
        fade = rt.gameObject.AddComponent<Image>();
        fade.sprite = whiteSprite;
        fade.color = new Color(0.02f, 0.01f, 0.04f, 1f);
        fade.raycastTarget = true;
    }

    // ---------- helpers de UI ----------
    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void SetAlpha(Graphic g, float a)
    {
        Color c = g.color; c.a = a; g.color = c;
    }

    private Text MakeText(Transform parent, string content, Font font, int size, TextAnchor anchor, Color color,
                          Vector2 pos, Vector2 boxSize, bool shadow, FontStyle style = FontStyle.Normal)
    {
        RectTransform rt = NewRect("Text", parent);
        Place(rt, pos, boxSize);

        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = anchor;
        t.color = color;
        t.text = content;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        if (shadow)
        {
            Outline o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.95f);
            o.effectDistance = new Vector2(size > 80 ? 5f : 3f, -(size > 80 ? 5f : 3f));
        }

        return t;
    }

    private Button MakeButton(Transform parent, string label, Vector2 pos, bool big, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = NewRect("Button_" + label, parent);
        Vector2 size = big ? new Vector2(96f * Px, 32f * Px) : new Vector2(64f * Px, 20f * Px);
        Place(rt, pos, size);

        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = big ? btnStart : btnNormal;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / Px;

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = big ? btnStartHover : btnHover,
            selectedSprite = big ? btnStartHover : btnHover,
            pressedSprite = btnPressed,
            disabledSprite = btnDisabled,
        };
        b.onClick.AddListener(() => Sound.Play("click"));
        b.onClick.AddListener(onClick);
        rt.gameObject.AddComponent<UiHoverSound>();

        Text t = MakeText(rt, label, titleFont, big ? 64 : 38, TextAnchor.MiddleCenter, big ? Color.white : Paper, Vector2.zero, size, true);
        Stretch(t.rectTransform);
        // texto levemente acima do centro, o brilho do topo do botão pesa visualmente
        t.rectTransform.offsetMin = new Vector2(0f, 4f);
        return b;
    }

    private RectTransform MakePanel(string name, Vector2 size)
    {
        // escurece o fundo atrás do painel
        RectTransform root = NewRect(name, canvasRect);
        Stretch(root);
        Image dim = root.gameObject.AddComponent<Image>();
        dim.sprite = whiteSprite;
        dim.color = new Color(0.02f, 0.01f, 0.04f, 0.55f);

        RectTransform panel = NewRect("Panel", root);
        Place(panel, new Vector2(0f, 0f), size);
        Image img = panel.gameObject.AddComponent<Image>();
        img.sprite = panelSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / Px;

        // os filhos (textos/botões) ficam no painel; o "root" ativa/desativa tudo
        return panel;
    }

    private void MakeSliderRow(RectTransform parent, string label, Vector2 pos, string prefKey, float defaultValue, System.Action<float> onChange)
    {
        MakeText(parent, label, bodyFont, 44, TextAnchor.MiddleLeft, Paper, new Vector2(-250f, pos.y), new Vector2(380f, 70f), true);

        RectTransform sr = NewRect("Slider", parent);
        Place(sr, new Vector2(170f, pos.y), new Vector2(420f, 40f));

        Image back = NewRect("Background", sr).gameObject.AddComponent<Image>();
        back.sprite = whiteSprite;
        back.color = new Color(0.06f, 0.03f, 0.05f, 1f);
        Stretch(back.rectTransform);
        back.rectTransform.offsetMin = new Vector2(0f, 12f);
        back.rectTransform.offsetMax = new Vector2(0f, -12f);

        RectTransform fillArea = NewRect("Fill Area", sr);
        Stretch(fillArea);
        fillArea.offsetMin = new Vector2(8f, 12f);
        fillArea.offsetMax = new Vector2(-8f, -12f);

        RectTransform fill = NewRect("Fill", fillArea);
        Image fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.sprite = whiteSprite;
        fillImg.color = new Color(0.78f, 0.20f, 0.26f);
        fill.sizeDelta = new Vector2(0f, 0f);

        RectTransform handleArea = NewRect("Handle Slide Area", sr);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(16f, 0f);
        handleArea.offsetMax = new Vector2(-16f, 0f);

        RectTransform handle = NewRect("Handle", handleArea);
        handle.sizeDelta = new Vector2(32f, 40f);
        Image handleImg = handle.gameObject.AddComponent<Image>();
        handleImg.sprite = whiteSprite;
        handleImg.color = Gold;
        Outline ho = handle.gameObject.AddComponent<Outline>();
        ho.effectColor = Ink;
        ho.effectDistance = new Vector2(4f, -4f);

        Slider slider = sr.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        ColorBlock cb = slider.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.95f, 0.75f);
        cb.selectedColor = new Color(1f, 0.95f, 0.75f);
        cb.pressedColor = new Color(0.85f, 0.75f, 0.55f);
        slider.colors = cb;

        Text percent = MakeText(parent, "", bodyFont, 40, TextAnchor.MiddleLeft, GoldLight, new Vector2(465f, pos.y), new Vector2(110f, 60f), true);

        slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(prefKey, defaultValue));
        percent.text = Mathf.RoundToInt(slider.value * 100f) + "%";
        slider.onValueChanged.AddListener(v =>
        {
            PlayerPrefs.SetFloat(prefKey, v);
            percent.text = Mathf.RoundToInt(v * 100f) + "%";
            onChange?.Invoke(v);
        });
    }

    private void ToggleFullscreen()
    {
        bool on = !Screen.fullScreen;
        Screen.fullScreen = on;
        PlayerPrefs.SetInt(KeyFullscreen, on ? 1 : 0);
        RefreshFullscreenLabel(on);
    }

    private void RefreshFullscreenLabel() => RefreshFullscreenLabel(Screen.fullScreen);

    private void RefreshFullscreenLabel(bool on)
    {
        if (fullscreenLabel != null) fullscreenLabel.text = on ? "Tela cheia: sim" : "Tela cheia: não";
    }

    private void RefreshBestTimeLabel()
    {
        if (bestTimeLabel == null) return;
        bestTimeLabel.text = BestTime.HasRecord ? "Melhor tempo  " + BestTime.Format(BestTime.Value) : "";
    }
    private void OnDestroy()
    {
        PlayerPrefs.Save();
    }

    private void ResetRecord()
{
    if (!BestTime.HasRecord)
    {
        resetRecordLabel.text = "Sem recorde";
        return;
    }

    if (!confirmingReset)
    {
        confirmingReset = true;
        resetRecordLabel.text = "Tem certeza?";
        return;
    }

    BestTime.Reset();
    confirmingReset = false;
    resetRecordLabel.text = "Recorde apagado";
    RefreshBestTimeLabel();
}
}
