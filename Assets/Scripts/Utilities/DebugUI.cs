using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class DebugUI : MonoBehaviour
{
    [SerializeField] private TMP_Text debugText;

    private PlayerBehaviourTracker behaviourTracker;
    private CompanionController companionController;
    private CompanionUtilitySystem utilitySystem;
    private CompanionAgent companionAgent;
    private CompanionMemory companionMemory;
    private WaveManager waveManager;
    private EngageGoal engageGoal;
    private SupportGoal supportGoal;

    private void Start()
    {
        behaviourTracker = FindFirstObjectByType<PlayerBehaviourTracker>();
        companionController = FindFirstObjectByType<CompanionController>(FindObjectsInactive.Include);
        utilitySystem = FindFirstObjectByType<CompanionUtilitySystem>(FindObjectsInactive.Include);
        companionAgent = FindFirstObjectByType<CompanionAgent>(FindObjectsInactive.Include);
        companionMemory = FindFirstObjectByType<CompanionMemory>(FindObjectsInactive.Include);
        waveManager = FindFirstObjectByType<WaveManager>();
        engageGoal = FindFirstObjectByType<EngageGoal>(FindObjectsInactive.Include);
        supportGoal = FindFirstObjectByType<SupportGoal>(FindObjectsInactive.Include);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && companionController != null)
        {
            var next = companionController.currentBehavior == CompanionController.BehaviorMode.Engage
                ? CompanionController.BehaviorMode.Support
                : CompanionController.BehaviorMode.Engage;
            companionController.SetBehaviorMode(next);
        }

        if (debugText == null)
            return;

        string wave = waveManager != null ? waveManager.GetCurrentWave().ToString() : "N/A";
        string coopMode = companionAgent != null ? companionAgent.GetCooperationMode().ToString() : "N/A";
        string goapMode = companionController != null ? companionController.currentBehavior.ToString() : "N/A";
        string action = utilitySystem != null ? utilitySystem.ActiveAction.ToString() : "N/A";
        bool companionOn = companionController != null && companionController.gameObject.activeInHierarchy;

        string aggBar = behaviourTracker != null ? AggBar(behaviourTracker.GetSmoothedAggressionScore()) : "N/A";
        string aggLabel = behaviourTracker != null
            ? (behaviourTracker.IsAggressive() ? "AGGRESSIVE" : behaviourTracker.IsDefensive() ? "DEFENSIVE" : "neutral")
            : "N/A";

        string playerSection = behaviourTracker != null
            ? $"── PLAYER ──────────────────\n" +
              $"Aggression:  {behaviourTracker.GetAggressionScore():+0.00;-0.00}  {aggBar}  {aggLabel}\n" +
              $"Smoothed:    {behaviourTracker.GetSmoothedAggressionScore():+0.00;-0.00}\n" +
              $"→ Approach:  {behaviourTracker.GetApproachFactor():+0.00;-0.00}   " +
                  $"Near enemies: {behaviourTracker.GetNearEnemyRatio():F2}\n" +
              $"→ Shots: {behaviourTracker.GetShotsFired()}  " +
                  $"Hits: {behaviourTracker.GetHitsLanded()}  " +
                  $"Dashes: {behaviourTracker.GetDashCount()}  " +
                  $"Dir-change: {behaviourTracker.GetDirectionChangeFactor():F2}"
            : "── PLAYER ──────────────────\nNo tracker";

        string engagePri = engageGoal != null ? engageGoal.GetPriority().ToString("F2") : "N/A";
        string supportPri = supportGoal != null ? supportGoal.GetPriority().ToString("F2") : "N/A";
        string enemyVis = companionMemory != null ? (companionMemory.EnemyVisible() ? "YES" : "no") : "N/A";
        string danger = companionMemory != null ? (companionMemory.PlayerInDanger() ? "YES" : "no") : "N/A";

        string companionSection = companionOn
            ? $"── COMPANION ───────────────\n" +
              $"Coop mode:   {coopMode}\n" +
              $"GOAP mode:   {goapMode}  →  Utility: {action}\n" +
              $"Goal prio:   Engage {engagePri}  |  Support {supportPri}\n" +
              $"EnemyVis:    {enemyVis}   PlayerDanger: {danger}"
            : "── COMPANION ───────────────\nInactive (No Companion phase)";

        debugText.text =
            $"Wave {wave}\n\n" +
            playerSection + "\n\n" +
            companionSection;
    }

    // Draws a text bar showing the aggression value from -1 to +1, centred at 0
    private string AggBar(float value)
    {
        int centre = 5;
        int pos = Mathf.RoundToInt((value + 1f) * 0.5f * 10f);
        pos = Mathf.Clamp(pos, 0, 10);

        char[] bar = new string('░', 10).ToCharArray();
        int from = Mathf.Min(centre, pos);
        int to = Mathf.Max(centre, pos);
        for (int i = from; i < to; i++)
            bar[i] = '█';

        return "[" + new string(bar) + "]";
    }
}
