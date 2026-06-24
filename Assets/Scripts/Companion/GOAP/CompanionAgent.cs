using ReGoap.Unity;
using UnityEngine;

public enum CooperationMode { Baseline, Mimic, Complement }

public class CompanionAgent : ReGoapAgent<string, object>
{
    [SerializeField] private CooperationMode cooperationMode = CooperationMode.Baseline;

    protected override void Awake()
    {
        base.Awake();
        CalculationDelay = 0.4f;
    }

    private void Update()
    {
        bool inCombat = GameObject.FindGameObjectsWithTag("Enemy").Length > 0;
        CalculationDelay = inCombat ? 0.4f : 5f;
    }

    public CooperationMode GetCooperationMode() => cooperationMode;

    public void SetCooperationMode(CooperationMode mode)
    {
        cooperationMode = mode;
    }
}
