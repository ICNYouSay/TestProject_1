
using UnityEngine;

// ƒSƒuƒŠƒ“‹AŠÒState
public class GoblinReturnState : EnemyState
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

        Vector3 direction =
            goblin.HomePosition - goblin.transform.position;

        direction.y = 0f;

        if (direction.magnitude <= 0.3f)
        {
            goblin.StopNetworkMove();
            return;
        }

        goblin.transform.rotation =
            Quaternion.LookRotation(direction);

        goblin.MoveNetwork(direction.normalized);
    }
}
