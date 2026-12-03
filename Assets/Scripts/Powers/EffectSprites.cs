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
}