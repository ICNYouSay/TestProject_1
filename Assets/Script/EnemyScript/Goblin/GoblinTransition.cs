
using UnityEngine;

// ゴブリン専用の状態遷移
public class GoblinTransition : IEnemyTransition
{
    public EnemyState CheckTransition(
        EnemyBase enemy,
        EnemyState currentState)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null)
            return null;

        // 死亡判定は最優先
        if (goblin.IsDead())
            return goblin.DyingState;

        // 拠点からの距離を確認
        float homeDistance = goblin.GetDistanceFromHome();

        //Debug.Log(
        //    $"[帰還判定] 現在位置={goblin.transform.position} / " +
        //    $"拠点={goblin.HomePosition} / " +
        //    $"距離={homeDistance:F2} / " +
        //    $"制限={goblin.ChaseLimit}"
        //);

        // 拠点から離れすぎたら帰還
        if (!(currentState is GoblinReturnState) &&
            homeDistance > goblin.ChaseLimit)
        {
            //Debug.Log("[帰還判定] ChaseLimitを超えたため帰還します！");
            return goblin.ReturnState;
        }

        // 待機中
        if (currentState is GoblinIdleState)
        {
            if (goblin.FindNearestPlayer() != null)
                return goblin.ChaseState;
        }

        // 追跡中
        else if (currentState is GoblinChaseState)
        {
            if (goblin.FindNearestPlayer() == null)
                return goblin.IdleState;

            if (goblin.GetDistanceToPlayer() <= goblin.AttackRange)
                return goblin.AttackState;
        }

        // 攻撃終了
        else if (currentState is GoblinAttackState)
        {
            GoblinAttackState attack =
                currentState as GoblinAttackState;

            if (attack != null && attack.IsFinished)
                return goblin.ChaseState;
        }

        // 帰還終了
        else if (currentState is GoblinReturnState)
        {
            if (goblin.GetDistanceFromHome() <= 0.3f)
                return goblin.IdleState;
        }

        return null;
    }
}
