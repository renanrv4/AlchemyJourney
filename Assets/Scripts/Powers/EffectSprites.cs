using UnityEngine;

// Sprites simples gerados por código, para efeitos que ainda não têm arte.
public static class EffectSprites
{
    private static Sprite softCircle;

    // círculo branco de bordas suaves, 1 unidade de diâmetro; a cor vem do SpriteRenderer
    public static Sprite SoftCircle()
    {
        if (softCircle != null)
            return softCircle;

        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float alpha = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        softCircle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return softCircle;
    }

    private static Sprite ring;

    // anel branco com bordas suaves (onda de choque), 1 unidade de diâmetro
    public static Sprite Ring()
    {
        if (ring != null)
            return ring;

        const int size = 128;
        ring = Generate(size, (dx, dy) =>
        {
            float d = Mathf.Sqrt(dx * dx + dy * dy);       // 0 no centro, 1 na borda
            float band = 1f - Mathf.Abs(d - 0.86f) / 0.12f; // faixa perto da borda
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(band));
        });
        return ring;
    }

    private static Sprite vignette;

    // moldura de tela: transparente no meio, forte nas bordas (para esticar na tela toda)
    public static Sprite Vignette()
    {
        if (vignette != null)
            return vignette;

        const int size = 128;
        vignette = Generate(size, (dx, dy) =>
        {
            float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f; // 0 no centro, 1 nos cantos
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
        });
        return vignette;
    }

    // textura quadrada branca; alpha(dx, dy) recebe a posição de -1 a 1
    private static Sprite Generate(int size, System.Func<float, float, float> alpha)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha(dx, dy));
            }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}