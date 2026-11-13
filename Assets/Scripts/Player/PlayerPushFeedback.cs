using UnityEngine;

// Feedback visual quando inimigos encostam/empurram o jogador:
// o sprite ganha um tom avermelhado leve e fixo enquanto está sendo empurrado (sem balançar).
// É adicionado sozinho pelo PlayerMovement, não precisa colocar na cena.
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerPushFeedback : MonoBehaviour
{
    [Header("Aparência")]
    [SerializeField] private Color pushTint = new Color(1f, 0.6f, 0.55f, 1f);
    [SerializeField, Range(0f, 1f)] private float tintStrength = 0.6f;

    [Header("Tempo")]
    [SerializeField] private float contactGrace = 0.12f;   // tempo sem colisão até considerar que parou de empurrar
    [SerializeField] private float blendSpeed = 10f;

    private SpriteRenderer spriteRenderer;
    private float lastContactTime = -10f;
    private float amount;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.collider.GetComponentInParent<Enemy>() != null)
            lastContactTime = Time.time;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        OnCollisionStay2D(collision);
    }

    private void OnDisable()
    {
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
    }

    private void LateUpdate()
    {
        bool pushed = Time.time - lastContactTime < contactGrace;
        amount = Mathf.MoveTowards(amount, pushed ? 1f : 0f, Time.unscaledDeltaTime * blendSpeed);

        spriteRenderer.color = Color.Lerp(Color.white, pushTint, amount * tintStrength);
    }
}
