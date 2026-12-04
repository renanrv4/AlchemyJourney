using UnityEngine;

// Uma gota de mercúrio: voa para frente e curva na direção do inimigo vivo mais próximo.
// Some ao acertar alguém ou depois de 'lifetime' segundos.
public class MercuryDroplet : MonoBehaviour
{
    [SerializeField] private float speed = 11f;
    [Tooltip("Quanto a gota consegue curvar (graus por segundo). Maior = persegue melhor.")]
    [SerializeField] private float turnRate = 360f;
    [Tooltip("Distância em que a gota 'enxerga' um inimigo para perseguir.")]
    [SerializeField] private float homingRange = 5f;
    [SerializeField] private float hitRadius = 0.3f;
    [SerializeField] private float lifetime = 1.6f;
    [SerializeField] private LayerMask enemyLayers; // a mesma layer Enemy usada no AreaBlast
    [SerializeField] private float projectileSize = 7f;

    private Vector2 direction = Vector2.right;
    private float damage;
    private Enemy target;
    private float age;

    private void Awake()
    {
        transform.localScale = Vector3.one * projectileSize;
    }

    public void Launch(Vector2 startDirection, float damage)
    {
        direction = startDirection.sqrMagnitude > 0.0001f ? startDirection.normalized : Vector2.right;
        this.damage = damage;

        if (enemyLayers.value == 0)
            Debug.LogWarning("MercuryDroplet: 'Enemy Layers' está vazio, a gota não vai acertar ninguém.");
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // escolhe (ou troca) o alvo se o atual morreu
        if (target == null || target.IsDead)
            target = FindTarget();

        // curva aos poucos na direção do alvo, no máximo turnRate graus por segundo
        if (target != null)
        {
            Vector2 toTarget = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            direction = Vector3.RotateTowards(direction, toTarget, turnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
        }

        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Collider2D hit = Physics2D.OverlapCircle(transform.position, hitRadius, enemyLayers);
        Enemy enemy = hit != null ? hit.GetComponentInParent<Enemy>() : null;

        if (enemy != null && !enemy.IsDead)
        {
            enemy.TakeDamage(damage);
            Destroy(gameObject);
        }
    }

    private Enemy FindTarget()
    {
        Enemy best = null;
        float bestSqr = homingRange * homingRange;
        Vector2 origin = transform.position;

        foreach (Enemy enemy in Enemy.Active)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            float sqr = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = enemy;
            }
        }

        return best;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, homingRange);
    }
}