using UnityEngine;

public enum CompanionAction { ChaseEnemy, HoldAndFire, ProtectPlayer, Retreat }

public class CompanionUtilitySystem : MonoBehaviour
{
    [Header("Engage Mode Base Weights")]
    [SerializeField] private float engageChaseWeight = 0.7f;
    [SerializeField] private float engageHoldWeight = 0.5f;
    [SerializeField] private float engageProtectWeight = 0.2f;
    [SerializeField] private float engageRetreatWeight = 0.1f;

    [Header("Support Mode Base Weights")]
    [SerializeField] private float supportChaseWeight = 0.1f;
    [SerializeField] private float supportHoldWeight = 0.8f;
    [SerializeField] private float supportProtectWeight = 0.7f;
    [SerializeField] private float supportRetreatWeight = 0.4f;

    [Header("Scoring Parameters")]
    [SerializeField] private float detectionRange = 8f;
    [SerializeField] private float preferredFiringDistance = 4f;
    [SerializeField] private float playerProtectRadius = 3.5f;
    [SerializeField] private float retreatHealthThreshold = 0.35f;
    [SerializeField] private float overwhelmEnemyCount = 3f;

    private CompanionController companionController;
    private Health companionHealth;
    private Health playerHealth;
    private Transform player;

    public CompanionAction ActiveAction { get; private set; } = CompanionAction.HoldAndFire;

    private void Awake()
    {
        companionController = GetComponent<CompanionController>();
        companionHealth = GetComponent<Health>();
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
        }
    }

    // Scores all four actions based on current situation and mode weights,
    // returns the highest scoring one and stores it in ActiveAction for external tracking
    public CompanionAction Evaluate(Transform currentTarget)
    {
        bool engageMode = companionController.currentBehavior == CompanionController.BehaviorMode.Engage;

        float chaseBase = engageMode ? engageChaseWeight : supportChaseWeight;
        float holdBase = engageMode ? engageHoldWeight : supportHoldWeight;
        float protectBase = engageMode ? engageProtectWeight : supportProtectWeight;
        float retreatBase = engageMode ? engageRetreatWeight : supportRetreatWeight;

        float distToEnemy = currentTarget != null ? Vector2.Distance(transform.position, currentTarget.position) : float.MaxValue;
        float distToPlayer = player != null ? Vector2.Distance(transform.position, player.position) : 0f;
        float companionHP = companionHealth != null ? Mathf.Clamp01(companionHealth.CurrentHealth / companionHealth.MaxHealth) : 1f;
        float playerHP = playerHealth != null ? Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth) : 1f;

        int nearbyEnemies = CountEnemiesNearPoint(transform.position, 4f);
        int enemiesNearPlayer = player != null ? CountEnemiesNearPoint(player.position, playerProtectRadius) : 0;

        float chaseScore = ScoreChase(chaseBase, distToEnemy, companionHP, currentTarget);
        float holdScore = ScoreHold(holdBase, distToEnemy, distToPlayer, currentTarget);
        float protectScore = ScoreProtect(protectBase, playerHP, enemiesNearPlayer);
        float retreatScore = ScoreRetreat(retreatBase, companionHP, nearbyEnemies);

        float best = Mathf.Max(chaseScore, holdScore, protectScore, retreatScore);

        if (best <= 0f)
        {
            ActiveAction = CompanionAction.HoldAndFire;
            return ActiveAction;
        }

        if (Mathf.Approximately(best, retreatScore))
            ActiveAction = CompanionAction.Retreat;
        else if (Mathf.Approximately(best, protectScore))
            ActiveAction = CompanionAction.ProtectPlayer;
        else if (Mathf.Approximately(best, chaseScore))
            ActiveAction = CompanionAction.ChaseEnemy;
        else
            ActiveAction = CompanionAction.HoldAndFire;

        return ActiveAction;
    }

    private float ScoreChase(float baseWeight, float distToEnemy, float healthRatio, Transform target)
    {
        if (target == null)
            return 0f;

        float proximityScore = Mathf.Clamp01(distToEnemy / detectionRange);
        return baseWeight * proximityScore * healthRatio;
    }

    private float ScoreHold(float baseWeight, float distToEnemy, float distToPlayer, Transform target)
    {
        if (target == null)
            return baseWeight * 0.5f;

        float firingRangeFactor = 1f - Mathf.Clamp01(Mathf.Abs(distToEnemy - preferredFiringDistance) / preferredFiringDistance);
        float playerProximityFactor = Mathf.Clamp01(1f - distToPlayer / 10f);
        return baseWeight * (firingRangeFactor * 0.6f + playerProximityFactor * 0.4f);
    }

    private float ScoreProtect(float baseWeight, float playerHealthRatio, int enemiesNearPlayer)
    {
        float dangerFactor = 1f - playerHealthRatio;
        float threatFactor = Mathf.Clamp01(enemiesNearPlayer / overwhelmEnemyCount);
        return baseWeight * Mathf.Max(dangerFactor, threatFactor);
    }

    private float ScoreRetreat(float baseWeight, float healthRatio, int nearbyEnemies)
    {
        float healthDanger = Mathf.Clamp01((retreatHealthThreshold - healthRatio) / Mathf.Max(retreatHealthThreshold, 0.01f));
        float overwhelmed = Mathf.Clamp01((nearbyEnemies - 1f) / overwhelmEnemyCount);
        return baseWeight * Mathf.Max(healthDanger, overwhelmed);
    }

    private int CountEnemiesNearPoint(Vector2 point, float radius)
    {
        int count = 0;
        foreach (GameObject e in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            if (e != null && Vector2.Distance(point, e.transform.position) <= radius)
                count++;
        }
        return count;
    }
}
