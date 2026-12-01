using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Spawner por tempo de sobrevivência. Três camadas:
//  1. Fluxo contínuo: inimigos nascem fora da tela, cada vez mais rápido.
//     Cada tipo tem um "peso" que cresce com o tempo, então os fortes ficam mais comuns aos poucos.
//  2. Hordas: de tempos em tempos um grupo grande do MESMO tipo entra por um lado da tela.
//  3. Miniboss: aparece em momentos fixos; enquanto vive o fluxo diminui e não há hordas.
// Inimigos que ficaram muito para trás reaparecem na borda para onde o jogador está indo.
public class EnemySpawner : MonoBehaviour
{
    [Serializable]
    public class SpawnEntry
    {
        public string label = "Inimigo";
        public GameObject prefab;
        [Tooltip("Segundos de jogo até este inimigo começar a aparecer.")]
        public float unlockTime = 0f;
        [Tooltip("Peso quando é liberado. Peso maior = aparece mais.")]
        public float startWeight = 1f;
        [Tooltip("Quanto o peso cresce por minuto depois de liberado (negativo = vai sumindo).")]
        public float weightPerMinute = 0f;
        public float minWeight = 0.2f;
        public float maxWeight = 5f;
        [Tooltip("Pode vir em hordas?")]
        public bool allowInHordes = true;

        public float WeightAt(float time)
        {
            if (prefab == null || time < unlockTime)
                return 0f;

            float minutesSinceUnlock = (time - unlockTime) / 60f;
            return Mathf.Clamp(startWeight + weightPerMinute * minutesSinceUnlock, minWeight, maxWeight);
        }
    }

    [Header("Tipos de inimigo")]
    [SerializeField] private SpawnEntry[] enemies;

    [Header("Fluxo contínuo")]
    [SerializeField] private float startDelay = 2f;
    [SerializeField] private float startSpawnsPerMinute = 20f;
    [SerializeField] private float spawnsPerMinuteGrowth = 12f;   // +X por minuto de jogo
    [SerializeField] private float maxSpawnsPerMinute = 120f;
    [SerializeField] private int initialMaxEnemies = 10;
    [SerializeField] private int additionalEnemiesPerMinute = 6;
    [SerializeField] private int absoluteMaxEnemies = 70;

    [Header("Hordas")]
    [SerializeField] private float firstHordeTime = 40f;
    [SerializeField] private float hordeInterval = 45f;
    [SerializeField] private int hordeBaseSize = 6;
    [SerializeField] private float hordeGrowthPerMinute = 2f;
    [SerializeField] private int hordeMaxSize = 25;

    [Header("Miniboss")]
    [SerializeField] private GameObject miniBossPrefab;
    [SerializeField] private float firstMiniBossTime = 180f;
    [SerializeField] private float miniBossInterval = 240f;
    [Tooltip("Multiplica o fluxo contínuo enquanto o miniboss está vivo.")]
    [SerializeField, Range(0f, 1f)] private float streamDuringBoss = 0.4f;

    [Header("Onde nascem")]
    [Tooltip("Distância além da borda da câmera.")]
    [SerializeField] private float edgeMargin = 1.5f;
    [Tooltip("Espaço livre necessário para nascer (não nasce dentro de paredes).")]
    [SerializeField] private float spawnClearance = 0.6f;
    [SerializeField] private LayerMask obstacleLayers = 1; // Default
    [Tooltip("Inimigos mais longe que isso do jogador voltam para a borda da tela.")]
    [SerializeField] private float recycleDistance = 22f;

    private Transform player;
    private PlayerHealth playerHealth;
    private Camera cam;

    private float spawnTimer;
    private float nextHordeTime;
    private float nextBossTime;
    private float recycleTimer;
    private Enemy currentBoss;

