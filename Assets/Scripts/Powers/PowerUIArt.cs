using UnityEngine;

public static class PowerUIArt
{
    public static Sprite CreateFrame()
    {
        const int S = 32;
        const int border = 6;

        Color[] pixels = new Color[S * S];

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(S - 1 - x, S - 1 - y));

                bool lit = Mathf.Min(x, S - 1 - y) <= Mathf.Min(S - 1 - x, y);

                float value;
                if (d == 0) value = 0.12f;
                else if (d <= 2) value = lit ? 1f : 0.68f;
                else if (d <= 4) value = lit ? 0.74f : 0.48f;
                else if (d == 5) value = 0.22f;
                else value = 0.90f;

                pixels[y * S + x] = new Color(value, value, value, 1f);
            }
        }

        Texture2D texture = new Texture2D(S, S, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, S, S),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border)
        );
    }
}
