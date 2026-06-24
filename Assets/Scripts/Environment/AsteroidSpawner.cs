using UnityEngine;

public class AsteroidSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject asteroidPrefab;

    [Header("Spawn Timing")]
    [SerializeField] private float initialInterval = 8f;
    [SerializeField] private float minimumInterval = 3f;
    [SerializeField] private float intervalReductionPerMinute = 0.5f;

    [Header("Arena")]
    [SerializeField] private float arenaWidth = 30f;
    [SerializeField] private float arenaHeight = 20f;

    [Header("Launch Spread")]
    [SerializeField] private float maxAngleSpread = 35f;

    [Header("Size")]
    [SerializeField] private float minScale = 1f;
    [SerializeField] private float maxScale = 2f;

    private float spawnTimer;
    private float sessionTime;

    private void Start()
    {
        spawnTimer = initialInterval;
    }

    private void Update()
    {
        sessionTime += Time.deltaTime;
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnAsteroid();
            spawnTimer = GetCurrentInterval();
        }
    }

    private float GetCurrentInterval()
    {
        float minutes = sessionTime / 60f;
        float reduction = minutes * intervalReductionPerMinute;
        return Mathf.Max(minimumInterval, initialInterval - reduction);
    }

    private void SpawnAsteroid()
    {
        if (asteroidPrefab == null)
            return;

        Vector2 center = transform.position;
        Vector2 spawnPos = GetRandomEdgePosition(center);

        Vector2 toCenter = (center - spawnPos).normalized;
        float spread = Random.Range(-maxAngleSpread, maxAngleSpread);
        Vector2 launchDir = Quaternion.Euler(0f, 0f, spread) * toCenter;

        float scale = Random.Range(minScale, maxScale);
        GameObject obj = Instantiate(asteroidPrefab, spawnPos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        obj.transform.localScale = Vector3.one * scale;

        Asteroid asteroid = obj.GetComponent<Asteroid>();
        if (asteroid != null)
            asteroid.Launch(launchDir, (Vector2)transform.position, new Vector2(arenaWidth * 0.5f, arenaHeight * 0.5f));
    }

    // Picks a random point along the arena perimeter by sampling a uniform value
    // across the total perimeter length and mapping it to one of the four edges
    private Vector2 GetRandomEdgePosition(Vector2 center)
    {
        float halfW = arenaWidth * 0.5f;
        float halfH = arenaHeight * 0.5f;

        float perimeter = 2f * (arenaWidth + arenaHeight);
        float t = Random.Range(0f, perimeter);

        Vector2 pos;

        if (t < arenaWidth)
            pos = new Vector2(-halfW + t, halfH);
        else if (t < arenaWidth + arenaHeight)
            pos = new Vector2(halfW, halfH - (t - arenaWidth));
        else if (t < 2f * arenaWidth + arenaHeight)
            pos = new Vector2(halfW - (t - arenaWidth - arenaHeight), -halfH);
        else
            pos = new Vector2(-halfW, -halfH + (t - 2f * arenaWidth - arenaHeight));

        return center + pos;
    }

    public void FullReset()
    {
        foreach (Asteroid asteroid in FindObjectsByType<Asteroid>(FindObjectsSortMode.None))
        {
            if (asteroid != null)
                Destroy(asteroid.gameObject);
        }

        sessionTime = 0f;
        spawnTimer = initialInterval;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.grey;
        Vector3 c = transform.position;
        float hw = arenaWidth * 0.5f;
        float hh = arenaHeight * 0.5f;

        Gizmos.DrawLine(c + new Vector3(-hw, hh), c + new Vector3(hw, hh));
        Gizmos.DrawLine(c + new Vector3(hw, hh), c + new Vector3(hw, -hh));
        Gizmos.DrawLine(c + new Vector3(hw, -hh), c + new Vector3(-hw, -hh));
        Gizmos.DrawLine(c + new Vector3(-hw, -hh), c + new Vector3(-hw, hh));
    }
}
