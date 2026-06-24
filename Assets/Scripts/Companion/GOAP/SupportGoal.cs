using ReGoap.Unity;
using UnityEngine;

public class SupportGoal : ReGoapGoal<string, object>
{
    private CompanionAgent companionAgent;
    private PlayerBehaviourTracker behaviourTracker;

    protected override void Awake()
    {
        base.Awake();
        goal.Set("playerSupported", true);
    }

    protected override void Start()
    {
        base.Start();
        companionAgent = GetComponent<CompanionAgent>();
        behaviourTracker = FindFirstObjectByType<PlayerBehaviourTracker>();
    }

    // Remaps the aggression score from -1..+1 to 0..1, then sets goal priority as the inverse of EngageGoal.
    // Mimic lowers Support priority when the player is aggressive (companion also fights).
    // Complement raises it (companion becomes more defensive when player is aggressive).
    public override float GetPriority()
    {
        if (companionAgent == null || behaviourTracker == null)
            return Priority;

        float t = (behaviourTracker.GetSmoothedAggressionScore() + 1f) * 0.5f;

        switch (companionAgent.GetCooperationMode())
        {
            case CooperationMode.Baseline:
                return Mathf.Lerp(2.2f, 1.0f, t);
            case CooperationMode.Mimic:
                return Mathf.Lerp(3.5f, 0.5f, t);
            case CooperationMode.Complement:
                return Mathf.Lerp(0.5f, 3.5f, t);
            default:
                return Priority;
        }
    }
}
