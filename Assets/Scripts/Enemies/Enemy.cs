using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    [Header("Base Stats")]
    [SerializeField] protected float baseHealth = 100f;
    [SerializeField] protected float moveSpeed = 2f;
    [SerializeField] protected int contactDamage = 10;
    [Tooltip("Peso do inimigo. Leve = o jogador consegue empurrar os inimigos em vez de travar neles.")]
    [SerializeField] private float bodyMass = 1f;

    [Header("Reagent Drops")]
    [SerializeField] private ReagentDrop[] reagentDrops;
    [SerializeField] private GameObject reagentPickupPrefab;

    [Header("Hit Flash")]
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.12f, 0.1f, 1f);
    [SerializeField] private float hitFlashDuration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float hitFlashStrength = 0.75f;

    protected float currentHealth;
    protected Transform player;

    private bool isDead;
    private Rigidbody2D rb;

    private static Material hitFlashMaterial;
    private SpriteRenderer bodyRenderer;
    private SpriteRenderer flashRenderer;
    private float hitFlashTimer;

    protected virtual void Start()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");
        rb = GetComponent<Rigidbody2D>();
        rb.mass = bodyMass;

        if (playerObject != null)
            player = playerObject.transform;
        
        float healthMultiplier = GameManager.Instance != null
        ? GameManager.Instance.GetHealthMultiplier()
        : 1f;

        currentHealth = baseHealth * healthMultiplier;
        Debug.Log($"{gameObject.name} initialized with {currentHealth} health.");
    }

    protected virtual void FixedUpdate()
    {
        if (player == null || isDead)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        MoveTowardsPlayer();
    }

    protected virtual void MoveTowardsPlayer()
    {
        Vector2 direction =
            ((Vector2)player.position - rb.position).normalized;

        // velocidade fisica: o motor resolve a colisao com o jogador e com outros inimigos
        rb.linearVelocity = direction * moveSpeed;
    }

    public virtual void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth -= amount;
        StartHitFlash();
        Sound.Play(currentHealth <= 0f ? "slime_die" : "slime_hit");

        if (currentHealth <= 0f)
            Die();
    }

    protected virtual void LateUpdate()
    {
        if (flashRenderer == null || !flashRenderer.enabled)
            return;

        hitFlashTimer -= Time.deltaTime;

        if (hitFlashTimer <= 0f)
        {
            flashRenderer.enabled = false;
            return;
        }

        float t = hitFlashTimer / Mathf.Max(0.01f, hitFlashDuration);
        float alpha = t > 0.5f ? 1f : t * 2f;

        flashRenderer.sprite = bodyRenderer.sprite;
        flashRenderer.flipX = bodyRenderer.flipX;
        flashRenderer.flipY = bodyRenderer.flipY;
        flashRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
        flashRenderer.sortingOrder = bodyRenderer.sortingOrder + 1;
        flashRenderer.color = new Color(
            hitFlashColor.r,
            hitFlashColor.g,
            hitFlashColor.b,
            hitFlashColor.a * alpha * bodyRenderer.color.a
        );
    }

    private void StartHitFlash()
    {
        if (hitFlashDuration <= 0f || !EnsureFlashRenderer())
            return;

        hitFlashTimer = hitFlashDuration;
        flashRenderer.enabled = true;
        flashRenderer.sprite = bodyRenderer.sprite;
        flashRenderer.color = hitFlashColor;
        flashRenderer.sharedMaterial.SetFloat("_Mix", hitFlashStrength);
    }

    private bool EnsureFlashRenderer()
    {
        if (flashRenderer != null)
            return true;

        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<SpriteRenderer>();

        if (bodyRenderer == null)
            return false;

        if (hitFlashMaterial == null)
        {
            Shader shader = Shader.Find("AlchemyJourney/HitFlash");

            if (shader == null)
                return false;

            hitFlashMaterial = new Material(shader);
        }

        GameObject flash = new GameObject("HitFlash");
        flash.transform.SetParent(bodyRenderer.transform, false);

        flashRenderer = flash.AddComponent<SpriteRenderer>();
        flashRenderer.sharedMaterial = hitFlashMaterial;
        flashRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
        flashRenderer.sortingOrder = bodyRenderer.sortingOrder + 1;
        flashRenderer.enabled = false;

        return true;
    }

    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;
        DropReagents();

        Destroy(gameObject);
    }

    private void DropReagents()
    {
        if (reagentPickupPrefab == null || reagentDrops == null)
            return;

        foreach (ReagentDrop drop in reagentDrops)
        {
            if (Random.value > drop.dropChance)
                continue;

            int quantity = Random.Range(
                drop.minQuantity,
                drop.maxQuantity + 1
            );

            if (quantity <= 0)
                continue;

            GameObject pickup = Instantiate(
                reagentPickupPrefab,
                transform.position,
                Quaternion.identity
            );

            ReagentPickup reagent =
                pickup.GetComponent<ReagentPickup>();

            if (reagent != null)
                reagent.Initialize(drop.reagentType, quantity);
        }
    }
}
