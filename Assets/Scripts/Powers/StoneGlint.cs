using UnityEngine;

// Brilho dourado flutuando acima da cabeça do jogador enquanto ele tem uma Pedra Filosofal na bolsa.
// O PowerManager adiciona este componente no Player sozinho (não precisa colocar na cena).
public class StoneGlint : MonoBehaviour
{
    [Tooltip("Distância acima do topo do sprite do jogador, em unidades.")]
    [SerializeField] private float heightAboveHead = 0.35f;
    [Tooltip("Tamanho do brilho, em unidades.")]
    [SerializeField] private float size = 0.45f;
    [SerializeField] private Color color = new Color(1f, 0.85f, 0.3f, 1f);

    private PowerManager powerManager;
    private SpriteRenderer body;
    private SpriteRenderer glint;
    private SpriteRenderer core;

    private void Start()
    {
        powerManager = GetComponent<PowerManager>();
        body = GetComponentInChildren<SpriteRenderer>();

        glint = NewSprite("StoneGlint", body != null ? body.sortingOrder + 2 : 10);
        core = NewSprite("StoneGlintCore", body != null ? body.sortingOrder + 3 : 11);
        core.transform.SetParent(glint.transform, false);
    }

    private SpriteRenderer NewSprite(string name, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = EffectSprites.SoftCircle();
        if (body != null)
            sr.sortingLayerID = body.sortingLayerID;
        sr.sortingOrder = order;
        return sr;
    }

    private void LateUpdate()
    {
        bool show = powerManager != null && powerManager.HasStone;
        if (glint.gameObject.activeSelf != show)
            glint.gameObject.SetActive(show);
        if (!show)
            return;

        float t = Time.unscaledTime;
        float top = body != null ? body.bounds.max.y : transform.position.y + 1f;
        glint.transform.position = new Vector3(transform.position.x, top + heightAboveHead + 0.06f * Mathf.Sin(t * 3f), transform.position.z);

        // a escala do Player não pode mudar o tamanho do brilho
        float parentScale = Mathf.Max(0.0001f, transform.lossyScale.x);
        float pulse = 1f + 0.18f * Mathf.Sin(t * 6f);
        glint.transform.localScale = Vector3.one * size * pulse / parentScale;
        glint.color = new Color(color.r, color.g, color.b, 0.65f);

        core.transform.localScale = Vector3.one * 0.4f;
        core.color = new Color(1f, 1f, 0.9f, 1f);
    }
}
