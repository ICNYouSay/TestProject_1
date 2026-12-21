using UnityEngine;

// ビーム攻撃
public class BeamState : EnemyState
{
    public override void Enter(EnemyBase enemy)
    {
        BossEnemy boss = enemy as BossEnemy;
        if (boss != null)
        {
            MessageWindowManager.Instance.ShowBossMessage("ビーム！");

            boss.StopMove();
            boss.ResetAttackTimer();

            // アニメーション
            boss.PlayAnimation("Beam");

            Debug.Log("ボスの「ビーム」攻撃！");
            boss.BeamAttack();
        }
    }

    public override void Update(EnemyBase enemy)
    {
    }

    public override void Exit(EnemyBase enemy)
    {
        BossEnemy boss = enemy as BossEnemy;
    }
}