
using UnityEngine;

// ゴブリン待機State
public class GoblinIdleState : IdleState
{
    public override void Enter(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null)
            return;

        // ここではNetworkCharacterController.Moveを呼ばない
        // 初期化前にMoveを実行するのを防ぐ
        goblin.PlayIdleAnimation();
    }

    public override void Update(EnemyBase enemy)
    {
        GoblinEnemy goblin = enemy as GoblinEnemy;

        if (goblin == null)
            return;

        // ネットワークTick内で停止処理を行う
        goblin.StopNetworkMove();
    }
}
