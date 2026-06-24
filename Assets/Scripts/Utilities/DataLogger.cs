using System;
using System.IO;
using UnityEngine;

public class DataLogger : MonoBehaviour
{
    private WaveManager waveManager;
    private PlayerBehaviourTracker behaviourTracker;
    private CompanionAgent companionAgent;
    private CompanionRespawn companionRespawn;
    private CompanionController companionController;
    private CompanionUtilitySystem utilitySystem;
    private Health playerHealth;
    private Health companionHealth;

    private string sessionId;
    private float waveStartTime;
    private float damageTakenThisWave;
    private float companionDamageTakenThisWave;

    private float engageTime;
    private float supportTime;
    private float chaseTime;
    private float holdTime;
    private float protectTime;
    private float retreatTime;

    private string filePath;
    private bool waveLogged = false;

    private void Start()
    {
        DateTime now = DateTime.Now;
        sessionId = now.ToString("yyyyMMdd_HHmmss");

        waveManager = FindFirstObjectByType<WaveManager>();
        behaviourTracker = FindFirstObjectByType<PlayerBehaviourTracker>();
        companionAgent = FindFirstObjectByType<CompanionAgent>(FindObjectsInactive.Include);
        companionRespawn = FindFirstObjectByType<CompanionRespawn>(FindObjectsInactive.Include);
        companionController = FindFirstObjectByType<CompanionController>(FindObjectsInactive.Include);
        utilitySystem = FindFirstObjectByType<CompanionUtilitySystem>(FindObjectsInactive.Include);

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            playerHealth = playerObject.GetComponent<Health>();

        if (companionController != null)
            companionHealth = companionController.GetComponent<Health>();

        string modeLabel = GameModeManager.Instance != null
            ? GameModeManager.Instance.GetGameMode().ToString()
            : "Unknown";
        string dateStamp = now.ToString("yyyy-MM-dd_HH-mm-ss");
        string fileName = "session_" + modeLabel + "_" + dateStamp + ".csv";
        filePath = Path.Combine(Application.persistentDataPath, fileName);

        WriteHeader();

        if (waveManager != null)
        {
            waveManager.onWaveStarted += OnWaveStarted;
            waveManager.onWaveCompleted += OnWaveCompleted;
        }

        if (playerHealth != null)
        {
            playerHealth.onDamageTaken += OnPlayerDamageTaken;
            playerHealth.onDied += OnPlayerDied;
        }

        if (companionHealth != null)
            companionHealth.onDamageTaken += OnCompanionDamageTaken;

        waveStartTime = Time.time;
    }

    // Tracks how long the companion spends in each behavior mode and action each frame
    private void Update()
    {
        if (companionController != null)
        {
            if (companionController.currentBehavior == CompanionController.BehaviorMode.Engage)
                engageTime += Time.deltaTime;
            else
                supportTime += Time.deltaTime;
        }

        if (utilitySystem != null)
        {
            switch (utilitySystem.ActiveAction)
            {
                case CompanionAction.ChaseEnemy:    chaseTime += Time.deltaTime; break;
                case CompanionAction.HoldAndFire:   holdTime += Time.deltaTime; break;
                case CompanionAction.ProtectPlayer: protectTime += Time.deltaTime; break;
                case CompanionAction.Retreat:       retreatTime += Time.deltaTime; break;
            }
        }
    }

    private void OnDestroy()
    {
        if (waveManager != null)
        {
            waveManager.onWaveStarted -= OnWaveStarted;
            waveManager.onWaveCompleted -= OnWaveCompleted;
        }

        if (playerHealth != null)
        {
            playerHealth.onDamageTaken -= OnPlayerDamageTaken;
            playerHealth.onDied -= OnPlayerDied;
        }

        if (companionHealth != null)
            companionHealth.onDamageTaken -= OnCompanionDamageTaken;
    }

