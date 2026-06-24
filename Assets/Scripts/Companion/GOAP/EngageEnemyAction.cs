using System;
using ReGoap.Core;
using ReGoap.Unity;
using UnityEngine;

public class EngageEnemyAction : ReGoapAction<string, object>
{
    private CompanionController controller;

    protected override void Awake()
    {
        base.Awake();
        effects.Set("enemyEngaged", true);
        effects.Set("playerSupported", true);
    }

    protected override void Start()
    {
        base.Start();
        controller = GetComponent<CompanionController>();
    }

    public override void Run(IReGoapAction<string, object> previous, IReGoapAction<string, object> next,
        ReGoapState<string, object> settings, ReGoapState<string, object> goalState,
        Action<IReGoapAction<string, object>> done, Action<IReGoapAction<string, object>> fail)
    {
        base.Run(previous, next, settings, goalState, done, fail);

        if (controller != null)
            controller.SetBehaviorMode(CompanionController.BehaviorMode.Engage);

        done(this);
    }
}
