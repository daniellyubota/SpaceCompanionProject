using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int maxEnemies = 5;

    private float spawnTimer = 0f;

    private void Update()
    {
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f && GetCurrentEnemyCount() < maxEnemies)
        {
            SpawnEnemy();
            spawnTimer = spawnInterval;
        }
    }

    private void SpawnEnemy()
    {
        if (enemyPrefab == null)
            return;

        Instantiate(enemyPrefab, transform.position, Quaternion.identity);
    }

    private int GetCurrentEnemyCount()
    {
        return FindObjectsByType<EnemyBasicChase>(FindObjectsSortMode.None).Length;
    }
}