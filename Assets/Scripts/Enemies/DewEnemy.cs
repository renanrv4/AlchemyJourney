using UnityEngine;

// Slime de Orvalho: água que não aceita ser dividida... e por isso se multiplica.
// Ao morrer, se parte em gotas menores e mais rápidas (que não se dividem de novo).
// O miniboss também usa este prefab para invocar gotas (MakeDroplet).
public class DewEnemy : Enemy
{
    [Header("Divisão")]
    [Tooltip("Arraste aqui o PRÓPRIO prefab DewEnemy.")]
    [SerializeField] private GameObject dropletPrefab;
    [SerializeField] private int dropletCount = 2;
    [SerializeField, Range(0.1f, 1f)] private float dropletHealthRatio = 0.35f;
    [SerializeField] private float dropletSpeedMultiplier = 1.5f;
    [SerializeField] private float dropletScale = 0.65f;

    private bool isDroplet;

    // vira uma gota pequena: menos vida, mais rápida, não se divide
    public void MakeDroplet()
    {
        if (isDroplet)
            return;

        isDroplet = true;
        dropsReagents = false;
        xpReward = 1;
        baseHealth *= dropletHealthRatio;
        moveSpeed *= dropletSpeedMultiplier;
        contactDamage = Mathf.Max(1, Mathf.RoundToInt(contactDamage * 0.5f));
        transform.localScale *= dropletScale;
    }

    protected override void Die()
    {
        if (!isDroplet && !IsDead && dropletPrefab != null)
            Split();

        base.Die();
    }

    private void Split()
    {
        for (int i = 0; i < dropletCount; i++)
        {
            float angle = (360f / dropletCount) * i + Random.Range(-20f, 20f);
            Vector2 offset = Quaternion.Euler(0f, 0f, angle) * Vector2.right * 0.5f;

            GameObject go = Instantiate(dropletPrefab, (Vector2)transform.position + offset, Quaternion.identity);
            DewEnemy droplet = go.GetComponent<DewEnemy>();

            if (droplet != null)
                droplet.MakeDroplet();
        }
    }
}
