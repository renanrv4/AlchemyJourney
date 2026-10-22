using System.Collections.Generic;
using UnityEngine;

/*
Atenção: a seleção aleatória atual dá a mesma chance para 
cada prefab. Uma evolução interessante seria aumentar a 
probabilidade de inimigos fortes com o tempo, em vez 
de apenas aumentar a vida de todos.
*/

public class EnemySpawner : MonoBehaviour {
    [Header("Enemy Prefabs")]
    [SerializeField] private GameObject[] enemyPrefabs;

    [Header("Spawn Settings")]
    [SerializeField] private float initialSpawnInterval = 5f;
    [SerializeField] private float minimumSpawnInterval = 0.75f;
    [SerializeField] private int initialMaxEnemies = 10;
    [SerializeField] private int additionalEnemiesPerMinute = 3;
    [SerializeField] private int absoluteMaxEnemies = 60;

    [Header("Spawn Area")]
    [SerializeField] private Vector2 areaMin = new Vector2(-8f, -4f);
    [SerializeField] private Vector2 areaMax = new Vector2(8f, 4f);

    private readonly List<GameObject> activeEnemies =
        new List<GameObject>();

    private float spawnTimer;

    private void Update() {
        if (GameManager.Instance == null)
            return;

        spawnTimer += Time.deltaTime;

        float elapsedMinutes =
            GameManager.Instance.SurvivalTime / 60f;

        float spawnInterval = Mathf.Max(
            minimumSpawnInterval,
            initialSpawnInterval / (1f + elapsedMinutes * 0.2f)
        );

        int maxEnemies = Mathf.Min(
            initialMaxEnemies +
            Mathf.FloorToInt(
                elapsedMinutes * additionalEnemiesPerMinute
            ),
            absoluteMaxEnemies
        );

        if (spawnTimer >= spawnInterval) {
            spawnTimer = 0f;
            TrySpawnEnemy(maxEnemies);
        }
    }

    private void TrySpawnEnemy(int maxEnemies) {
        activeEnemies.RemoveAll(enemy => enemy == null);

        if (activeEnemies.Count >= maxEnemies)
            return;

        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
            return;

        int index = Random.Range(0, enemyPrefabs.Length);

        Vector2 position = new Vector2(
            Random.Range(areaMin.x, areaMax.x),
            Random.Range(areaMin.y, areaMax.y)
        );

        GameObject enemy = Instantiate(
            enemyPrefabs[index],
            position,
            Quaternion.identity
        );

        activeEnemies.Add(enemy);
    }
}
