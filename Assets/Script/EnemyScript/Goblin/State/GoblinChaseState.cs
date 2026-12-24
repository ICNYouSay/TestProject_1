using UnityEngine;

// ゴブリン追跡State
public class GoblinChaseState : EnemyState
{
    public override void Enter(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin != null)
        {
            // Debug.Log($"[GoblinChase] 追跡Stateに入りました！ {goblin.name}");
            goblin.PlayWalkAnimation();
        }
    }

    public override void Update(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null)
            return;

        // Debug.Log($"[GoblinChase] Update実行中：{goblin.name}");

        Transform target = goblin.FindNearestPlayer();

        if (target == null)
        {
            goblin.StopNetworkMove();
            return;
        }

        Vector3 direction = target.position - goblin.transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            goblin.transform.rotation = Quaternion.LookRotation(direction);

            // Debug.Log($"[GoblinChase] 移動方向={direction.normalized}");

            goblin.MoveNetwork(direction.normalized);
        }
        else
        {
            goblin.StopNetworkMove();
        }
    }
}