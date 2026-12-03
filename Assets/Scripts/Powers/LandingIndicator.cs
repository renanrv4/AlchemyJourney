using UnityEngine;

// Anel fraco no chão mostrando onde um poder de área vai cair (ex.: Frasco Instável).
// Criado sozinho pelo PowerManager, não precisa colocar na cena.
[RequireComponent(typeof(LineRenderer))]
public class LandingIndicator : MonoBehaviour
{
    private const int Segments = 48;
    private static readonly Color RingColor = new Color(0.75f, 0.95f, 0.5f, 0.35f);

    private LineRenderer line;

    public static LandingIndicator Create()
    {
        return new GameObject("LandingIndicator").AddComponent<LandingIndicator>();
    }

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.loop = true;
        line.useWorldSpace = false;
        line.positionCount = Segments;
        line.widthMultiplier = 0.05f;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.sortingOrder = 2;

        // círculo de raio 1; o tamanho real vem da escala do objeto
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f));
        }

        line.enabled = false;
    }

    private void Update()
    {
        if (!line.enabled)
            return;

        // pulsa de leve para chamar atenção sem atrapalhar
        Color c = RingColor;
        c.a *= 0.7f + 0.3f * Mathf.Sin(Time.time * 4f);
        line.startColor = line.endColor = c;
    }

    public void Show(Vector2 position, float radius)
    {
        transform.position = position;
        transform.localScale = Vector3.one * radius;
        line.enabled = true;
    }

    public void Hide()
    {
        line.enabled = false;
    }
}