using UnityEngine;
using UnityEngine.UI;

public class ReloadBar : MonoBehaviour
{
    [SerializeField] private PlayerShooter playerShooter;
    [SerializeField] private Slider slider;
    [SerializeField] private GameObject barRoot;

    private void Awake()
    {
        if (playerShooter == null)
            playerShooter = GetComponentInParent<PlayerShooter>();

        if (barRoot != null)
            barRoot.SetActive(false);
    }

    private void Update()
    {
        if (playerShooter == null)
            return;

        bool reloading = playerShooter.IsReloading();

        if (barRoot != null)
            barRoot.SetActive(reloading);

        if (reloading && slider != null)
            slider.value = playerShooter.GetReloadProgress();
    }
}
