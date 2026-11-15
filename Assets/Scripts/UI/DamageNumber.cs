using UnityEngine;

public class DamageNumber : MonoBehaviour
{
    private static Font font;

    private const float Lifetime = 0.8f;
    private const float RiseSpeed = 1.6f;

    private TextMesh text;
    private MeshRenderer meshRenderer;
    private Color baseColor;
    private Vector3 velocity;
    private float age;
    private float startScale;

    public static void Spawn(Vector3 position, float amount, bool lethal = false)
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
        number.Init(Mathf.CeilToInt(amount), lethal);
    }

    private void Init(int value, bool lethal)
    {
        text = gameObject.AddComponent<TextMesh>();
        text.text = value.ToString();
        text.font = font;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 64;
        text.characterSize = 0.05f;

        meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = font.material;
        meshRenderer.sortingLayerName = "Default";
        meshRenderer.sortingOrder = 1000;

        baseColor = lethal
            ? new Color(1f, 0.82f, 0.2f, 1f)
            : new Color(1f, 0.95f, 0.85f, 1f);
        text.color = baseColor;

        startScale = lethal ? 1.35f : 1f;
        velocity = new Vector3(Random.Range(-0.5f, 0.5f), RiseSpeed, 0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = age / Lifetime;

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
