using UnityEngine;
using UnityEngine.UI;

public class PlayerWorldUI : MonoBehaviour
{
    [Header("Reload")]
    [SerializeField] private GameObject reloadPanel;
    [SerializeField] private Slider reloadBar;

    [Header("Dash")]
    [SerializeField] private GameObject dashPanel;
    [SerializeField] private Slider dashBar;

    private PlayerShooter playerShooter;
    private PlayerController playerController;

    private void Start()
    {
        playerShooter = GetComponentInParent<PlayerShooter>();
        playerController = GetComponentInParent<PlayerController>();
    }

    private void Update()
    {
        UpdateReload();
        UpdateDash();
    }

    private void UpdateReload()
    {
        if (playerShooter == null)
            return;

        bool reloading = playerShooter.IsReloading();

        if (reloadPanel != null)
            reloadPanel.SetActive(reloading);

        if (reloadBar != null)
            reloadBar.value = playerShooter.GetReloadProgress();
    }

    private void UpdateDash()
    {
        if (playerController == null)
            return;

        float progress = playerController.GetDashCooldownProgress();
        bool onCooldown = progress < 1f;

        if (dashPanel != null)
            dashPanel.SetActive(onCooldown);

        if (dashBar != null)
            dashBar.value = progress;
    }
}
