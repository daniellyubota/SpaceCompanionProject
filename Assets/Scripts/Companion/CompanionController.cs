using UnityEngine;

public class CompanionController : MonoBehaviour
{
    public enum BehaviorMode { Engage, Support }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform companionVisual;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;

    [Header("Movement")]
    [SerializeField] private float combatMoveSpeed = 5f;
    [SerializeField] private float idleMoveSpeed = 1.5f;
    [SerializeField] private float followSmoothness = 6f;
    [SerializeField] private float rotationSpeed = 360f;
    [SerializeField] private float acceleration = 12f;

    [Header("Shooting")]
    [SerializeField] private float maxSpreadDegrees = 7f;

    [Header("Ammo")]
    [SerializeField] private int maxAmmo = 10;
    [SerializeField] private float reloadTime = 2.5f;

    [Header("Idle Hover")]
    [SerializeField] private float idleWanderRadius = 1.5f;
    [SerializeField] private float idleDriftSpeed = 0.35f;

    [Header("Combat Positioning")]
    [SerializeField] private float minDistanceFromEnemy = 1.75f;
    [SerializeField] private float playerTargetRange = 18f;

    [Header("Fire Rates Per Action")]
    [SerializeField] private float chaseFireRate = 4f;
    [SerializeField] private float holdFireRate = 2.5f;
    [SerializeField] private float protectFireRate = 2f;
    [SerializeField] private float retreatFireRate = 0.8f;

    [Header("Positioning Parameters")]
    [SerializeField] private float chaseStopDistance = 2.2f;
    [SerializeField] private float holdEnemyOffset = 1f;
    [SerializeField] private float holdSupportRange = 5f;
    [SerializeField] private float protectPlayerOffset = 1.5f;
    [SerializeField] private float retreatSupportRange = 2.5f;

    [Header("Survival")]
    [SerializeField] private float threatRange = 3f;
    [SerializeField] private float bulletDodgeRange = 5f;
    [SerializeField] private float asteroidDodgeRange = 6f;
    [SerializeField] private float survivalStrength = 2.5f;

    [Header("Mode - Engage")]
    [SerializeField] private float engageMinDistance = 0.8f;
    [SerializeField] private float engageThreatRange = 1.2f;
    [SerializeField] private float engageSurvivalMultiplier = 0.35f;

    [Header("Mode - Support")]
    [SerializeField] private float supportMinDistance = 3.2f;
    [SerializeField] private float supportThreatRange = 5f;
    [SerializeField] private float supportSurvivalMultiplier = 2f;

    [Header("Damage")]
    [SerializeField] private float baseDamage = 2f;

    [Header("Player Stat Scaling")]
    [SerializeField] private float statScale = 0.8f;
    [SerializeField] private float speedScale = 0.95f;

    [Header("Behaviour Sprites")]
    [SerializeField] private Sprite engageSprite;
    [SerializeField] private Sprite supportSprite;

    private Rigidbody2D rb;
    private SpriteRenderer visualRenderer;
    private Transform currentTarget;
    private float fireCooldownTimer = 0f;
    private Vector2 currentDesiredPosition;
    private CompanionAction activeAction = CompanionAction.HoldAndFire;
    private Camera mainCamera;

    private CompanionUtilitySystem utilitySystem;
    private PlayerController playerController;
    private PlayerShooter playerShooter;
    private CompanionAgent companionAgent;
    private PlayerBehaviourTracker behaviourTracker;

    private float baseChaseFireRate;
    private float baseHoldFireRate;
    private float baseProtectFireRate;
    private float baseRetreatFireRate;
    private float baseCombatMoveSpeed;
    private float currentDamage;

    private int shotsFired = 0;
    private int hitsLanded = 0;

    private int currentAmmo;
    private float reloadTimer = 0f;
    private bool isReloading = false;

