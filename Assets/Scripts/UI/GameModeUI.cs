using UnityEngine;
using TMPro;

public class GameModeUI : MonoBehaviour
{
    [Header("Test Mode HUD")]
    [SerializeField] private GameObject testModePanel;
    [SerializeField] private TMP_Text phaseText;

    private GameModeManager gameModeManager;

    private void Start()
    {
        gameModeManager = FindFirstObjectByType<GameModeManager>();

        if (gameModeManager != null)
            gameModeManager.onPhaseChanged += OnPhaseChanged;

        if (testModePanel != null)
            testModePanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (gameModeManager != null)
            gameModeManager.onPhaseChanged -= OnPhaseChanged;
    }

    private void OnPhaseChanged(string phaseName, int currentIndex, int totalPhases)
    {
        bool isTestMode = gameModeManager != null && gameModeManager.GetGameMode() == GameModeType.TestMode;

        if (testModePanel != null)
            testModePanel.SetActive(isTestMode);

        if (phaseText != null)
            phaseText.text = "Round " + (currentIndex + 1) + " / " + totalPhases;
    }
}
