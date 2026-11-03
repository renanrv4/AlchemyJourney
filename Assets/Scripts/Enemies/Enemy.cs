using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    [Header("Base Stats")]
    [SerializeField] protected float baseHealth = 100f;
    [SerializeField] protected float moveSpeed = 2f;
    [SerializeField] protected int contactDamage = 10;

    [SerializeField] protected float contactDamageInterval = 1f;

    [Header("Reagent Drops")]
    [SerializeField] private ReagentDrop[] reagentDrops;
    [SerializeField] private GameObject reagentPickupPrefab;

    protected float currentHealth;
    protected Transform player;

    private bool isDead;
    private Rigidbody2D rb;
    private float nextContactDamageTime; 

    protected virtual void Start()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");
        rb = GetComponent<Rigidbody2D>();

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
            return;

        MoveTowardsPlayer();
    }

    protected virtual void MoveTowardsPlayer()
    {
        Vector2 direction =
            ((Vector2)player.position - rb.position).normalized;

        rb.MovePosition(
            rb.position + direction * moveSpeed * Time.fixedDeltaTime
        );
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    protected virtual void TryDamagePlayer(Collider2D other)
    {
        if (isDead || Time.time < nextContactDamageTime)
            return;

        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth == null)
            return;

        playerHealth.TakeDamage(contactDamage);
        nextContactDamageTime = Time.time + contactDamageInterval;
    }

    public virtual void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth -= amount;

        if (currentHealth <= 0f)
            Die();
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