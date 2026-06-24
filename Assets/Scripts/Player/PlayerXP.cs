using UnityEngine;

public class PlayerXP : MonoBehaviour
{
    [Header("XP Curve")]
    [SerializeField] private int baseXPToLevel = 50;
    [SerializeField] private float xpScalingPerLevel = 1.4f;

    [Header("Per-Level Upgrades")]
    [SerializeField] private float fireRateBonusPerLevel = 0.1f;
    [SerializeField] private float damageBonusPerLevel = 0.25f;
    [SerializeField] private float dashCooldownReductionPerLevel = 0.05f;

    [Header("HP Upgrade")]
    [SerializeField] private float hpBonusPerMilestone = 1f;
    [SerializeField] private int hpMilestoneEveryNLevels = 3;

    [Header("Ammo Upgrade")]
    [SerializeField] private int ammoBonusPerMilestone = 1;
    [SerializeField] private int ammoMilestoneEveryNLevels = 2;

    public System.Action<int, int> onXPChanged;
    public System.Action<int> onLevelUp;

    private int currentXP = 0;
    private int currentLevel = 1;
    private int xpToNextLevel;

    private PlayerController playerController;
    private PlayerShooter playerShooter;
    private Health playerHealth;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerShooter    = GetComponent<PlayerShooter>();
        playerHealth     = GetComponent<Health>();
    }

    private void Start()
    {
        xpToNextLevel = baseXPToLevel;
    }

    public void AddXP(int amount)
    {
        currentXP += amount;

        if (onXPChanged != null)
            onXPChanged.Invoke(currentXP, xpToNextLevel);

        while (currentXP >= xpToNextLevel)
        {
            currentXP -= xpToNextLevel;
            LevelUp();
        }
    }

    // Increments the level, recalculates XP threshold, and applies upgrades across player systems
    private void LevelUp()
    {
        currentLevel++;
        xpToNextLevel = Mathf.RoundToInt(baseXPToLevel * Mathf.Pow(xpScalingPerLevel, currentLevel - 1));

        if (playerController != null)
            playerController.ApplyDashCooldownUpgrade(-dashCooldownReductionPerLevel);

        if (playerShooter != null)
        {
            playerShooter.ApplyFireRateUpgrade(fireRateBonusPerLevel);
            playerShooter.ApplyDamageUpgrade(damageBonusPerLevel);
        }

        if (playerHealth != null && currentLevel % hpMilestoneEveryNLevels == 0)
            playerHealth.AddMaxHealth(hpBonusPerMilestone);

        if (playerShooter != null && currentLevel % ammoMilestoneEveryNLevels == 0)
            playerShooter.ApplyAmmoUpgrade(ammoBonusPerMilestone);

        if (onLevelUp != null)
            onLevelUp.Invoke(currentLevel);
    }

    public void ResetXP()
    {
        currentXP = 0;
        currentLevel = 1;
        xpToNextLevel = baseXPToLevel;

        if (onXPChanged != null)
            onXPChanged.Invoke(currentXP, xpToNextLevel);

        if (onLevelUp != null)
            onLevelUp.Invoke(currentLevel);
    }

    public int GetLevel() => currentLevel;
    public int GetCurrentXP() => currentXP;
    public int GetXPToNextLevel() => xpToNextLevel;
}
