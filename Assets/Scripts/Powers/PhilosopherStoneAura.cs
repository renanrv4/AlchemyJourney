using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Efeito da Pedra Filosofal, criado por código (PowerManager.TryUseStone), sem prefab:
// - na hora: clarão dourado na tela inteira, ondas de choque saindo do jogador e a câmera tremendo;
// - enquanto durar: moldura dourada pulsando nas bordas da tela, brilho atrás do jogador,
//   faíscas girando em volta e o jogador tingido de ouro. Nos últimos instantes tudo pisca, avisando que vai acabar.
public class PhilosopherStoneAura : MonoBehaviour
{
    [Header("Ativação")]
    [Tooltip("Segundos que o clarão da tela leva para sumir.")]
    [SerializeField] private float flashTime = 0.5f;
    [SerializeField] private Color flashColor = new Color(1f, 0.92f, 0.6f, 0.9f);
    [Tooltip("Diâmetro final das ondas de choque, em unidades (o bastante para passar da borda da tela).")]
    [SerializeField] private float shockwaveSize = 26f;
    [SerializeField] private float shockwaveTime = 0.7f;
    [SerializeField] private Color shockwaveColor = new Color(1f, 0.85f, 0.35f, 1f);
    [Tooltip("Força do tremor da câmera, em unidades.")]
    [SerializeField] private float shakeStrength = 0.28f;
    [SerializeField] private float shakeTime = 0.4f;

    [Header("Enquanto dura")]
    [SerializeField] private Color vignetteColor = new Color(1f, 0.78f, 0.22f, 0.5f);
    [Tooltip("Diâmetro do brilho atrás do jogador, em unidades.")]
    [SerializeField] private float glowSize = 3.2f;
    [SerializeField] private Color glowColor = new Color(1f, 0.82f, 0.3f, 0.8f);
    [Tooltip("Quanto o jogador fica dourado (0 = nada, 1 = totalmente).")]
    [SerializeField, Range(0f, 1f)] private float playerTint = 0.55f;
    [SerializeField] private Color tintColor = new Color(1f, 0.85f, 0.35f, 1f);
    [Tooltip("Quantas faíscas giram em volta do jogador.")]
    [SerializeField] private int sparkCount = 8;
    [SerializeField] private float sparkRadius = 1.1f;
    [Tooltip("Graus por segundo que as faíscas giram.")]
    [SerializeField] private float sparkSpeed = 200f;
    [SerializeField] private Color sparkColor = new Color(1f, 0.96f, 0.75f, 1f);
    [Tooltip("Segundos finais em que tudo pisca, avisando que vai acabar.")]
    [SerializeField] private float warnTime = 0.75f;

    private Transform target;
    private float duration;
    private float elapsed;

    private SpriteRenderer body;
    private Color bodyColor;
    private SpriteRenderer glow;
    private readonly List<SpriteRenderer> sparks = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> shockwaves = new List<SpriteRenderer>();

    private GameObject screenRoot;
    private Image flash;
    private Image vignette;

    private Transform cameraTransform;
    private Vector3 lastShake;

    public static PhilosopherStoneAura Spawn(Transform target, float duration)
    {
        GameObject go = new GameObject("PhilosopherStoneAura");
        PhilosopherStoneAura aura = go.AddComponent<PhilosopherStoneAura>();
        aura.target = target;
        aura.duration = duration;
        aura.Build();
        return aura;
    }

    private void Build()
    {
        body = target != null ? target.GetComponentInChildren<SpriteRenderer>() : null;
        int layer = body != null ? body.sortingLayerID : 0;
        int order = body != null ? body.sortingOrder : 0;
        if (body != null)
            bodyColor = body.color;

        // mundo: brilho atrás, faíscas na frente, ondas de choque bem na frente
        glow = NewSprite("Glow", EffectSprites.SoftCircle(), layer, order - 1);
        for (int i = 0; i < sparkCount; i++)
            sparks.Add(NewSprite("Spark", EffectSprites.SoftCircle(), layer, order + 1));
        for (int i = 0; i < 2; i++)
            shockwaves.Add(NewSprite("Shockwave", EffectSprites.Ring(), layer, order + 2));

        // tela: um Canvas só deste efeito, por cima do jogo mas por baixo do HUD e dos menus
        screenRoot = new GameObject("PhilosopherStoneScreen");
        Canvas canvas = screenRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;

        vignette = NewScreenImage("Vignette", EffectSprites.Vignette());
        flash = NewScreenImage("Flash", null);

        if (Camera.main != null)
            cameraTransform = Camera.main.transform;

        LateUpdate();
    }

