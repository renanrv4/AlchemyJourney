using UnityEngine;

// Círculo de aviso/explosão desenhado por código (não precisa de sprite).
//   DangerZone.Warn(...)  -> aviso: o contorno mostra a área e o miolo enche até o golpe acontecer
//   DangerZone.Burst(...) -> clarão rápido que cresce e some (explosão)
public class DangerZone : MonoBehaviour
{
    private static Sprite discSprite;

    private SpriteRenderer ring;
    private SpriteRenderer fill;
    private Transform follow;
    private Color color;
    private float radius;
    private float duration;
    private float age;
    private bool isBurst;

    public static DangerZone Warn(Vector3 position, float radius, float duration, Color color, Transform follow = null)
    {
        DangerZone zone = Create(position, radius, duration, color, false);
        zone.follow = follow;
        return zone;
    }

    public static DangerZone Burst(Vector3 position, float radius, Color color, float duration = 0.3f)
    {
        return Create(position, radius, duration, color, true);
    }

    public void Cancel()
    {
        Destroy(gameObject);
    }

    private static DangerZone Create(Vector3 position, float radius, float duration, Color color, bool burst)
    {
        GameObject go = new GameObject(burst ? "Burst" : "DangerZone");
        go.transform.position = position;

        DangerZone zone = go.AddComponent<DangerZone>();
        zone.radius = radius;
        zone.duration = Mathf.Max(0.05f, duration);
        zone.color = color;
        zone.isBurst = burst;
        zone.ring = zone.CreatePart("Ring", 5);
        zone.fill = zone.CreatePart("Fill", 6);
        zone.Refresh();
        return zone;
    }

    private SpriteRenderer CreatePart(string partName, int order)
    {
        GameObject go = new GameObject(partName);
        go.transform.SetParent(transform, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetDiscSprite();
        sr.sortingLayerName = "Default";
        sr.sortingOrder = order;
        return sr;
    }

    private void Update()
    {
        age += Time.deltaTime;

        if (age >= duration)
        {
            Destroy(gameObject);
            return;
        }

        if (follow != null)
            transform.position = follow.position;

        Refresh();
    }

    private void Refresh()
    {
        float t = Mathf.Clamp01(age / duration);
        float diameter = radius * 2f;

        if (isBurst)
        {
            float size = diameter * Mathf.Lerp(0.6f, 1.1f, 1f - (1f - t) * (1f - t));
            ring.transform.localScale = Vector3.one * size;
            ring.color = WithAlpha(color, 0.9f * (1f - t));
            fill.transform.localScale = Vector3.one * size * 0.8f;
            fill.color = WithAlpha(Color.white, 0.5f * (1f - t));
            return;
        }

        // contorno fixo pulsando + miolo que cresce: quando encher, o golpe acontece
        float pulse = 0.25f + 0.15f * Mathf.Sin(age * 18f);
        ring.transform.localScale = Vector3.one * diameter;
        ring.color = WithAlpha(color, pulse);
        fill.transform.localScale = Vector3.one * diameter * t;
        fill.color = WithAlpha(color, 0.35f + 0.25f * t);
    }

    private static Color WithAlpha(Color c, float a)
    {
        return new Color(c.r, c.g, c.b, a);
    }

    // disco com borda mais forte, 1 unidade de diâmetro
    private static Sprite GetDiscSprite()
    {
        if (discSprite != null)
            return discSprite;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float alpha = 0f;

                if (d <= 1f)
                {
                    float edge = Mathf.InverseLerp(0.82f, 0.97f, d);
                    float outer = 1f - Mathf.InverseLerp(0.97f, 1f, d);
                    alpha = Mathf.Lerp(0.45f, 1f, edge) * outer;
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        discSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return discSprite;
    }
}
