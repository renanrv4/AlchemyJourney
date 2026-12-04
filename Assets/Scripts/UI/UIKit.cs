using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Peças de interface no estilo do menu inicial (botões, painel, slider, texto), usadas pelo menu de pausa.
// Tudo montado em código; a arte vem de Resources/MainMenu.
public static class UIKit
{
    public const float Px = 4f; // 1 pixel de arte = 4 unidades do canvas (referência 1920x1080)

    public static readonly Color Gold = new Color(0.93f, 0.70f, 0.26f);
    public static readonly Color GoldLight = new Color(1f, 0.88f, 0.51f);
    public static readonly Color Paper = new Color(0.93f, 0.86f, 0.70f);
    public static readonly Color Ink = new Color(0.11f, 0.05f, 0.06f);

    private static Font titleFont, bodyFont;
    private static Sprite normal, hover, pressed, disabled, panel, white;

    private static void Load()
    {
        if (normal != null && white != null) return;

        titleFont = Resources.Load<Font>("Fonts/IMFellEnglish-Regular");
        bodyFont = Resources.Load<Font>("Fonts/CrimsonText-Regular");
        if (titleFont == null) titleFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (bodyFont == null) bodyFont = titleFont;

        normal = Resources.Load<Sprite>("MainMenu/Button_Normal");
        hover = Resources.Load<Sprite>("MainMenu/Button_Hover");
        pressed = Resources.Load<Sprite>("MainMenu/Button_Pressed");
        disabled = Resources.Load<Sprite>("MainMenu/Button_Disabled");
        panel = Resources.Load<Sprite>("MainMenu/Panel");

        Texture2D tex = Texture2D.whiteTexture;
        white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static Canvas NewCanvas(string name, Transform parent, int sortingOrder)
    {
        Load();

        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    // tela escurecida + painel central; devolve o painel
    public static RectTransform NewPanel(string name, Transform parent, Vector2 size, out GameObject root)
    {
        Load();

        RectTransform r = NewRect(name, parent);
        Stretch(r);
        Image dim = r.gameObject.AddComponent<Image>();
        dim.sprite = white;
        dim.color = new Color(0.02f, 0.01f, 0.04f, 0.65f);
        root = r.gameObject;

        RectTransform p = NewRect("Panel", r);
        Place(p, Vector2.zero, size);
        Image img = p.gameObject.AddComponent<Image>();
        img.sprite = panel;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / Px;
        return p;
    }

    public static Text Label(Transform parent, string content, bool title, int size, TextAnchor anchor, Color color, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Normal)
    {
        Load();

        RectTransform rt = NewRect("Text", parent);
        Place(rt, pos, box);

        Text t = rt.gameObject.AddComponent<Text>();
        t.font = title ? titleFont : bodyFont;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = anchor;
        t.color = color;
        t.text = content;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        Outline o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.95f);
        float d = size > 80 ? 5f : 3f;
        o.effectDistance = new Vector2(d, -d);
        return t;
    }

    public static Button MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick, Vector2? customSize = null, int fontSize = 38)
    {
        Load();

        RectTransform rt = NewRect("Button_" + label, parent);
        Vector2 size = customSize ?? new Vector2(64f * Px, 20f * Px);
        Place(rt, pos, size);

        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = normal;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / Px;

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = hover,
            selectedSprite = hover,
            pressedSprite = pressed,
            disabledSprite = disabled,
        };
        b.onClick.AddListener(() => Sound.Play("click"));
        b.onClick.AddListener(onClick);
        rt.gameObject.AddComponent<UiHoverSound>();

        Text t = Label(rt, label, true, fontSize, TextAnchor.MiddleCenter, Paper, Vector2.zero, size);
        Stretch(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(0f, 4f);
        return b;
    }

    // linha "nome ---slider--- 80%"; o valor fica salvo em PlayerPrefs
    public static Slider SliderRow(Transform parent, string label, float y, string prefKey, float defaultValue, System.Action<float> onChange)
    {
        Load();

        Label(parent, label, false, 44, TextAnchor.MiddleLeft, Paper, new Vector2(-250f, y), new Vector2(380f, 70f));

        RectTransform sr = NewRect("Slider", parent);
        Place(sr, new Vector2(170f, y), new Vector2(420f, 40f));

        Image back = NewRect("Background", sr).gameObject.AddComponent<Image>();
        back.sprite = white;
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
        fillImg.sprite = white;
        fillImg.color = new Color(0.78f, 0.20f, 0.26f);
        fill.sizeDelta = Vector2.zero;

        RectTransform handleArea = NewRect("Handle Slide Area", sr);
        Stretch(handleArea);
        handleArea.offsetMin = new Vector2(16f, 0f);
        handleArea.offsetMax = new Vector2(-16f, 0f);

        RectTransform handle = NewRect("Handle", handleArea);
        handle.sizeDelta = new Vector2(32f, 40f);
        Image handleImg = handle.gameObject.AddComponent<Image>();
        handleImg.sprite = white;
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

        ColorBlock cb = slider.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.95f, 0.75f);
        cb.selectedColor = new Color(1f, 0.95f, 0.75f);
        cb.pressedColor = new Color(0.85f, 0.75f, 0.55f);
        slider.colors = cb;

        Text percent = Label(parent, "", false, 40, TextAnchor.MiddleLeft, GoldLight, new Vector2(465f, y), new Vector2(110f, 60f));

        slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(prefKey, defaultValue));
        percent.text = Mathf.RoundToInt(slider.value * 100f) + "%";

        float lastTick = -1f;
        slider.onValueChanged.AddListener(v =>
        {
            PlayerPrefs.SetFloat(prefKey, v);
            percent.text = Mathf.RoundToInt(v * 100f) + "%";
            onChange?.Invoke(v);

            // um "tic" a cada 10% para dar retorno ao ajustar o volume
            float tick = Mathf.Round(v * 10f);
            if (!Mathf.Approximately(tick, lastTick)) { lastTick = tick; Sound.Play("hover"); }
        });
        return slider;
    }
}

// toca o som de "hover" quando o mouse passa ou o teclado seleciona o botão
public class UiHoverSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    public void OnPointerEnter(PointerEventData eventData) { Sound.Play("hover"); }
    public void OnSelect(BaseEventData eventData) { Sound.Play("hover"); }
}
