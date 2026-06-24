using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUD : MonoBehaviour
{
    [Header("Player HP (bottom of screen)")]
    [SerializeField] private Slider playerHPBar;
    [SerializeField] private TMP_Text playerHPText;

    [Header("Ammo (top left)")]
    [SerializeField] private TMP_Text ammoText;

    [Header("Companion Icon")]
    [SerializeField] private Image companionIcon;
    [SerializeField] private Sprite engageSprite;
    [SerializeField] private Sprite supportSprite;
    [SerializeField] private Color companionDeadColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    [Header("XP")]
    [SerializeField] private Slider xpBar;
    [SerializeField] private TMP_Text levelText;

    private Health playerHealth;
    private PlayerShooter playerShooter;
    private CompanionRespawn companionRespawn;
    private CompanionController companionController;
    private PlayerXP playerXP;

    private void Start()
    {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerHealth = playerObject.GetComponent<Health>();
            playerShooter = playerObject.GetComponent<PlayerShooter>();
            playerXP = playerObject.GetComponent<PlayerXP>();
        }

        companionRespawn    = FindFirstObjectByType<CompanionRespawn>(FindObjectsInactive.Include);
        companionController = FindFirstObjectByType<CompanionController>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        UpdatePlayerHP();
        UpdateAmmo();
        UpdateCompanionIcon();
        UpdateXP();
    }

    private void UpdatePlayerHP()
    {
        if (playerHealth == null)
            return;

        float fraction = playerHealth.MaxHealth > 0f
            ? playerHealth.CurrentHealth / playerHealth.MaxHealth
            : 0f;

        if (playerHPBar != null)
            playerHPBar.value = fraction;

        if (playerHPText != null)
            playerHPText.text = Mathf.CeilToInt(playerHealth.CurrentHealth) + " / " + Mathf.CeilToInt(playerHealth.MaxHealth);
    }

    private void UpdateAmmo()
    {
        if (playerShooter == null || ammoText == null)
            return;

        if (playerShooter.IsReloading())
            ammoText.text = "0/" + playerShooter.GetMaxAmmo();
        else
            ammoText.text = playerShooter.GetCurrentAmmo() + "/" + playerShooter.GetMaxAmmo();
    }

    private void UpdateCompanionIcon()
    {
        if (companionIcon == null)
            return;

        bool companionActive = companionController != null
            && companionController.gameObject.activeInHierarchy;

        companionIcon.gameObject.SetActive(companionActive);

        if (!companionActive)
            return;

        bool isDead = companionRespawn != null && companionRespawn.IsRespawning();

        if (!isDead)
        {
            bool isEngage = companionController.currentBehavior == CompanionController.BehaviorMode.Engage;
            Sprite target = isEngage ? engageSprite : supportSprite;
            if (target != null)
                companionIcon.sprite = target;
            companionIcon.color = Color.white;
        }
        else
        {
            companionIcon.color = companionDeadColor;
        }
    }

    private void UpdateXP()
    {
        if (playerXP == null)
            return;

        int max = playerXP.GetXPToNextLevel();
        if (xpBar != null)
            xpBar.value = max > 0 ? (float)playerXP.GetCurrentXP() / max : 0f;

        if (levelText != null)
            levelText.text = "Lv. " + playerXP.GetLevel();
    }
}
