using UnityEngine;

// クロー攻撃
public class ClawState : EnemyState
{
    public override void Enter(EnemyBase enemy)
    {
        BossEnemy boss = enemy as BossEnemy;
        if (boss != null)
        {
            MessageWindowManager.Instance.ShowBossMessage("爪攻撃！");

            boss.StopMove();
            boss.ResetAttackTimer();

            // アニメーション
            if (boss.IsPhase2)
                boss.PlayAnimation("StandClaw");
            else
                boss.PlayAnimation("Claw");

            Debug.Log("ボスの爪攻撃！");
            boss.ClawAttack();
        }
    }

    public override void Update(EnemyBase enemy)
    {
    }

    public override void Exit(EnemyBase enemy)
    {
    }
}