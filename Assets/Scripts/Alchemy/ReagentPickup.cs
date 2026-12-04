using UnityEngine;

// reagente que o jogador pode coletar
public class ReagentPickup : MonoBehaviour {
    [SerializeField] private ReagentType reagentType;
    [SerializeField] private int quantity = 1;

    [Header("Pickup Settings")]
    [Tooltip("Dentro deste raio o item é puxado até o jogador (ímã).")]
    [SerializeField] private float magnetRadius = 1.75f;
    [Tooltip("Distância em que o item é de fato coletado.")]
    [SerializeField] private float pickupRadius = 0.5f;
    [SerializeField] private float magnetStartSpeed = 4f;
    [SerializeField] private float magnetAcceleration = 25f;

    private bool attracted;
    private float magnetSpeed;

    [Header("Ouro")]
    [SerializeField] private Color goldColor = new Color(1f, 0.82f, 0.25f, 1f);

    [Header("Visual por reagente")]
    [Tooltip("Um sprite por reagente, nesta ordem: Enxofre, Mercúrio, Sal, Orvalho, Ouro. " +
             "Com sprite, o item usa a mesma arte do símbolo do HUD (e o Animator do prefab é desligado). Vazio = fica o visual do prefab.")]
    [SerializeField] private Sprite[] typeSprites = new Sprite[5];
    [Tooltip("Altura do balanço no chão, em unidades.")]
    [SerializeField] private float bobHeight = 0.06f;
    [Tooltip("Balanços por segundo.")]
    [SerializeField] private float bobSpeed = 0.8f;
    [Tooltip("Ao cair, o item vai para um ponto aleatório até esta distância do inimigo (vários drops não ficam empilhados).")]
    [SerializeField] private float spawnScatter = 0.45f;

    private Transform playerTransform;
    private SpriteRenderer spriteRenderer;
    private Vector3 baseScale;
    private bool bobbing;
    private float bobPhase;
    private float lastBob;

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
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // arte do reagente (a mesma do símbolo no HUD); o Animator do prefab trocaria o sprite de volta
        int index = (int)type;
        Sprite sprite = typeSprites != null && index < typeSprites.Length ? typeSprites[index] : null;
        if (sprite != null && spriteRenderer != null)
        {
            spriteRenderer.sprite = sprite;
            Animator animator = GetComponentInChildren<Animator>();
            if (animator != null)
                animator.enabled = false;

            bobbing = true;
            bobPhase = Random.Range(0f, Mathf.PI * 2f); // cada item balança num ritmo diferente
        }

        // espalha um pouco: o chefão solta vários de uma vez no mesmo ponto
        transform.position += (Vector3)(Random.insideUnitCircle * spawnScatter);

        if (type == ReagentType.Gold)
        {
            baseScale = transform.localScale * 1.4f;
            transform.localScale = baseScale;

            // o ouro é o mais raro: sempre desenhado por cima dos outros drops
            if (spriteRenderer != null)
                spriteRenderer.sortingOrder += 1;
        }
    }

    private void LateUpdate() {
        // sobe e desce de leve no chão (aplica só a diferença, para não brigar com o ímã)
        if (bobbing && !attracted)
        {
            float bob = Mathf.Sin(Time.time * bobSpeed * Mathf.PI * 2f + bobPhase) * bobHeight;
            transform.position += Vector3.up * (bob - lastBob);
            lastBob = bob;
        }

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