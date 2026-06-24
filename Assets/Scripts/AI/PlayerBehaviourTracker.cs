using UnityEngine;

public class PlayerBehaviourTracker : MonoBehaviour
{
    [SerializeField] private float sampleInterval = 0.25f;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float smoothingAlpha = 0.35f;
    [SerializeField] private float nearEnemyThreshold = 3.5f;

    private int shotsFired;
    private int hitsLanded;
    private int dashCount;
    private float elapsedTime;
    private bool waveActive;

    private float averageDistanceToNearestEnemy = 6f;

    private float aggressionScore = 0f;
    private float smoothedAggressionScore = 0f;

    private float approachFactor = 0f;
    private float nearEnemyRatio = 0.5f;
    private float directionChangeFactor = 0f;

    private float sampleTimer;
    private Rigidbody2D playerRb;
    private Vector2 lastVelocityDir = Vector2.zero;

    private void Awake()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                playerRb = p.GetComponent<Rigidbody2D>();
            }
        }
        else
        {
            playerRb = playerTransform.GetComponent<Rigidbody2D>();
        }
    }

    private void Start()
    {
        WaveManager wm = FindFirstObjectByType<WaveManager>();
        if (wm != null)
        {
            wm.onWaveStarted += OnWaveStarted;
            wm.onWaveCompleted += OnWaveCompleted;
        }
    }

    private void OnDestroy()
    {
        WaveManager wm = FindFirstObjectByType<WaveManager>();
        if (wm != null)
        {
            wm.onWaveStarted -= OnWaveStarted;
            wm.onWaveCompleted -= OnWaveCompleted;
        }
    }

    private void OnWaveStarted() { waveActive = true; }
    private void OnWaveCompleted() { waveActive = false; }

    private void Update()
    {
        if (!waveActive)
            return;

        elapsedTime += Time.deltaTime;
        UpdateNearEnemyRatio();

        sampleTimer -= Time.deltaTime;
        if (sampleTimer <= 0f)
        {
            sampleTimer = sampleInterval;
            TakeSample();
        }
    }

    private void UpdateNearEnemyRatio()
    {
        float dist = GetDistanceToNearestEnemy();
        bool isNear = dist >= 0f && dist < nearEnemyThreshold;
        nearEnemyRatio = Mathf.Lerp(nearEnemyRatio, isNear ? 1f : 0f, Time.deltaTime * 2f);
    }

    public void RegisterShot() { shotsFired++; }
    public void RegisterHit() { hitsLanded++; }
    public void RegisterDash() { dashCount++; }

    // Runs on an interval to update all tracked behaviour metrics and recompute the aggression score
    private void TakeSample()
    {
        Vector2 velocity = playerRb != null ? playerRb.linearVelocity : Vector2.zero;

        float dist = GetDistanceToNearestEnemy();
        if (dist >= 0f)
            averageDistanceToNearestEnemy = Mathf.Lerp(averageDistanceToNearestEnemy, dist, smoothingAlpha);

        UpdateApproachFactor(velocity);
        UpdateDirectionChangeFactor(velocity);

        aggressionScore = ComputeAggressionScore();
        smoothedAggressionScore = Mathf.Lerp(smoothedAggressionScore, aggressionScore, smoothingAlpha);
    }

    // Checks whether the player is moving toward, strafing around, or retreating from the nearest enemy
    private void UpdateApproachFactor(Vector2 velocity)
    {
        Vector2 toEnemy = GetDirectionToNearestEnemy();

        if (velocity.sqrMagnitude < 0.05f)
        {
            approachFactor = Mathf.Lerp(approachFactor, 0f, smoothingAlpha * 0.3f);
            return;
        }

        if (toEnemy.sqrMagnitude < 0.01f)
            return;

        Vector2 velDir = velocity.normalized;

        float towardDot = Vector2.Dot(velDir, toEnemy);
        Vector2 perp = new Vector2(-toEnemy.y, toEnemy.x);
        float circling = Mathf.Abs(Vector2.Dot(velDir, perp));

        float target;
        if (towardDot > 0.3f)
            target = towardDot;
        else if (towardDot < -0.3f)
            target = towardDot;
        else
            target = circling * 0.6f;

        approachFactor = Mathf.Lerp(approachFactor, target, smoothingAlpha);
    }

    private void UpdateDirectionChangeFactor(Vector2 velocity)
    {
        if (velocity.sqrMagnitude < 0.1f) return;

        Vector2 currentDir = velocity.normalized;
        if (lastVelocityDir.sqrMagnitude > 0.1f)
        {
            float change = 1f - Mathf.Clamp01(Vector2.Dot(currentDir, lastVelocityDir));
            directionChangeFactor = Mathf.Lerp(directionChangeFactor, change, smoothingAlpha);
        }
        lastVelocityDir = currentDir;
    }

    // Combines multiple behaviour signals (proximity, shooting rate, movement direction, dashes)
    // into a single aggression score between -1 (defensive) and +1 (aggressive)
    private float ComputeAggressionScore()
    {
        float proximity = Mathf.Clamp((12f - averageDistanceToNearestEnemy) / 8f, -1f, 1f);

        float shotRate = elapsedTime > 0.5f ? (float)shotsFired / elapsedTime : 0f;
        float shooting = Mathf.Clamp((shotRate - 1.5f) / 2f, -1f, 1f);

        float approach = approachFactor;

        float dashRate = elapsedTime > 0.5f ? (float)dashCount / elapsedTime : 0f;
        float dashing = Mathf.Clamp01(dashRate / 0.4f);

        float nearScore = Mathf.Clamp((nearEnemyRatio - 0.3f) / 0.7f, -1f, 1f);

        return proximity * 0.20f
             + shooting * 0.30f
             + approach * 0.40f
             + dashing * 0.05f
             + nearScore * 0.05f;
    }

    private float GetDistanceToNearestEnemy()
    {
        if (playerTransform == null) return -1f;
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        if (enemies.Length == 0) return -1f;
        float nearest = float.MaxValue;
        foreach (GameObject e in enemies)
        {
            float d = Vector2.Distance(playerTransform.position, e.transform.position);
            if (d < nearest) nearest = d;
        }
        return nearest;
    }

    private Vector2 GetDirectionToNearestEnemy()
    {
        if (playerTransform == null) return Vector2.zero;
        float nearest = float.MaxValue;
        Vector2 dir = Vector2.zero;
        foreach (GameObject e in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            if (e == null) continue;
            Vector2 toEnemy = (Vector2)e.transform.position - (Vector2)playerTransform.position;
            float d = toEnemy.magnitude;
            if (d < nearest) { nearest = d; dir = toEnemy.normalized; }
        }
        return dir;
    }

    public float GetAggressionScore() => aggressionScore;
    public float GetSmoothedAggressionScore() => smoothedAggressionScore;
    public bool IsAggressive() => smoothedAggressionScore >= 0.15f;
    public bool IsDefensive() => smoothedAggressionScore <= -0.15f;

    public int GetShotsFired() => shotsFired;
    public int GetHitsLanded() => hitsLanded;
    public int GetDashCount() => dashCount;
    public float GetAverageDistanceToNearestEnemy() => averageDistanceToNearestEnemy;
    public float GetApproachFactor() => approachFactor;
    public float GetNearEnemyRatio() => nearEnemyRatio;
    public float GetDirectionChangeFactor() => directionChangeFactor;

    public void ResetStats()
    {
        shotsFired = 0;
        hitsLanded = 0;
        dashCount = 0;
        elapsedTime = 0f;
    }

    public void FullReset()
    {
        shotsFired = 0;
        hitsLanded = 0;
        dashCount = 0;
        elapsedTime = 0f;
        waveActive = false;

        averageDistanceToNearestEnemy = 6f;
        aggressionScore = 0f;
        smoothedAggressionScore = 0f;
        approachFactor = 0f;
        nearEnemyRatio = 0.5f;
        directionChangeFactor = 0f;
        lastVelocityDir = Vector2.zero;
    }
}
