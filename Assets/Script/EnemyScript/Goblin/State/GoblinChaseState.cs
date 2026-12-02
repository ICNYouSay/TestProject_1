
using UnityEngine;

// ƒSƒuƒŠƒ“’ÇÕState
public class GoblinChaseState : EnemyState
{
    public override void Enter(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin != null)
            goblin.PlayWalkAnimation();
    }

    public override void Update(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null)
            return;

        Transform target = goblin.FindNearestPlayer();

        if (target == null)
        {
            goblin.StopNetworkMove();
            return;
        }

        Vector3 direction =
            target.position - goblin.transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            goblin.transform.rotation = Quaternion.LookRotation(direction);
            goblin.MoveNetwork(direction.normalized);
        }
        else
        {
            goblin.StopNetworkMove();
        }
    }
}
