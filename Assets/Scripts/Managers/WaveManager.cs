using UnityEngine;

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance;

    [Header("Enemy Prefabs")]
    [SerializeField] private GameObject basicDronePrefab;
    [SerializeField] private GameObject shooterEnemyPrefab;
    [SerializeField] private GameObject tankEnemyPrefab;

    [Header("Wave Settings")]
    [SerializeField] private int baseEnemyCount = 8;
    [SerializeField] private int enemiesAddedPerWave = 3;
    [SerializeField] private float startingSpawnCooldown = 1.5f;
    [SerializeField] private float spawnCooldownReductionPerWave = 0.08f;
    [SerializeField] private float minimumSpawnCooldown = 0.3f;
    [SerializeField] private float timeBetweenWaves = 5f;
    [SerializeField] private int maxActiveEnemies = 18;
    [SerializeField] private float killThresholdToAdvance = 0.55f;

    [Header("Arena")]
    [SerializeField] private float arenaWidth = 30f;
    [SerializeField] private float arenaHeight = 20f;
    [SerializeField] private float spawnBorderOffset = 5f;

    public System.Action onWaveStarted;
    public System.Action onWaveCompleted;

    private int currentWave = 0;
    private int enemiesLeftToSpawn = 0;
    private int totalEnemiesForWave = 0;
    private int activeEnemyCount = 0;
    private int enemiesKilledThisWave = 0;
    private float spawnTimer = 0f;
    private float waveTimer = 0f;
    private bool isWaiting = false;
    private bool waveEndTriggered = false;

    private WaveComposition currentComposition;

    private PlayerBehaviourTracker behaviourTracker;

    private enum WaveType { Mixed, DroneOnly, ShooterOnly, TankOnly, DroneAndShooter, DroneAndTank }

    private struct WaveComposition
    {
        public float droneWeight;
        public float shooterWeight;
        public float tankWeight;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        behaviourTracker = FindFirstObjectByType<PlayerBehaviourTracker>();
    }

    private void Update()
    {
        if (!isWaiting && enemiesLeftToSpawn > 0)
        {
            spawnTimer -= Time.deltaTime;

            if (spawnTimer <= 0f && activeEnemyCount < maxActiveEnemies)
            {
                SpawnEnemy();
                enemiesLeftToSpawn--;
                activeEnemyCount++;
                spawnTimer = GetCurrentSpawnCooldown();
            }
        }

        if (isWaiting)
        {
            waveTimer -= Time.deltaTime;

            if (waveTimer <= 0f)
            {
                isWaiting = false;
                StartNextWave();
            }
        }
    }

    private void StartNextWave()
    {
        currentWave++;
        waveEndTriggered = false;
        enemiesKilledThisWave = 0;
        totalEnemiesForWave = baseEnemyCount + (currentWave - 1) * enemiesAddedPerWave;
        enemiesLeftToSpawn = totalEnemiesForWave;
        spawnTimer = 0f;

        currentComposition = PickWaveComposition(currentWave);

        if (behaviourTracker != null)
            behaviourTracker.ResetStats();

        if (onWaveStarted != null)
            onWaveStarted.Invoke();
    }

    private WaveComposition PickWaveComposition(int wave)
    {
        bool shooterUnlocked = wave >= 3 && shooterEnemyPrefab != null;
        bool tankUnlocked = wave >= 5 && tankEnemyPrefab != null;

        WaveType type = ChooseWaveType(wave, shooterUnlocked, tankUnlocked);

        switch (type)
        {
            case WaveType.DroneOnly:
                return new WaveComposition { droneWeight = 1f };

            case WaveType.ShooterOnly:
                return new WaveComposition { shooterWeight = 1f };

            case WaveType.TankOnly:
                return new WaveComposition { tankWeight = 1f };

            case WaveType.DroneAndShooter:
                return new WaveComposition { droneWeight = 0.6f, shooterWeight = 0.4f };

            case WaveType.DroneAndTank:
                return new WaveComposition { droneWeight = 0.65f, tankWeight = 0.35f };

            case WaveType.Mixed:
            default:
                if (tankUnlocked)
                    return new WaveComposition { droneWeight = 0.5f, shooterWeight = 0.3f, tankWeight = 0.2f };
                else if (shooterUnlocked)
                    return new WaveComposition { droneWeight = 0.6f, shooterWeight = 0.4f };
                else
                    return new WaveComposition { droneWeight = 1f };
        }
    }

    private WaveType ChooseWaveType(int wave, bool shooterUnlocked, bool tankUnlocked)
    {
        int pattern = (wave - 1) % 5;

        switch (pattern)
        {
            case 0:
                return WaveType.Mixed;
            case 1:
                return WaveType.DroneOnly;
            case 2:
                return shooterUnlocked ? WaveType.DroneAndShooter : WaveType.DroneOnly;
            case 3:
                return tankUnlocked ? WaveType.DroneAndTank : (shooterUnlocked ? WaveType.ShooterOnly : WaveType.Mixed);
            case 4:
                if (tankUnlocked) return Random.value < 0.5f ? WaveType.TankOnly : WaveType.Mixed;
                if (shooterUnlocked) return WaveType.ShooterOnly;
                return WaveType.DroneOnly;
            default:
                return WaveType.Mixed;
        }
    }

    public void OnEnemyDied()
    {
        activeEnemyCount = Mathf.Max(0, activeEnemyCount - 1);
        enemiesKilledThisWave++;

        if (!waveEndTriggered && enemiesKilledThisWave >= totalEnemiesForWave * killThresholdToAdvance)
        {
            waveEndTriggered = true;
            isWaiting = true;
            waveTimer = timeBetweenWaves;

            if (onWaveCompleted != null)
                onWaveCompleted.Invoke();
        }
    }

    private void SpawnEnemy()
    {
        GameObject prefab = ChooseEnemyPrefab();

        if (prefab == null)
            return;

        Vector2 spawnPos = GetRandomEdgePosition();
        GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);

        Health health = enemy.GetComponent<Health>();
        if (health != null)
            health.ScaleForWave(currentWave);

        EnemyBasicChase drone = enemy.GetComponent<EnemyBasicChase>();
        if (drone != null) drone.ScaleForWave(currentWave);

        EnemyShooter shooter = enemy.GetComponent<EnemyShooter>();
        if (shooter != null) shooter.ScaleForWave(currentWave);

        EnemyTank tank = enemy.GetComponent<EnemyTank>();
        if (tank != null) tank.ScaleForWave(currentWave);
    }

    private GameObject ChooseEnemyPrefab()
    {
        float total = currentComposition.droneWeight + currentComposition.shooterWeight + currentComposition.tankWeight;
        if (total <= 0f) return basicDronePrefab;

        float roll = Random.Range(0f, total);

        if (roll < currentComposition.droneWeight)
            return basicDronePrefab;

        roll -= currentComposition.droneWeight;

        if (roll < currentComposition.shooterWeight && shooterEnemyPrefab != null)
            return shooterEnemyPrefab;

        if (tankEnemyPrefab != null)
            return tankEnemyPrefab;

        return basicDronePrefab;
    }

    // Picks a random spawn point along the edges of the arena plus border offset,
    // using perimeter sampling so all sides are weighted fairly by length
    private Vector2 GetRandomEdgePosition()
    {
        float spawnW = arenaWidth + spawnBorderOffset * 2f;
        float spawnH = arenaHeight + spawnBorderOffset * 2f;
        float halfW = spawnW / 2f;
        float halfH = spawnH / 2f;

        float perimeter = 2f * (spawnW + spawnH);
        float t = Random.Range(0f, perimeter);

        Vector2 pos;

        if (t < spawnW)
            pos = new Vector2(-halfW + t, halfH);
        else if (t < spawnW + spawnH)
            pos = new Vector2(halfW, halfH - (t - spawnW));
        else if (t < 2f * spawnW + spawnH)
            pos = new Vector2(halfW - (t - spawnW - spawnH), -halfH);
        else
            pos = new Vector2(-halfW, -halfH + (t - 2f * spawnW - spawnH));

        return (Vector2)transform.position + pos;
    }

    private float GetCurrentSpawnCooldown()
    {
        float cooldown = startingSpawnCooldown - (currentWave - 1) * spawnCooldownReductionPerWave;
        return Mathf.Max(cooldown, minimumSpawnCooldown);
    }

    public void FullReset()
    {
        CancelInvoke();

        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            if (enemy != null)
                Destroy(enemy);
        }

        foreach (XPPellet pellet in FindObjectsByType<XPPellet>(FindObjectsSortMode.None))
        {
            if (pellet != null)
                Destroy(pellet.gameObject);
        }

        currentWave = 0;
        enemiesLeftToSpawn = 0;
        totalEnemiesForWave = 0;
        activeEnemyCount = 0;
        enemiesKilledThisWave = 0;
        spawnTimer = 0f;
        waveTimer = 0f;
        isWaiting = false;
        waveEndTriggered = false;

        StartNextWave();
    }

    public int GetCurrentWave() => currentWave;
    public Vector2 GetArenaSize() => new Vector2(arenaWidth, arenaHeight);
    public Vector2 GetArenaCenter() => transform.position;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 center = transform.position;
        float halfW = arenaWidth / 2f;
        float halfH = arenaHeight / 2f;

        Vector3 topLeft = center + new Vector3(-halfW, halfH, 0f);
        Vector3 topRight = center + new Vector3(halfW, halfH, 0f);
        Vector3 bottomRight = center + new Vector3(halfW, -halfH, 0f);
        Vector3 bottomLeft = center + new Vector3(-halfW, -halfH, 0f);

        Gizmos.DrawLine(topLeft, topRight);
        Gizmos.DrawLine(topRight, bottomRight);
        Gizmos.DrawLine(bottomRight, bottomLeft);
        Gizmos.DrawLine(bottomLeft, topLeft);
    }
}