    private SpriteRenderer NewSprite(string name, Sprite sprite, int layer, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order;
        return sr;
    }

    private Image NewScreenImage(string name, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(screenRoot.transform, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private void LateUpdate()
    {
        if (target == null || elapsed >= duration)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = target.position;

        float fadeIn = Mathf.Clamp01(elapsed / 0.15f);
        float fadeOut = Mathf.Clamp01((duration - elapsed) / 0.25f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * Mathf.PI * 2f * 1.5f);
        bool warning = duration - elapsed < warnTime;
        float blink = warning && Mathf.Repeat(elapsed * 8f, 1f) < 0.4f ? 0.3f : 1f;
        float presence = fadeIn * fadeOut * blink;

        // ---- ativação ----
        float flashT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, flashTime));
        Color f = flashColor;
        f.a *= 1f - flashT * flashT * (3f - 2f * flashT); // some suave
        flash.color = f;

        for (int i = 0; i < shockwaves.Count; i++)
        {
            float t = Mathf.Clamp01((elapsed - i * 0.12f) / Mathf.Max(0.01f, shockwaveTime));
            float eased = 1f - (1f - t) * (1f - t);
            shockwaves[i].transform.localScale = Vector3.one * Mathf.Lerp(0.6f, shockwaveSize, eased);
            Color c = shockwaveColor;
            c.a *= t > 0f && t < 1f ? 1f - t : 0f;
            shockwaves[i].color = c;
        }

        UpdateShake();

        // ---- enquanto dura ----
        Color v = vignetteColor;
        v.a *= (0.75f + 0.25f * pulse) * presence;
        vignette.color = v;

        glow.transform.localScale = Vector3.one * glowSize * (0.9f + 0.15f * pulse) * Mathf.Lerp(0.4f, 1f, fadeIn);
        Color g = glowColor;
        g.a *= (0.7f + 0.3f * pulse) * presence;
        glow.color = g;

        for (int i = 0; i < sparks.Count; i++)
        {
            float angle = (elapsed * sparkSpeed + 360f * i / sparks.Count) * Mathf.Deg2Rad;
            float wobble = 1f + 0.15f * Mathf.Sin(elapsed * 6f + i);
            sparks[i].transform.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.75f, 0f) * sparkRadius * wobble;
            sparks[i].transform.localScale = Vector3.one * (0.2f + 0.06f * Mathf.Sin(elapsed * 10f + i * 1.7f));
            Color s = sparkColor;
            s.a *= presence;
            sparks[i].color = s;
        }

        if (body != null)
            body.color = Color.Lerp(bodyColor, tintColor, playerTint * (0.6f + 0.4f * pulse) * presence);

        elapsed += Time.deltaTime;
    }

    // tremor que vai diminuindo; tira o deslocamento do quadro anterior antes de pôr o novo
    private void UpdateShake()
    {
        if (cameraTransform == null)
            return;

        cameraTransform.position -= lastShake;
        float strength = shakeStrength * Mathf.Clamp01(1f - elapsed / Mathf.Max(0.01f, shakeTime));
        lastShake = strength > 0f ? (Vector3)(Random.insideUnitCircle * strength) : Vector3.zero;
        cameraTransform.position += lastShake;
    }

    private void OnDestroy()
    {
        if (body != null)
            body.color = bodyColor;
        if (cameraTransform != null)
            cameraTransform.position -= lastShake;
        if (screenRoot != null)
            Destroy(screenRoot);
    }
}