    public BehaviorMode currentBehavior = BehaviorMode.Support;
    public Transform CurrentTarget => currentTarget;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        utilitySystem = GetComponent<CompanionUtilitySystem>();
        companionAgent = GetComponent<CompanionAgent>();
        if (companionVisual != null)
            visualRenderer = companionVisual.GetComponent<SpriteRenderer>();
        baseChaseFireRate = chaseFireRate;
        baseHoldFireRate = holdFireRate;
        baseProtectFireRate = protectFireRate;
        baseRetreatFireRate = retreatFireRate;
        baseCombatMoveSpeed = combatMoveSpeed;
        currentDamage = baseDamage;
        currentAmmo = maxAmmo;
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerController = playerObject.GetComponent<PlayerController>();
                playerShooter = playerObject.GetComponent<PlayerShooter>();
            }
        }
        else
        {
            playerController = player.GetComponent<PlayerController>();
            playerShooter = player.GetComponent<PlayerShooter>();
        }

        currentDesiredPosition = transform.position;
        behaviourTracker = FindFirstObjectByType<PlayerBehaviourTracker>();
        mainCamera = Camera.main;
    }

    private void Update()
    {
        SyncStatsWithPlayer();
        UpdateBehaviorMode();
        FindTarget();

        if (utilitySystem != null)
            activeAction = utilitySystem.Evaluate(currentTarget);

        UpdateDesiredPosition();
        HandleRotation();
        HandleShooting();
        UpdateBehaviorSprite();
    }

    private void SyncStatsWithPlayer()
    {
        if (playerShooter != null)
        {
            float rate = playerShooter.GetFireRate() * statScale;
            chaseFireRate = rate;
            holdFireRate = rate;
            protectFireRate = rate;
            retreatFireRate = rate;
            currentDamage = playerShooter.GetCurrentDamage() * statScale;
        }

        if (playerController != null)
            combatMoveSpeed = playerController.GetMoveSpeed() * speedScale;
    }

    // Reads the player's aggression score and sets Engage or Support mode
    // based on which cooperation strategy is active (Mimic mirrors the player, Complement inverts it)
    private void UpdateBehaviorMode()
    {
        if (companionAgent == null || behaviourTracker == null)
            return;

        float score = behaviourTracker.GetSmoothedAggressionScore();

        bool shouldEngage;
        switch (companionAgent.GetCooperationMode())
        {
            case CooperationMode.Baseline:
                shouldEngage = score >= 0f;
                break;
            case CooperationMode.Mimic:
                shouldEngage = score >= 0f;
                break;
            case CooperationMode.Complement:
                shouldEngage = score < 0f;
                break;
            default:
                shouldEngage = false;
                break;
        }

        currentBehavior = shouldEngage ? BehaviorMode.Engage : BehaviorMode.Support;
    }

    private void FixedUpdate()
    {
        HandleMovement();
    }

    public void SetBehaviorMode(BehaviorMode mode)
    {
        currentBehavior = mode;
    }

    private float GetCurrentFireRate()
    {
        switch (activeAction)
        {
            case CompanionAction.ChaseEnemy:    return chaseFireRate;
            case CompanionAction.HoldAndFire:   return holdFireRate;
            case CompanionAction.ProtectPlayer: return protectFireRate;
            case CompanionAction.Retreat:       return retreatFireRate;
            default:                            return holdFireRate;
        }
    }

    private void FindTarget()
    {
        currentTarget = currentBehavior == BehaviorMode.Engage
            ? FindPlayerAimTarget()
            : FindEnemyNearestToPlayer();
    }

    private Vector2 ClampToScreen(Vector2 worldPos)
    {
        if (mainCamera == null) return worldPos;
        float h = mainCamera.orthographicSize;
        float w = h * mainCamera.aspect;
        Vector2 cam = mainCamera.transform.position;
        return new Vector2(
            Mathf.Clamp(worldPos.x, cam.x - w, cam.x + w),
            Mathf.Clamp(worldPos.y, cam.y - h, cam.y + h)
        );
    }

    private bool IsOnScreen(Vector2 worldPos)
    {
        if (mainCamera == null) return true;
        Vector3 vp = mainCamera.WorldToViewportPoint(worldPos);
        return vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
    }

    // In Engage mode, targets the enemy most aligned with the player's aim direction
    // using a dot product score so the companion assists where the player is already shooting
    private Transform FindPlayerAimTarget()
    {
        if (player == null)
            return FindNearestEnemy(transform.position);

        Vector2 aimDir = playerController != null
            ? playerController.GetAimDirection()
            : Vector2.up;

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        Transform best = null;
        float bestScore = float.MinValue;

        foreach (GameObject e in enemies)
        {
            if (e == null) continue;
            if (!IsOnScreen(e.transform.position)) continue;
            Vector2 toEnemy = (Vector2)e.transform.position - (Vector2)player.position;
            float dist = toEnemy.magnitude;
            if (dist > playerTargetRange) continue;
            float dot = Vector2.Dot(aimDir, toEnemy.normalized);
            float score = dot * 0.8f - dist * 0.02f;
            if (score > bestScore)
            {
                bestScore = score;
                best = e.transform;
            }
        }

        return best ?? FindNearestEnemy(transform.position);
    }

    private Transform FindEnemyNearestToPlayer()
    {
        if (player == null)
            return FindNearestEnemy(transform.position);

        return FindNearestEnemy(player.position);
    }

    private Transform FindNearestEnemy(Vector2 origin)
    {
        float closest = float.MaxValue;
        Transform best = null;

        foreach (GameObject e in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            if (e == null) continue;
            if (!IsOnScreen(e.transform.position)) continue;
            float dist = Vector2.Distance(origin, e.transform.position);
            if (dist < closest)
            {
                closest = dist;
                best = e.transform;
            }
        }

        return best;
    }

    private void UpdateDesiredPosition()
    {
        if (player == null)
        {
            currentDesiredPosition = transform.position;
            return;
        }

        Vector2 basePosition = currentTarget == null
            ? ComputeIdlePosition()
            : ComputeCombatPosition();

        Vector2 avoidance = ComputeSurvivalOffset();
        currentDesiredPosition = ClampToScreen(basePosition + avoidance);
    }

    private Vector2 ComputeIdlePosition()
    {
        float t = Time.time * idleDriftSpeed;
        Vector2 drift = new Vector2(Mathf.Sin(t), Mathf.Cos(t * 0.7f)) * idleWanderRadius;
        return (Vector2)player.position + drift;
    }

    private Vector2 ComputeCombatPosition()
    {
        Vector2 playerPos = player.position;
        Vector2 enemyPos = currentTarget.position;

        switch (activeAction)
        {
            case CompanionAction.ChaseEnemy:
                return ComputeChasePosition(playerPos, enemyPos);
            case CompanionAction.ProtectPlayer:
                return ComputeProtectPosition(playerPos, enemyPos);
            case CompanionAction.Retreat:
                return ComputeRetreatPosition(playerPos, enemyPos);
            default:
                return ComputeHoldAndFirePosition(playerPos, enemyPos);
        }
    }

    private Vector2 ComputeChasePosition(Vector2 playerPos, Vector2 enemyPos)
    {
        Vector2 desiredPos;

        if (currentBehavior == BehaviorMode.Engage)
        {
            Vector2 playerToEnemy = (enemyPos - playerPos).normalized;
            desiredPos = enemyPos + playerToEnemy * chaseStopDistance;
        }
        else
        {
            Vector2 toEnemy = (enemyPos - (Vector2)transform.position).normalized;
            desiredPos = enemyPos - toEnemy * chaseStopDistance;

            Vector2 fromPlayer = desiredPos - playerPos;
            if (fromPlayer.magnitude > holdSupportRange)
                desiredPos = playerPos + fromPlayer.normalized * holdSupportRange;
        }

        return desiredPos;
    }

    private Vector2 ComputeHoldAndFirePosition(Vector2 playerPos, Vector2 enemyPos)
    {
        float modeMinDist = currentBehavior == BehaviorMode.Engage ? engageMinDistance : supportMinDistance;

        Vector2 enemyDir = (enemyPos - playerPos).normalized;
        Vector2 desiredPos = playerPos + enemyDir * holdEnemyOffset;

        Vector2 fromPlayer = desiredPos - playerPos;
        if (fromPlayer.magnitude > holdSupportRange)
            desiredPos = playerPos + fromPlayer.normalized * holdSupportRange;

        float distToEnemy = Vector2.Distance(desiredPos, enemyPos);
        if (distToEnemy < modeMinDist)
        {
            Vector2 awayFromEnemy = (desiredPos - enemyPos).normalized;
            if (awayFromEnemy.sqrMagnitude < 0.001f)
                awayFromEnemy = (playerPos - enemyPos).normalized;

            desiredPos = enemyPos + awayFromEnemy * modeMinDist;

            fromPlayer = desiredPos - playerPos;
            if (fromPlayer.magnitude > holdSupportRange)
                desiredPos = playerPos + fromPlayer.normalized * holdSupportRange;
        }

        return desiredPos;
    }

    private Vector2 ComputeProtectPosition(Vector2 playerPos, Vector2 enemyPos)
    {
        Vector2 toEnemy = (enemyPos - playerPos).normalized;
        return playerPos + toEnemy * protectPlayerOffset;
    }

    private Vector2 ComputeRetreatPosition(Vector2 playerPos, Vector2 enemyPos)
    {
        Vector2 awayFromEnemy = (playerPos - enemyPos).normalized;
        return playerPos + awayFromEnemy * retreatSupportRange;
    }

    // Calculates a push vector to steer the companion away from nearby enemies, incoming bullets, and asteroids
    // The strength depends on the current behavior mode (Support is more cautious than Engage)
    private Vector2 ComputeSurvivalOffset()
    {
        Vector2 avoidance = Vector2.zero;
        Vector2 myPos = transform.position;

        bool isEngage = currentBehavior == BehaviorMode.Engage;
        float modeThreatRange = isEngage ? engageThreatRange : supportThreatRange;
        float modeSurvivalMult = isEngage ? engageSurvivalMultiplier : supportSurvivalMultiplier;

        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            if (enemy == null)
                continue;

            float dist = Vector2.Distance(myPos, enemy.transform.position);
            if (dist < modeThreatRange && dist > 0.01f)
            {
                Vector2 away = (myPos - (Vector2)enemy.transform.position).normalized;
                avoidance += away * (1f - dist / modeThreatRange);
            }
        }

        foreach (Projectile proj in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
        {
            if (proj.Owner != Projectile.ProjectileOwner.Enemy)
                continue;

            float dist = Vector2.Distance(myPos, proj.transform.position);
            if (dist > bulletDodgeRange)
                continue;

            Vector2 bulletDir = proj.transform.up;
            Vector2 toMe = myPos - (Vector2)proj.transform.position;

            if (Vector2.Dot(bulletDir, toMe.normalized) < 0.1f)
                continue;

            Vector2 perp = new Vector2(-bulletDir.y, bulletDir.x);
            if (Vector2.Dot(perp, toMe) < 0f)
                perp = -perp;

            avoidance += perp * (1f - dist / bulletDodgeRange);
        }

        foreach (Asteroid asteroid in FindObjectsByType<Asteroid>(FindObjectsSortMode.None))
        {
            if (asteroid == null)
                continue;

            float dist = Vector2.Distance(myPos, asteroid.transform.position);
            if (dist > asteroidDodgeRange)
                continue;

            Rigidbody2D asteroidRb = asteroid.GetComponent<Rigidbody2D>();
            if (asteroidRb == null)
                continue;

            Vector2 asteroidDir = asteroidRb.linearVelocity.normalized;
            if (asteroidDir.sqrMagnitude < 0.01f)
                continue;

            Vector2 toMe = myPos - (Vector2)asteroid.transform.position;

            if (Vector2.Dot(asteroidDir, toMe.normalized) < 0.1f)
                continue;

            Vector2 perp = new Vector2(-asteroidDir.y, asteroidDir.x);
            if (Vector2.Dot(perp, toMe) < 0f)
                perp = -perp;

            avoidance += perp * (1f - dist / asteroidDodgeRange) * 1.5f;
        }

        return avoidance * survivalStrength * modeSurvivalMult;
    }

    private void HandleMovement()
    {
        Vector2 direction = currentDesiredPosition - rb.position;
        float speed = currentTarget == null ? idleMoveSpeed : combatMoveSpeed;

        Vector2 desiredVelocity = direction * followSmoothness;
        if (desiredVelocity.magnitude > speed)
            desiredVelocity = desiredVelocity.normalized * speed;

        rb.linearVelocity = Vector2.MoveTowards(
            rb.linearVelocity,
            desiredVelocity,
            acceleration * Time.fixedDeltaTime
        );
    }

    private void HandleRotation()
    {
        if (companionVisual == null)
            return;

        Vector2 aimDirection;

        if (currentTarget != null)
            aimDirection = ((Vector2)currentTarget.position - (Vector2)transform.position).normalized;
        else if (rb.linearVelocity.sqrMagnitude > 0.05f)
            aimDirection = rb.linearVelocity.normalized;
        else
            return;

        float targetAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg - 90f;
        float newAngle = Mathf.MoveTowardsAngle(
            companionVisual.eulerAngles.z,
            targetAngle,
            rotationSpeed * Time.deltaTime
        );

        companionVisual.rotation = Quaternion.Euler(0f, 0f, newAngle);
    }

    private void HandleShooting()
    {
        if (isReloading)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                isReloading = false;
                currentAmmo = maxAmmo;
            }
            return;
        }

        if (currentTarget == null || bulletPrefab == null || firePoint == null)
            return;

        if (activeAction == CompanionAction.Retreat)
            return;

        fireCooldownTimer -= Time.deltaTime;

        if (fireCooldownTimer <= 0f)
        {
            float spread = Random.Range(-maxSpreadDegrees, maxSpreadDegrees);
            Quaternion spreadRotation = firePoint.rotation * Quaternion.Euler(0f, 0f, spread);
            GameObject bullet = Instantiate(bulletPrefab, firePoint.position, spreadRotation);

            Projectile projectile = bullet.GetComponent<Projectile>();
            if (projectile != null)
            {
                projectile.SetOwner(Projectile.ProjectileOwner.Companion);
                projectile.SetDamage(currentDamage);
            }

            shotsFired++;
            currentAmmo--;
            fireCooldownTimer = 1f / GetCurrentFireRate();

            if (currentAmmo <= 0)
            {
                isReloading = true;
                reloadTimer = reloadTime;
            }
        }
    }

    public void RegisterHit() => hitsLanded++;
    public int GetShotsFired() => shotsFired;
    public int GetHitsLanded() => hitsLanded;
    public void ResetWaveStats() { shotsFired = 0; hitsLanded = 0; }

    public void ApplyFireRateUpgrade(float bonusMultiplier)
    {
        chaseFireRate = Mathf.Min(chaseFireRate * (1f + bonusMultiplier), 20f);
        holdFireRate = Mathf.Min(holdFireRate * (1f + bonusMultiplier), 20f);
        protectFireRate = Mathf.Min(protectFireRate * (1f + bonusMultiplier), 20f);
        retreatFireRate = Mathf.Min(retreatFireRate * (1f + bonusMultiplier), 20f);
    }

    public void ApplyDamageUpgrade(float flatBonus)
    {
        currentDamage += flatBonus;
    }

    public void ApplySpeedUpgrade(float bonus)
    {
        combatMoveSpeed += bonus;
    }

    public void ResetUpgrades()
    {
        chaseFireRate = baseChaseFireRate;
        holdFireRate = baseHoldFireRate;
        protectFireRate = baseProtectFireRate;
        retreatFireRate = baseRetreatFireRate;
        combatMoveSpeed = baseCombatMoveSpeed;
        currentDamage = baseDamage;
        currentAmmo = maxAmmo;
        isReloading = false;
        reloadTimer = 0f;
    }

    private void UpdateBehaviorSprite()
    {
        if (visualRenderer == null)
            return;

        Sprite target = currentBehavior == BehaviorMode.Engage ? engageSprite : supportSprite;
        if (target != null)
            visualRenderer.sprite = target;
    }

    private void OnDrawGizmosSelected()
    {
        if (player != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(player.position, holdSupportRange);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, idleWanderRadius);
        }

        if (currentTarget != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(currentTarget.position, minDistanceFromEnemy);
        }

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, threatRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(currentDesiredPosition, 0.15f);
    }
}
