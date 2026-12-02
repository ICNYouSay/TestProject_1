
using UnityEngine;

// ÉSÉuÉäÉìêÍópÇÃèÛë‘ëJà⁄
public class GoblinTransition : IEnemyTransition
{
    public EnemyState CheckTransition(
        EnemyBase enemy,
        EnemyState currentState)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null)
            return null;

        // éÄñSîªíËÇÕç≈óDêÊ
        if (goblin.IsDead())
            return goblin.DyingState;

        // ãíì_Ç©ÇÁó£ÇÍÇ∑Ç¨ÇΩÇÁãAä“
        if (!(currentState is GoblinReturnState) &&
            goblin.GetDistanceFromHome() > goblin.ChaseLimit)
        {
            return goblin.ReturnState;
        }

        // ë“ã@íÜ
        if (currentState is GoblinIdleState)
        {
            if (goblin.FindNearestPlayer() != null)
                return goblin.ChaseState;
        }

        // í«ê’íÜ
        else if (currentState is GoblinChaseState)
        {
            if (goblin.FindNearestPlayer() == null)
                return goblin.IdleState;

            if (goblin.GetDistanceToPlayer() <= goblin.AttackRange)
                return goblin.AttackState;
        }

        // çUåÇèIóπ
        else if (currentState is GoblinAttackState)
        {
            GoblinAttackState attack =
                currentState as GoblinAttackState;

            if (attack != null && attack.IsFinished)
                return goblin.ChaseState;
        }

        // ãAä“èIóπ
        else if (currentState is GoblinReturnState)
        {
            if (goblin.GetDistanceFromHome() <= 0.3f)
                return goblin.IdleState;
        }

        return null;
    }
}