    private void WriteHeader()
    {
        using StreamWriter writer = new StreamWriter(filePath, append: false);
        writer.WriteLine(
            "SessionID,Timestamp,Wave,WaveResult,CooperationMode," +
            "AggressionScore,SmoothedAggressionScore," +
            "ShotsFired,HitsLanded,PlayerHitAccuracy,Dashes," +
            "WaveDuration,DamageTaken,CompanionDeaths," +
            "CompanionShotsFired,CompanionHitsLanded,CompanionHitAccuracy,CompanionDamageTaken," +
            "CompanionDominantMode," +
            "EngageTime,SupportTime," +
            "ChaseTime,HoldTime,ProtectTime,RetreatTime"
        );
    }

    private void OnWaveStarted()
    {
        waveStartTime = Time.time;
        damageTakenThisWave = 0f;
        companionDamageTakenThisWave = 0f;
        engageTime = supportTime = 0f;
        chaseTime = holdTime = protectTime = retreatTime = 0f;
        waveLogged = false;

        if (companionController != null)
            companionController.ResetWaveStats();
    }

    private void OnWaveCompleted()
    {
        LogWave("Completed");
    }

    private void OnPlayerDied()
    {
        if (!waveLogged)
            LogWave("Died");
    }

    // Collects data from all tracked systems and writes a single CSV row for the completed wave
    private void LogWave(string result)
    {
        if (waveLogged)
            return;

        waveLogged = true;

        int wave = waveManager != null ? waveManager.GetCurrentWave() : -1;
        string mode = GameModeManager.Instance != null ? GameModeManager.Instance.GetCurrentPhaseName() : "Unknown";
        float aggression = behaviourTracker != null ? behaviourTracker.GetAggressionScore() : 0f;
        float smoothed = behaviourTracker != null ? behaviourTracker.GetSmoothedAggressionScore() : 0f;
        int shots = behaviourTracker != null ? behaviourTracker.GetShotsFired() : 0;
        int hits = behaviourTracker != null ? behaviourTracker.GetHitsLanded() : 0;
        float playerAccuracy = shots > 0 ? (float)hits / shots : 0f;
        int dashes = behaviourTracker != null ? behaviourTracker.GetDashCount() : 0;
        float duration = Time.time - waveStartTime;
        int companionDeaths = companionRespawn != null ? companionRespawn.GetDeathCount() : 0;

        int companionShots = companionController != null ? companionController.GetShotsFired() : 0;
        int companionHits = companionController != null ? companionController.GetHitsLanded() : 0;
        float companionAccuracy = companionShots > 0 ? (float)companionHits / companionShots : 0f;
        bool companionWasActive = companionController != null && companionController.gameObject.activeInHierarchy;
        string dominantMode = companionWasActive
            ? (engageTime >= supportTime ? "Aggressive" : "Defensive")
            : "N/A";

        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        string row = string.Format(
            "{0},{1},{2},{3},{4},{5:F3},{6:F3},{7},{8},{9:F3},{10},{11:F2},{12:F2},{13},{14},{15},{16:F3},{17:F2},{18},{19:F2},{20:F2},{21:F2},{22:F2},{23:F2},{24:F2}",
            sessionId, timestamp, wave, result, mode,
            aggression, smoothed,
            shots, hits, playerAccuracy, dashes,
            duration, damageTakenThisWave, companionDeaths,
            companionShots, companionHits, companionAccuracy, companionDamageTakenThisWave,
            dominantMode,
            engageTime, supportTime,
            chaseTime, holdTime, protectTime, retreatTime
        );

        using StreamWriter writer = new StreamWriter(filePath, append: true);
        writer.WriteLine(row);

        Debug.Log("DataLogger: wave " + wave + " logged as '" + result + "' — session " + sessionId);
    }

    private void OnPlayerDamageTaken(float amount)
    {
        damageTakenThisWave += amount;
    }

    private void OnCompanionDamageTaken(float amount)
    {
        companionDamageTakenThisWave += amount;
    }
}
