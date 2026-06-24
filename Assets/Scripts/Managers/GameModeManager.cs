using System.Collections;
using UnityEngine;

public enum GameModeType { FreePlay, TestMode }

public struct PhaseStats
{
    public string phaseName;
    public float timeSurvived;
    public int waveReached;
    public int shotsFired;
    public int hitsLanded;
    public float accuracy;
    public int levelReached;
    public int dashCount;
}

public class GameModeManager : MonoBehaviour
{
    public static GameModeManager Instance;

    [Header("Transition")]
    [SerializeField] private float fadeDuration = 1.5f;

    [Header("Player")]
    [SerializeField] private Vector2 playerStartPosition = Vector2.zero;

    private CompanionAgent companionAgent;
    private GameObject companionObject;
    private CompanionController companionController;
    private CompanionRespawn companionRespawn;

    private Health playerHealth;
    private GameObject playerObject;
    private Rigidbody2D playerRb;
    private PlayerController playerController;
    private PlayerShooter playerShooter;
    private PlayerXP playerXP;
    private SpriteRenderer[] playerRenderers;
    private PlayerBehaviourTracker behaviourTracker;

    private AsteroidSpawner asteroidSpawner;

    private GameModeType gameMode;
    private CooperationMode? freePlayMode;
    private int currentPhaseIndex = 0;
    private bool gameStarted = false;
    private bool gameOver = false;

    private Coroutine fadeCoroutine;

    private static readonly CooperationMode?[] testModes =
    {
        null,
        CooperationMode.Mimic,
        CooperationMode.Complement
    };

    private int phaseTotalShots;
    private int phaseTotalHits;
    private int phaseTotalDashes;
    private float phaseStartTime;
    private bool waveStatsGrabbed;
    private PhaseStats[] allPhaseStats;

    public System.Action<string, int, int> onPhaseChanged;
    public System.Action<PhaseStats> onPhaseEnded;
    public System.Action<PhaseStats[], PhaseStats> onAllPhasesComplete;
    public System.Action onGameOver;

    private void Awake()
    {
        Instance = this;
        allPhaseStats = new PhaseStats[testModes.Length];
    }

    private void Start()
    {
        companionAgent = FindFirstObjectByType<CompanionAgent>();
        asteroidSpawner = FindFirstObjectByType<AsteroidSpawner>();

        CompanionController cc = FindFirstObjectByType<CompanionController>(FindObjectsInactive.Include);
        if (cc != null)
        {
            companionObject = cc.gameObject;
            companionController = cc;
            companionRespawn = cc.GetComponent<CompanionRespawn>();
        }

        playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerHealth = playerObject.GetComponent<Health>();
            playerRb = playerObject.GetComponent<Rigidbody2D>();
            playerController = playerObject.GetComponent<PlayerController>();
            playerShooter = playerObject.GetComponent<PlayerShooter>();
            playerXP = playerObject.GetComponent<PlayerXP>();
            playerRenderers = playerObject.GetComponentsInChildren<SpriteRenderer>();
        }

        behaviourTracker = FindFirstObjectByType<PlayerBehaviourTracker>();

        if (playerController != null) playerController.enabled = false;
        if (playerShooter != null) playerShooter.enabled = false;
        if (companionObject != null) companionObject.SetActive(false);

