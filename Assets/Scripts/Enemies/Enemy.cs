using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    [Header("Base Stats")]
    [SerializeField] protected float baseHealth = 100f;
    [SerializeField] protected float moveSpeed = 2f;
    [SerializeField] protected int contactDamage = 10;
    [Tooltip("Peso do inimigo. Leve = o jogador consegue empurrar os inimigos em vez de travar neles.")]
    [SerializeField] private float bodyMass = 1f;
    [Tooltip("Tempo mínimo entre dois danos de contato deste inimigo no jogador.")]
    [SerializeField] private float contactCooldown = 0.6f;
    [Tooltip("Quanto recua depois de machucar o jogador (dá espaço para respirar).")]
    [SerializeField] private float contactRecoil = 7f;

    [Header("Experiência")]
    [Tooltip("XP que o jogador ganha ao derrotar este inimigo.")]
    [SerializeField] protected int xpReward = 3;

    [Header("Reagent Drops")]
    [SerializeField] private ReagentDrop[] reagentDrops;
    [SerializeField] private GameObject reagentPickupPrefab;

    [Header("Elixir (cura)")]
    [Tooltip("Chance de soltar um Elixir que cura o jogador. DESLIGADO: a chamada de DropElixir em Die está comentada.")]
    [SerializeField, Range(0f, 1f)] private float elixirChance = 0.07f;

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

    // todos os inimigos vivos (o spawner usa para contar e reposicionar)
    public static readonly List<Enemy> Active = new List<Enemy>();
    public event Action<Enemy> Died;
    // qualquer inimigo derrotado (o PlayerLevel usa para dar XP)
    public static event Action<Enemy> Killed;
    public int XpReward => xpReward;

    // < 1 = recebe menos dano (armadura)
    protected float damageTakenMultiplier = 1f;
    // false = morre sem soltar reagentes (gotas, invocações)
    protected bool dropsReagents = true;
    protected Rigidbody2D Body => rb;
    public bool IsDead => isDead;
    protected float HealthRatio => maxHealth > 0f ? currentHealth / maxHealth : 1f;
    public virtual bool IsBoss => false;

    private bool isDead;
    private Rigidbody2D rb;
    private float nextContactTime;
    private float knockbackTimer;

    // lentidão (nuvem do Frasco...): multiplica a velocidade enquanto o tempo não acaba
    private float slowFactor = 1f;
    private float slowTimer;
    public bool IsSlowed => slowTimer > 0f;

    private static Material hitFlashMaterial;
    private SpriteRenderer bodyRenderer;
    private SpriteRenderer flashRenderer;
    private float hitFlashTimer;
    private Transform healthBar;
    private SpriteRenderer healthBarFill;
    private Collider2D bodyCollider;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    protected virtual void OnEnable()
    {
        Active.Add(this);
    }

    protected virtual void OnDisable()
    {
        Active.Remove(this);
    }

    protected virtual void Start()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");
        rb.mass = bodyMass;

        if (playerObject != null)
            player = playerObject.transform;
        
        float healthMultiplier = GameManager.Instance != null
        ? GameManager.Instance.GetHealthMultiplier()
        : 1f;

        currentHealth = baseHealth * healthMultiplier;
        maxHealth = currentHealth;

        if (IsBoss)
            UpdateHealthBar();
    }

    protected SpriteRenderer BodyRenderer
    {
        get
        {
            if (bodyRenderer == null)
                bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            return bodyRenderer;
        }
    }

    // chamado pelo spawner quando o inimigo ficou longe demais do jogador
    public void Relocate(Vector2 position)
    {
        rb.position = position;
        transform.position = position;
        rb.linearVelocity = Vector2.zero;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isDead || contactDamage <= 0 || Time.time < nextContactTime)
            return;

        PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;

        if (playerHealth.TakeDamage(ScaleDamage(contactDamage)))
        {
            nextContactTime = Time.time + contactCooldown;
            Knockback((Vector2)transform.position - (Vector2)playerHealth.transform.position, contactRecoil, 0.25f);
        }
    }

    // dano em área que atinge o jogador (explosões, erupções do miniboss...)
    protected bool DamagePlayerInRadius(Vector2 center, float radius, float amount)
    {
        if (player == null)
            return false;

        if (((Vector2)player.position - center).sqrMagnitude > radius * radius)
            return false;

        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
        return playerHealth != null && playerHealth.TakeDamage(ScaleDamage(amount));
    }

    // o dano no jogador cresce com o tempo, acompanhando a vida que ele ganha por nível
    private static float ScaleDamage(float amount)
    {
        float multiplier = GameManager.Instance != null ? GameManager.Instance.GetDamageMultiplier() : 1f;
        return Mathf.Round(amount * multiplier);
    }

    // dano em área nos outros inimigos (alquimia instável não escolhe lado)
    protected void DamageEnemiesInRadius(Vector2 center, float radius, float amount)
    {
        // copia: TakeDamage pode matar e tirar inimigos da lista
        foreach (Enemy other in Active.ToArray())
        {
            if (other == null || other == this || other.isDead)
                continue;

            if (((Vector2)other.transform.position - center).sqrMagnitude <= radius * radius)
                other.TakeDamage(amount);
        }
    }

    protected virtual void FixedUpdate()
    {
        if (player == null || isDead)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        // empurrado: não anda por conta própria até o empurrão acabar
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            rb.linearVelocity *= 0.85f;
            return;
        }

        MoveTowardsPlayer();

        // depois que cada tipo de inimigo escolheu a velocidade (perseguir, investida...), a lentidão reduz
        if (slowTimer > 0f)
        {
            slowTimer -= Time.fixedDeltaTime;
            rb.linearVelocity *= slowFactor;
            if (slowTimer <= 0f)
                slowFactor = 1f;
        }
    }

    // deixa o inimigo mais lento por 'duration' segundos (factor 0.5 = metade da velocidade).
    // Várias lentidões ao mesmo tempo: vale a mais forte.
    public void ApplySlow(float factor, float duration)
    {
        if (isDead || duration <= 0f)
            return;

        factor = Mathf.Clamp01(factor);
        slowFactor = slowTimer > 0f ? Mathf.Min(slowFactor, factor) : factor;
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    // empurra o inimigo (golpe de espada, recuo depois de acertar o jogador). Chefes não são empurrados.
    public void Knockback(Vector2 direction, float force, float duration = 0.15f)
    {
        if (isDead || IsBoss || force <= 0f || direction.sqrMagnitude < 0.0001f)
            return;

        rb.linearVelocity = direction.normalized * force;
        knockbackTimer = Mathf.Max(knockbackTimer, duration);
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

        amount *= damageTakenMultiplier;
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
        // nenhum inimigo solta Elixir (curava demais). Para voltar, descomente a linha abaixo.
        // DropElixir();
        Died?.Invoke(this);
        Killed?.Invoke(this);

        Destroy(gameObject);
    }

    private void DropElixir()
    {
        if (!dropsReagents)
            return;

        // chefes não soltam Elixir: os 2 frascos curavam demais. Para voltar, troque pela linha comentada.
        // int count = IsBoss ? 2 : (Random.value < elixirChance ? 1 : 0);
        int count = IsBoss ? 0 : (Random.value < elixirChance ? 1 : 0);

        for (int i = 0; i < count; i++)
            ElixirPickup.Spawn(transform.position);
    }

    private void DropReagents()
    {
        if (!dropsReagents || reagentPickupPrefab == null || reagentDrops == null)
            return;

        foreach (ReagentDrop drop in reagentDrops)
        {
            bool dropped = Random.value <= drop.dropChance;

            // drop raro com garantia: depois de uma falha, o próximo sai com certeza
            if (drop.guaranteeAfterMiss)
            {
                dropped = dropped || DropPity.IsOwed(drop.reagentType);
                DropPity.Record(drop.reagentType, dropped);
            }

            if (!dropped)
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
