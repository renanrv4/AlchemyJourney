using UnityEngine;

// reagente que o jogador pode coletar
public class ReagentPickup : MonoBehaviour {
    [SerializeField] private ReagentType reagentType;
    [SerializeField] private int quantity = 1;

    [Header("Pickup Settings")]
    [Tooltip("Dentro deste raio o item é puxado até o jogador (ímã).")]
    [SerializeField] private float magnetRadius = 3f;
    [Tooltip("Distância em que o item é de fato coletado.")]
    [SerializeField] private float pickupRadius = 0.5f;
    [SerializeField] private float magnetStartSpeed = 4f;
    [SerializeField] private float magnetAcceleration = 25f;

    private bool attracted;
    private float magnetSpeed;

    [Header("Ouro")]
    [SerializeField] private Color goldColor = new Color(1f, 0.82f, 0.25f, 1f);

    private Transform playerTransform;
    private SpriteRenderer spriteRenderer;
    private Vector3 baseScale;

    private void Start() {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) {
            playerTransform = playerObject.transform;
        } else {
            Debug.LogWarning("Player object not found in the scene.");
        }
        playerTransform = playerObject.transform;
    }

    public void Initialize(ReagentType type, int amount) {
        reagentType = type;
        quantity = amount;

        if (type == ReagentType.Gold)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            baseScale = transform.localScale * 1.4f;
            transform.localScale = baseScale;
        }
    }

    private void LateUpdate() {
        if (reagentType != ReagentType.Gold || spriteRenderer == null)
            return;

        // ouro pulsa e brilha para chamar atenção
        float pulse = Mathf.Sin(Time.time * 5f) * 0.5f + 0.5f;
        spriteRenderer.color = Color.Lerp(goldColor, Color.white, pulse * 0.6f);
        transform.localScale = baseScale * (1f + 0.12f * pulse);
    }

    private void Update() {
        if (playerTransform == null)
            return;

        Vector2 toPlayer = (Vector2)playerTransform.position - (Vector2)transform.position;
        float distance = toPlayer.magnitude;

        // entrou no raio do ímã: voa até o jogador cada vez mais rápido (e não para mais)
        if (!attracted && distance <= magnetRadius)
        {
            attracted = true;
            magnetSpeed = magnetStartSpeed;
        }

        if (attracted && distance > pickupRadius)
        {
            magnetSpeed += magnetAcceleration * Time.deltaTime;
            float step = Mathf.Min(distance, magnetSpeed * Time.deltaTime);
            transform.position += (Vector3)(toPlayer / distance * step);
            distance -= step;
        }

        if (distance > pickupRadius)
            return;

        ReagentInventory inventory = playerTransform.GetComponentInChildren<ReagentInventory>();

        if (inventory == null)
            inventory = playerTransform.GetComponentInParent<ReagentInventory>();

        if (inventory == null)
            return;

        inventory.AddReagent(reagentType, quantity);
        Sound.Play(reagentType == ReagentType.Gold ? "upgrade" : "pickup");
        Destroy(gameObject);
    }
}