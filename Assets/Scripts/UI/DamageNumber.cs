using UnityEngine;

public class DamageNumber : MonoBehaviour
{
    private static Font font;

    private const float DefaultLifetime = 0.8f;
    private float lifetime = DefaultLifetime;
    private const float RiseSpeed = 1.6f;

    private TextMesh text;
    private MeshRenderer meshRenderer;
    private Color baseColor;
    private Vector3 velocity;
    private float age;
    private float startScale;

    public static void Spawn(Vector3 position, float amount, bool lethal = false)
    {
        Create(position, "" + Mathf.CeilToInt(amount), lethal
            ? new Color(1f, 0.82f, 0.2f, 1f)
            : new Color(1f, 0.95f, 0.85f, 1f), lethal ? 1.35f : 1f);
    }

    // número verde "+15" quando o jogador se cura
    public static void SpawnHeal(Vector3 position, float amount)
    {
        Create(position, "+" + Mathf.CeilToInt(amount), new Color(0.45f, 1f, 0.45f, 1f), 1.2f);
    }

    // texto livre (avisos de nível, etc.), dura mais e sobe devagar
    public static void SpawnText(Vector3 position, string label, Color color, float scale, float duration)
    {
        DamageNumber number = Create(position, label, color, scale);
        number.lifetime = duration;
        number.velocity = new Vector3(0f, 0.8f, 0f);
    }

    private static DamageNumber Create(Vector3 position, string label, Color color, float scale)
    {
        if (font == null)
        {
            font = Resources.Load<Font>("Fonts/IMFellEnglish-Regular");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        GameObject go = new GameObject("DamageNumber");
        go.transform.position = position + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);

        DamageNumber number = go.AddComponent<DamageNumber>();
        number.Init(label, color, scale);
        return number;
    }

    private void Init(string label, Color color, float scale)
    {
        text = gameObject.AddComponent<TextMesh>();
        text.text = label;
        text.font = font;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 64;
        text.characterSize = 0.05f;

        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = font.material;
        meshRenderer.sortingLayerName = "Default";
        meshRenderer.sortingOrder = 1000;

        baseColor = color;
        text.color = baseColor;

        startScale = scale;
        velocity = new Vector3(Random.Range(-0.5f, 0.5f), RiseSpeed, 0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = age / lifetime;

        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += velocity * Time.deltaTime;
        velocity.y = Mathf.Max(0f, velocity.y - 3f * Time.deltaTime);

        float pop = t < 0.15f ? Mathf.Lerp(0.6f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 0.9f, (t - 0.15f) / 0.85f);
        transform.localScale = Vector3.one * (pop * startScale);

        Color c = baseColor;
        c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        text.color = c;
    }
}
