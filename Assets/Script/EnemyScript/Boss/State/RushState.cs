
using UnityEngine;

// 突進攻撃
public class RushState : EnemyState
{
    private float rushTimer;              // 突進時間
    private bool isRushing;               // 今まさに突進中かどうかのフラグ
    private float delayBeforeRush = 0.5f; // 構える時間（秒）

    public override void Enter(EnemyBase enemy)
    {
        BossEnemy boss = enemy as BossEnemy;
        if (boss != null)
        {
            MessageWindowManager.Instance.ShowBossMessage("突進攻撃！");

            boss.StopMove();
            boss.ResetAttackTimer();
            rushTimer = 0f;

            // まだ突進していない状態からスタート
            isRushing = false;

            Debug.Log("ボスの「突進」予備動作！");
            boss.PlayAnimation("Rush");
        }
    }

    public override void Update(EnemyBase enemy)
    {
        BossEnemy boss = enemy as BossEnemy;
        if (boss == null) return;

        // Fusionのネットワーク更新時間で計測
        rushTimer += boss.NetworkDeltaTime;

        // 構えが終わったか判定
        if (!isRushing && rushTimer >= delayBeforeRush)
        {
            isRushing = true;
            rushTimer = 0f;

            boss.RushAttack();
            Debug.Log("ボスの「突進」開始！");
        }

        // 突進中
        if (isRushing && rushTimer < 2.5f)
        {
            // 突進速度50で移動
            boss.MoveForRush(50.0f);
        }
        else if (isRushing && rushTimer >= 2.5f)
        {
            // 突進終了後は通常速度に戻す
            boss.RestoreMoveSpeed();
        }

    }

    public override void Exit(EnemyBase enemy)
    {
    }
}
