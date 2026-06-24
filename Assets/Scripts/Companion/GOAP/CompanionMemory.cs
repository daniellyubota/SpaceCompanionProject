using ReGoap.Unity;
using UnityEngine;

public class CompanionMemory : ReGoapMemory<string, object>
{
    [SerializeField] private float detectionRange = 8f;
    [SerializeField] private float playerEngagementRange = 14f;
    [SerializeField] private float dangerHealthThreshold = 0.3f;

    private Health playerHealth;
    private Transform playerTransform;
    private PlayerController playerController;

    protected override void Start()
    {
        base.Start();
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerHealth = playerObj.GetComponent<Health>();
            playerTransform = playerObj.transform;
            playerController = playerObj.GetComponent<PlayerController>();
        }
    }

    private void Update()
    {
        if (state == null) return;
        state.Set("enemyVisible", CheckEnemyVisible());
        state.Set("playerInDanger", CheckPlayerInDanger());
    }

    // Returns true if an enemy is within the companion's own detection range,
    // or within range of the player and roughly in the player's aim direction
    private bool CheckEnemyVisible()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue;

            if (Vector2.Distance(transform.position, enemy.transform.position) <= detectionRange)
                return true;

            if (playerTransform != null && playerController != null)
            {
                float distToPlayer = Vector2.Distance(playerTransform.position, enemy.transform.position);
                if (distToPlayer <= playerEngagementRange)
                {
                    Vector2 aimDir = playerController.GetAimDirection();
                    Vector2 toEnemy = ((Vector2)enemy.transform.position - (Vector2)playerTransform.position).normalized;
                    if (Vector2.Dot(aimDir, toEnemy) > 0.5f)
                        return true;
                }
            }
        }
        return false;
    }

    private bool CheckPlayerInDanger()
    {
        if (playerHealth == null)
            return false;
        return (playerHealth.CurrentHealth / playerHealth.MaxHealth) < dangerHealthThreshold;
    }

    public bool EnemyVisible()
    {
        if (state == null) return false;
        object v = state.Get("enemyVisible");
        return v != null && (bool)v;
    }

    public bool PlayerInDanger()
    {
        if (state == null) return false;
        object v = state.Get("playerInDanger");
        return v != null && (bool)v;
    }
}
