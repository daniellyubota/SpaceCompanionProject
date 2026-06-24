using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PhaseTransitionUI : MonoBehaviour
{
    [Header("Round Flash")]
    [SerializeField] private CanvasGroup flashGroup;
    [SerializeField] private TMP_Text flashText;
    [SerializeField] private float flashFadeTime = 0.5f;
    [SerializeField] private float flashHoldTime = 1.5f;

    [Header("Stats Panel (shared for mid-run and end screens)")]
    [SerializeField] private GameObject statsPanel;
    [SerializeField] private TMP_Text statsHeaderText;
    [SerializeField] private TMP_Text statsBodyText;
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text continueButtonLabel;

    [Header("References")]
    [SerializeField] private MainMenuUI mainMenuUI;

    private GameModeManager gameModeManager;
    private bool returnToMenuOnContinue = false;
    private Coroutine flashCoroutine;

    private void Start()
    {
        gameModeManager = FindFirstObjectByType<GameModeManager>();

        if (gameModeManager != null)
        {
            gameModeManager.onPhaseChanged      += OnPhaseChanged;
            gameModeManager.onPhaseEnded        += OnPhaseEnded;
            gameModeManager.onAllPhasesComplete += OnAllPhasesComplete;
        }

        if (flashGroup != null)
        {
            flashGroup.alpha = 0f;
            flashGroup.gameObject.SetActive(false);
        }

        if (statsPanel != null)
            statsPanel.SetActive(false);

        if (continueButton != null)
            continueButton.onClick.AddListener(OnContinueClicked);
    }

    private void OnDestroy()
    {
        if (gameModeManager != null)
        {
            gameModeManager.onPhaseChanged      -= OnPhaseChanged;
            gameModeManager.onPhaseEnded        -= OnPhaseEnded;
            gameModeManager.onAllPhasesComplete -= OnAllPhasesComplete;
        }
    }

    private void OnPhaseChanged(string phaseName, int index, int total)
    {
        if (gameModeManager.GetGameMode() != GameModeType.TestMode)
            return;

        string label = "Round " + (index + 1) + " of " + total;
        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(ShowFlash(label));
    }

    private void OnPhaseEnded(PhaseStats stats)
    {
        bool isFreePlay = gameModeManager.GetGameMode() == GameModeType.FreePlay;
        ShowStatsPanel(
            header: isFreePlay ? "Run Over" : "Round " + (gameModeManager.GetCurrentPhaseIndex() + 1) + " Complete\n" + stats.phaseName,
            body: BuildStatsText(stats),
            returnToMenu: isFreePlay
        );
    }

    private void OnAllPhasesComplete(PhaseStats[] allStats, PhaseStats totals)
    {
        ShowStatsPanel(
            header: "All Rounds Complete",
            body: BuildFinalText(totals),
            returnToMenu: true
        );
    }

    private void ShowStatsPanel(string header, string body, bool returnToMenu)
    {
        if (statsPanel == null)
            return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        if (flashGroup != null)
        {
            flashGroup.alpha = 0f;
            flashGroup.gameObject.SetActive(false);
        }

        returnToMenuOnContinue = returnToMenu;

        if (statsHeaderText != null)
            statsHeaderText.text = header;

        if (statsBodyText != null)
            statsBodyText.text = body;

        if (continueButtonLabel != null)
            continueButtonLabel.text = returnToMenu ? "Back to Menu" : "Continue";

        statsPanel.SetActive(true);
    }

    private void OnContinueClicked()
    {
        if (statsPanel != null)
            statsPanel.SetActive(false);

        if (returnToMenuOnContinue)
        {
            Time.timeScale = 1f;
            if (mainMenuUI != null)
                mainMenuUI.Show();
        }
        else
        {
            if (gameModeManager != null)
                gameModeManager.ContinueToNextPhase();
        }
    }

    private IEnumerator ShowFlash(string label)
    {
        if (flashGroup == null)
            yield break;

        flashGroup.gameObject.SetActive(true);

        if (flashText != null)
            flashText.text = label;

        float t = 0f;
        while (t < flashFadeTime)
        {
            t += Time.unscaledDeltaTime;
            flashGroup.alpha = Mathf.Clamp01(t / flashFadeTime);
            yield return null;
        }
        flashGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(flashHoldTime);

        t = 0f;
        while (t < flashFadeTime)
        {
            t += Time.unscaledDeltaTime;
            flashGroup.alpha = 1f - Mathf.Clamp01(t / flashFadeTime);
            yield return null;
        }
        flashGroup.alpha = 0f;
        flashGroup.gameObject.SetActive(false);
    }

    private string BuildStatsText(PhaseStats stats)
    {
        return
            "Time Survived:  " + FormatTime(stats.timeSurvived) + "\n" +
            "Wave Reached:   " + stats.waveReached + "\n" +
            "Shots Fired:    " + stats.shotsFired + "\n" +
            "Hits Landed:    " + stats.hitsLanded + "\n" +
            "Accuracy:       " + (stats.accuracy * 100f).ToString("F1") + "%\n" +
            "Level Reached:  " + stats.levelReached + "\n" +
            "Dashes:         " + stats.dashCount;
    }

    private string BuildFinalText(PhaseStats totals)
    {
        return
            "Time Survived:  " + FormatTime(totals.timeSurvived) + "\n" +
            "Wave Reached:   " + totals.waveReached + "\n" +
            "Shots Fired:    " + totals.shotsFired + "\n" +
            "Hits Landed:    " + totals.hitsLanded + "\n" +
            "Accuracy:       " + (totals.accuracy * 100f).ToString("F1") + "%\n" +
            "Dashes:         " + totals.dashCount;
    }

    private string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        int s = Mathf.FloorToInt(seconds % 60f);
        return m > 0 ? m + "m " + s + "s" : s + "s";
    }
}