    private float SurvivalTime => GameManager.Instance != null ? GameManager.Instance.SurvivalTime : 0f;

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
            playerHealth = playerObject.GetComponent<PlayerHealth>();
        }

        cam = Camera.main;
        nextHordeTime = firstHordeTime;
        nextBossTime = firstMiniBossTime;
    }

    private void Update()
    {
        if (GameManager.Instance == null || player == null)
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        float time = SurvivalTime;

        if (time < startDelay)
            return;

        float minutes = time / 60f;
        bool bossAlive = currentBoss != null;

        UpdateStream(minutes, bossAlive);

        if (!bossAlive && time >= nextHordeTime)
        {
            nextHordeTime = time + hordeInterval;
            StartCoroutine(SpawnHorde(minutes));
        }

        if (miniBossPrefab != null && !bossAlive && time >= nextBossTime)
        {
            nextBossTime = time + miniBossInterval;
            SpawnMiniBoss();
            // não emenda uma horda logo depois do boss
            nextHordeTime = Mathf.Max(nextHordeTime, time + hordeInterval);
        }

        recycleTimer -= Time.deltaTime;
        if (recycleTimer <= 0f)
        {
            recycleTimer = 1f;
            RecycleFarEnemies();
        }
    }

    // ---------- fluxo contínuo ----------

    private void UpdateStream(float minutes, bool bossAlive)
    {
        float perMinute = Mathf.Min(maxSpawnsPerMinute, startSpawnsPerMinute + spawnsPerMinuteGrowth * minutes);

        if (bossAlive)
            perMinute *= streamDuringBoss;

        if (perMinute <= 0f)
            return;

        spawnTimer += Time.deltaTime;
        float interval = 60f / perMinute;

        if (spawnTimer < interval)
            return;

        spawnTimer = 0f;

        int maxEnemies = Mathf.Min(
            initialMaxEnemies + Mathf.FloorToInt(minutes * additionalEnemiesPerMinute),
            absoluteMaxEnemies);

        if (Enemy.Active.Count >= maxEnemies)
            return;

        SpawnEntry entry = PickEntry(false);
        if (entry != null && TryGetEdgePoint(RandomSide(), Random.value, out Vector2 position))
            Instantiate(entry.prefab, position, Quaternion.identity);
    }

    // ---------- hordas ----------

    private IEnumerator SpawnHorde(float minutes)
    {
        SpawnEntry entry = PickEntry(true);
        if (entry == null)
            yield break;

        int size = Mathf.Min(hordeMaxSize, hordeBaseSize + Mathf.FloorToInt(hordeGrowthPerMinute * minutes));
        size = Mathf.Min(size, absoluteMaxEnemies - Enemy.Active.Count);

        // todos pelo mesmo lado, espalhados num trecho da borda
        int side = RandomSide();
        float center = Random.Range(0.25f, 0.75f);

        for (int i = 0; i < size; i++)
        {
            float along = Mathf.Clamp01(center + Random.Range(-0.25f, 0.25f));

            if (TryGetEdgePoint(side, along, out Vector2 position))
                Instantiate(entry.prefab, position, Quaternion.identity);

            yield return new WaitForSeconds(0.06f);
        }
    }

    // ---------- miniboss ----------

    private void SpawnMiniBoss()
    {
        if (!TryGetEdgePoint(RandomSide(), Random.Range(0.3f, 0.7f), out Vector2 position, 1.5f))
            return;

        GameObject go = Instantiate(miniBossPrefab, position, Quaternion.identity);
        currentBoss = go.GetComponent<Enemy>();
        Sound.Play("teleport");
        Debug.Log("Miniboss apareceu!");
    }

    // ---------- escolha do tipo ----------

    private SpawnEntry PickEntry(bool forHorde)
    {
        if (enemies == null || enemies.Length == 0)
            return null;

        float time = SurvivalTime;
        float total = 0f;

        foreach (SpawnEntry e in enemies)
            if (e != null && (!forHorde || e.allowInHordes))
                total += e.WeightAt(time);

        if (total <= 0f)
            return null;

        float roll = Random.value * total;

        foreach (SpawnEntry e in enemies)
        {
            if (e == null || (forHorde && !e.allowInHordes))
                continue;

            roll -= e.WeightAt(time);
            if (roll <= 0f)
                return e;
        }

        return null;
    }

    // ---------- posição na borda da tela ----------

    // 0 = cima, 1 = baixo, 2 = esquerda, 3 = direita (lados maiores saem mais)
    private int RandomSide()
    {
        GetView(out _, out Vector2 half);
        float horizontal = half.x;
        float vertical = half.y;
        float roll = Random.value * (horizontal + vertical) * 2f;

        if (roll < horizontal) return 0;
        if (roll < horizontal * 2f) return 1;
        if (roll < horizontal * 2f + vertical) return 2;
        return 3;
    }

    private void GetView(out Vector2 center, out Vector2 half)
    {
        if (cam != null && cam.orthographic)
        {
            center = cam.transform.position;
            half = new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);
        }
        else
        {
            center = player != null ? (Vector2)player.position : Vector2.zero;
            half = new Vector2(9f, 5f);
        }

        half += Vector2.one * edgeMargin;
    }

    private Vector2 EdgePoint(int side, float along)
    {
        GetView(out Vector2 center, out Vector2 half);

        switch (side)
        {
            case 0: return center + new Vector2(Mathf.Lerp(-half.x, half.x, along), half.y);
            case 1: return center + new Vector2(Mathf.Lerp(-half.x, half.x, along), -half.y);
            case 2: return center + new Vector2(-half.x, Mathf.Lerp(-half.y, half.y, along));
            default: return center + new Vector2(half.x, Mathf.Lerp(-half.y, half.y, along));
        }
    }

    // tenta o ponto pedido; se cair numa parede, procura outro ponto livre no mesmo lado
    private bool TryGetEdgePoint(int side, float along, out Vector2 position, float clearance = -1f)
    {
        if (clearance < 0f)
            clearance = spawnClearance;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            float a = attempt == 0 ? along : Random.value;
            position = EdgePoint(side, a);

            if (!IsBlocked(position, clearance))
                return true;
        }

        position = default;
        return false;
    }

    private readonly Collider2D[] overlapBuffer = new Collider2D[4];

    // só paredes/obstáculos sólidos bloqueiam (reagentes no chão são triggers e não contam)
    private bool IsBlocked(Vector2 position, float clearance)
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(obstacleLayers);
        filter.useTriggers = false;
        return Physics2D.OverlapCircle(position, clearance, filter, overlapBuffer) > 0;
    }

    // ---------- reaproveitar quem ficou para trás ----------

    private void RecycleFarEnemies()
    {
        Vector2 playerPos = player.position;
        float maxSqr = recycleDistance * recycleDistance;

        foreach (Enemy enemy in Enemy.Active.ToArray())
        {
            if (enemy == null || enemy.IsBoss)
                continue;

            Vector2 offset = playerPos - (Vector2)enemy.transform.position;
            if (offset.sqrMagnitude < maxSqr)
                continue;

            // o jogador se afastou do inimigo: ele volta pelo lado para onde o jogador está indo
            int side = Mathf.Abs(offset.x) > Mathf.Abs(offset.y)
                ? (offset.x > 0f ? 3 : 2)
                : (offset.y > 0f ? 0 : 1);

            if (TryGetEdgePoint(side, Random.value, out Vector2 position))
                enemy.Relocate(position);
        }
    }
}
