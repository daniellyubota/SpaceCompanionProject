using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CompanionWorldUI : MonoBehaviour
{
    [SerializeField] private Slider hpBar;
    [SerializeField] private TMP_Text hpText;

    private Health companionHealth;

    private void Start()
    {
        companionHealth = GetComponentInParent<Health>();
    }

    private void Update()
    {
        if (companionHealth == null)
            return;

        float fraction = companionHealth.MaxHealth > 0f
            ? companionHealth.CurrentHealth / companionHealth.MaxHealth
            : 0f;

        if (hpBar != null)
            hpBar.value = fraction;

        if (hpText != null)
            hpText.text = Mathf.CeilToInt(companionHealth.CurrentHealth) + "/" + Mathf.CeilToInt(companionHealth.MaxHealth);
    }
}
