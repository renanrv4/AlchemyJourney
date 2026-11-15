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

    [Header("Health Bar")]
    [SerializeField] private bool showHealthBar = true;
    [SerializeField] private float barWidth = 1f;
    [SerializeField] private float barHeight = 0.12f;
    [SerializeField] private float barOffset = 0.1f;

    protected float currentHealth;
    private float maxHealth;
    protected Transform player;

    private bool isDead;
    private Rigidbody2D rb;

    private static Material hitFlashMaterial;
    private SpriteRenderer bodyRenderer;
    private SpriteRenderer flashRenderer;
    private float hitFlashTimer;
    private Transform healthBar;
    private SpriteRenderer healthBarFill;
    private Collider2D bodyCollider;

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
        maxHealth = currentHealth;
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
        UpdateHealthBar();
        DamageNumber.Spawn(transform.position + Vector3.up * 0.6f, amount, currentHealth <= 0f);
        Sound.Play(currentHealth <= 0f ? "slime_die" : "slime_hit");

        if (currentHealth <= 0f)
            Die();
    }

    protected virtual void LateUpdate()
    {
        FollowHealthBar();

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
        Color tint = Color.Lerp(hitFlashColor, Color.white, Mathf.Clamp01((t - 0.55f) / 0.45f));
        flashRenderer.color = new Color(
            tint.r,
            tint.g,
            tint.b,
            hitFlashColor.a * alpha * bodyRenderer.color.a
        );
    }

    private static Sprite barSprite;

    private static Sprite GetBarSprite()
    {
        if (barSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            barSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        }

        return barSprite;
    }

    private SpriteRenderer CreateBarPart(string partName, Color color, int order)
    {
        GameObject go = new GameObject(partName);
        go.transform.SetParent(healthBar, false);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetBarSprite();
        sr.color = color;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = order;

        return sr;
    }

    private void UpdateHealthBar()
    {
        if (!showHealthBar)
            return;

        if (healthBar == null)
        {
            healthBar = new GameObject("HealthBar").transform;

            SpriteRenderer back = CreateBarPart("Back", new Color(0f, 0f, 0f, 0.7f), 900);
            back.transform.localPosition = new Vector3(-barWidth * 0.5f - 0.03f, 0f, 0f);
            back.transform.localScale = new Vector3(barWidth + 0.06f, barHeight + 0.06f, 1f);

            healthBarFill = CreateBarPart("Fill", new Color(0.85f, 0.15f, 0.15f, 1f), 901);
            healthBarFill.transform.localPosition = new Vector3(-barWidth * 0.5f, 0f, 0f);
        }

        float ratio = Mathf.Clamp01(currentHealth / Mathf.Max(0.01f, maxHealth));
        healthBarFill.transform.localScale = new Vector3(barWidth * ratio, barHeight, 1f);
        FollowHealthBar();
    }

    private void FollowHealthBar()
    {
        if (healthBar == null)
            return;

        if (bodyCollider == null)
            bodyCollider = GetComponentInChildren<Collider2D>();

        float top = bodyCollider != null ? bodyCollider.bounds.max.y : transform.position.y;
        healthBar.position = new Vector3(transform.position.x, top + barOffset, transform.position.z);
    }

    private void OnDestroy()
    {
        if (healthBar != null)
            Destroy(healthBar.gameObject);
    }

    private void StartHitFlash()
    {
        if (hitFlashDuration <= 0f || !EnsureFlashRenderer())
            return;

        hitFlashTimer = hitFlashDuration;
        flashRenderer.enabled = true;
        flashRenderer.sprite = bodyRenderer.sprite;
        flashRenderer.color = Color.white;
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