        Time.timeScale = 0f;
    }

    public void StartTestMode()
    {
        gameMode = GameModeType.TestMode;
        gameStarted = true;
        gameOver = false;
        currentPhaseIndex = 0;
        allPhaseStats = new PhaseStats[testModes.Length];

        Time.timeScale = 1f;
        SubscribeWaveEvents();
        BeginPhase();
    }

    public void StartFreePlay(CooperationMode? mode)
    {
        gameMode = GameModeType.FreePlay;
        freePlayMode = mode;
        gameStarted = true;
        gameOver = false;

        Time.timeScale = 1f;
        SubscribeWaveEvents();

        SetCompanionActive(mode != null);
        if (mode != null && companionAgent != null)
            companionAgent.SetCooperationMode(mode.Value);

        if (playerHealth != null)
            playerHealth.onDeathOverride = OnPlayerDied;

        ResetPhaseStats();
        phaseStartTime = Time.time;

        FullWorldReset();
        RespawnPlayer();

        string name = mode == null ? "No Companion" : mode.Value.ToString();
        FirePhaseChanged(name);
    }

    public void ContinueToNextPhase()
    {
        Time.timeScale = 1f;
        currentPhaseIndex++;

        if (currentPhaseIndex >= testModes.Length)
        {
            gameOver = true;
            return;
        }

        BeginPhase();
    }

    private void BeginPhase()
    {
        FullWorldReset();
        ApplyCurrentPhase();
        RespawnPlayer();
        ResetPhaseStats();
        phaseStartTime = Time.time;

        if (playerHealth != null)
            playerHealth.onDeathOverride = OnPlayerDied;

        FirePhaseChanged(GetPhaseName(currentPhaseIndex));
    }

    private void OnPlayerDied()
    {
        if (!gameStarted || gameOver)
            return;

        if (!waveStatsGrabbed)
            AddCurrentWaveStatsToPhase();

        DisablePlayer();

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        if (gameMode == GameModeType.FreePlay)
        {
            fadeCoroutine = StartCoroutine(FadeAndFireGameOver());
            return;
        }

        PhaseStats stats = BuildCurrentPhaseStats();
        allPhaseStats[currentPhaseIndex] = stats;

        fadeCoroutine = StartCoroutine(FadeAndShowStats(stats));
    }

    private IEnumerator FadeAndShowStats(PhaseStats stats)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            SetPlayerAlpha(1f - Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }
        SetPlayerAlpha(0f);

        Time.timeScale = 0f;

        bool isLastPhase = currentPhaseIndex >= testModes.Length - 1;
        if (isLastPhase)
        {
            PhaseStats totals = BuildTotals();
            if (onAllPhasesComplete != null)
                onAllPhasesComplete.Invoke(allPhaseStats, totals);
        }
        else
        {
            if (onPhaseEnded != null)
                onPhaseEnded.Invoke(stats);
        }
    }

    private IEnumerator FadeAndFireGameOver()
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            SetPlayerAlpha(1f - Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }
        SetPlayerAlpha(0f);
        gameOver = true;

        Time.timeScale = 0f;

        PhaseStats stats = BuildCurrentPhaseStats();
        if (onPhaseEnded != null)
            onPhaseEnded.Invoke(stats);

        if (onGameOver != null)
            onGameOver.Invoke();
    }

    private void ApplyCurrentPhase()
    {
        CooperationMode? mode = testModes[currentPhaseIndex];
        SetCompanionActive(mode != null);
        if (mode != null && companionAgent != null)
            companionAgent.SetCooperationMode(mode.Value);
    }

    private void FullWorldReset()
    {
        if (WaveManager.Instance != null)
            WaveManager.Instance.FullReset();

        foreach (Projectile proj in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
        {
            if (proj != null)
                Destroy(proj.gameObject);
        }

        if (asteroidSpawner != null)
            asteroidSpawner.FullReset();

        if (playerController != null)
            playerController.ResetUpgrades();

        if (playerShooter != null)
            playerShooter.ResetUpgrades();

        if (playerXP != null)
            playerXP.ResetXP();

        if (companionController != null)
            companionController.ResetUpgrades();

        if (companionRespawn != null)
            companionRespawn.FullReset();

        if (behaviourTracker != null)
            behaviourTracker.FullReset();
    }

    private void RespawnPlayer()
    {
        if (playerObject == null || playerHealth == null)
            return;

        playerObject.transform.position = playerStartPosition;

        if (playerRb != null)
            playerRb.linearVelocity = Vector2.zero;

        if (companionObject != null && companionObject.activeInHierarchy)
        {
            companionObject.transform.position = playerStartPosition;
            Rigidbody2D companionRb = companionObject.GetComponent<Rigidbody2D>();
            if (companionRb != null)
                companionRb.linearVelocity = Vector2.zero;
        }

        if (playerController != null)
            playerController.enabled = true;

        if (playerShooter != null)
            playerShooter.enabled = true;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        SetPlayerAlpha(1f);
        playerHealth.RestoreHealth();
    }

    private void DisablePlayer()
    {
        if (playerController != null)
            playerController.enabled = false;

        if (playerShooter != null)
            playerShooter.enabled = false;

        if (playerRb != null)
            playerRb.linearVelocity = Vector2.zero;
    }

    private void SetPlayerAlpha(float alpha)
    {
        if (playerRenderers == null)
            return;

        foreach (SpriteRenderer sr in playerRenderers)
        {
            if (sr == null)
                continue;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }

    private void SetCompanionActive(bool active)
    {
        if (companionObject != null)
            companionObject.SetActive(active);
    }

    private void FirePhaseChanged(string phaseName)
    {
        if (onPhaseChanged != null)
            onPhaseChanged.Invoke(phaseName, currentPhaseIndex, testModes.Length);
    }

    private void SubscribeWaveEvents()
    {
        if (WaveManager.Instance == null)
            return;

        WaveManager.Instance.onWaveCompleted -= OnWaveCompletedForStats;
        WaveManager.Instance.onWaveCompleted += OnWaveCompletedForStats;
        WaveManager.Instance.onWaveStarted -= OnWaveStartedForStats;
        WaveManager.Instance.onWaveStarted += OnWaveStartedForStats;
    }

    private void OnWaveCompletedForStats()
    {
        AddCurrentWaveStatsToPhase();
        waveStatsGrabbed = true;
    }

    private void OnWaveStartedForStats()
    {
        waveStatsGrabbed = false;
    }

    private void AddCurrentWaveStatsToPhase()
    {
        if (behaviourTracker == null)
            return;

        phaseTotalShots += behaviourTracker.GetShotsFired();
        phaseTotalHits += behaviourTracker.GetHitsLanded();
        phaseTotalDashes += behaviourTracker.GetDashCount();
    }

    private void ResetPhaseStats()
    {
        phaseTotalShots = 0;
        phaseTotalHits = 0;
        phaseTotalDashes = 0;
        waveStatsGrabbed = false;
    }

    private PhaseStats BuildCurrentPhaseStats()
    {
        return new PhaseStats
        {
            phaseName = GetPhaseName(currentPhaseIndex),
            timeSurvived = Time.time - phaseStartTime,
            waveReached = WaveManager.Instance != null ? WaveManager.Instance.GetCurrentWave() : 0,
            shotsFired = phaseTotalShots,
            hitsLanded = phaseTotalHits,
            accuracy = phaseTotalShots > 0 ? (float)phaseTotalHits / phaseTotalShots : 0f,
            levelReached = playerXP != null ? playerXP.GetLevel() : 1,
            dashCount = phaseTotalDashes
        };
    }

    private PhaseStats BuildTotals()
    {
        int shots = 0;
        int hits = 0;
        PhaseStats totals = new PhaseStats();
        totals.phaseName = "Total";

        foreach (PhaseStats s in allPhaseStats)
        {
            totals.timeSurvived += s.timeSurvived;
            totals.waveReached += s.waveReached;
            shots += s.shotsFired;
            hits += s.hitsLanded;
            totals.dashCount += s.dashCount;
        }

        totals.shotsFired = shots;
        totals.hitsLanded = hits;
        totals.accuracy = shots > 0 ? (float)hits / shots : 0f;

        return totals;
    }

    private void OnDestroy()
    {
        if (WaveManager.Instance != null)
        {
            WaveManager.Instance.onWaveCompleted -= OnWaveCompletedForStats;
            WaveManager.Instance.onWaveStarted   -= OnWaveStartedForStats;
        }
    }

    public static string GetPhaseName(int index)
    {
        if (index < 0 || index >= testModes.Length)
            return "Done";

        CooperationMode? mode = testModes[index];
        return mode == null ? "No Companion" : mode.Value.ToString();
    }

    public GameModeType GetGameMode() => gameMode;
    public int GetCurrentPhaseIndex() => currentPhaseIndex;
    public int GetTotalPhases() => testModes.Length;
    public bool IsGameOver() => gameOver;
    public bool IsGameStarted() => gameStarted;

    public string GetCurrentPhaseName()
    {
        if (gameMode == GameModeType.TestMode)
            return GetPhaseName(currentPhaseIndex);

        return freePlayMode == null ? "No Companion" : freePlayMode.Value.ToString();
    }
}
