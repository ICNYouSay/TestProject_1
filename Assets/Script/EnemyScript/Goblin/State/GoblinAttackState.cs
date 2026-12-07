
using UnityEngine;

// ƒSƒuƒŠƒ“UŒ‚State
public class GoblinAttackState : AttackState
{
    private float elapsedTime;

    public bool IsFinished { get; private set; }

    public override void Enter(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null)
            return;

        elapsedTime = 0f;
        IsFinished = false;

        goblin.StopNetworkMove();
        goblin.PlayAttackAnimation();
        goblin.Attack();
    }

    public override void Update(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null || IsFinished)
            return;

        goblin.StopNetworkMove();

        elapsedTime += goblin.NetworkDeltaTime;

        if (elapsedTime >= goblin.AttackDuration)
        {
            IsFinished = true;
            goblin.FinishAttack();
        }
    }

    public override void Exit(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin != null)
            goblin.StopNetworkMove();
    }
}
