using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class BookLeaf : MaskableGraphic
{
    [SerializeField] private Sprite front;
    [SerializeField] private Sprite back;
    [Range(0f, 180f)]
    [SerializeField] private float angle;
    [SerializeField] private float cameraDistance = 3800f;
    [SerializeField] private int segments = 24;

    private bool ShowingFront => angle < 90f;
    private Sprite Current => ShowingFront ? front : back;

    public float Angle
    {
        get => angle;
        set
        {
            value = Mathf.Clamp(value, 0f, 180f);
            if (Mathf.Approximately(angle, value))
                return;

            bool wasFront = ShowingFront;
            angle = value;

            if (wasFront != ShowingFront)
                SetMaterialDirty();

            SetVerticesDirty();
        }
    }

    public float CameraDistance
    {
        get => cameraDistance;
        set { cameraDistance = Mathf.Max(100f, value); SetVerticesDirty(); }
    }

    public void SetSprites(Sprite frontSprite, Sprite backSprite)
    {
        front = frontSprite;
        back = backSprite;
        SetMaterialDirty();
        SetVerticesDirty();
    }

    public override Texture mainTexture
    {
        get
        {
            Sprite sprite = Current;
            return sprite != null ? sprite.texture : s_WhiteTexture;
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0f || r.height <= 0f)
            return;

        Sprite sprite = Current;
        Vector4 uv = sprite != null
            ? UnityEngine.Sprites.DataUtility.GetOuterUV(sprite)
            : new Vector4(0f, 0f, 1f, 1f);

        bool showingFront = ShowingFront;
        float radians = angle * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        float centerY = r.center.y;

        float light = Mathf.Lerp(0.5f, 1f, Mathf.Abs(cos));

        int count = Mathf.Max(1, segments);

        for (int i = 0; i <= count; i++)
        {
            float u = i / (float)count;
            float distance = u * r.width;

            float x = distance * cos;
            float z = distance * sin;
            float scale = cameraDistance / Mathf.Max(1f, cameraDistance - z);

            float screenX = r.xMin + x * scale;
            float bottom = centerY + (r.yMin - centerY) * scale;
            float top = centerY + (r.yMax - centerY) * scale;

            float textureU = Mathf.Lerp(uv.x, uv.z, showingFront ? u : 1f - u);

            float shade = light * Mathf.Lerp(1f - 0.3f * sin, 1f, Mathf.Sqrt(u));
            Color vertexColor = color * new Color(shade, shade, shade, 1f);

            vh.AddVert(new Vector3(screenX, bottom), vertexColor, new Vector2(textureU, uv.y));
            vh.AddVert(new Vector3(screenX, top), vertexColor, new Vector2(textureU, uv.w));
        }

        for (int i = 0; i < count; i++)
        {
            int b = i * 2;
            vh.AddTriangle(b, b + 1, b + 3);
            vh.AddTriangle(b, b + 3, b + 2);
        }
    }
}
