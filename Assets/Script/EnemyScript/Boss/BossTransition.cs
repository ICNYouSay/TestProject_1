
using UnityEngine;

// ボスの状態遷移を管理するクラス
public class BossTransition : IEnemyTransition
{
    public EnemyState CheckTransition(EnemyBase enemy, EnemyState currentState)
    {
        BossEnemy boss = enemy as BossEnemy;
        if (boss == null) return null;

        // 死亡状態ならどんな状態からでも一瞬でBossDyingStateへ移行する
        if (boss.IsDead())
        {
            return boss.BossDyingState;
        }

        // 待機状態のとき
        if (currentState is IdleState)
        {
            //Debug.Log("[BossTransition] IdleStateを実行中");

            if (boss.CanSeePlayer())
            {
                //Debug.Log("[BossTransition] プレイヤーを認識しました。");

                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    float dist = Vector3.Distance(boss.transform.position, player.transform.position);

                    //Debug.Log($"[BossTransition] プレイヤーとの距離={dist} / 攻撃範囲={boss.AttackRange}");

                    // 攻撃範囲よりも遠ければ追いかける
                    if (dist > boss.AttackRange)
                    {
                        //Debug.Log("[BossTransition] 攻撃範囲外。Chase()を呼び出します。");

                        boss.Chase();
                        return null;
                    }
                    else
                    {
                        //Debug.Log("[BossTransition] 攻撃範囲内。移動を停止します。");

                        // 攻撃範囲内に入ったら移動を止める
                        boss.StopMove();

                        // 確率で攻撃を変更
                        float randomValue = Random.value;

                        // 第2形態かどうかで攻撃の確率を変化させる
                        if (boss.IsPhase2)
                        {
                            if (randomValue < 0.30f)
                            {
                                return boss.ClawState;   // 30% クロー
                            }
                            else if (randomValue < 0.55f)
                            {
                                return boss.ShotState;   // 25% シュート
                            }
                            else if (randomValue < 0.80f)
                            {
                                return boss.BeamState;   // 25% ビーム
                            }
                            else
                            {
                                return boss.RushState;   // 20% 突進攻撃
                            }
                        }
                        else
                        {
                            // 第1形態の確率分岐
                            if (randomValue < 0.2f)
                            {
                                return boss.BiteState;   // 20% かみつき
                            }
                            else if (randomValue < 0.4f)
                            {
                                return boss.ClawState;   // 20% クロー
                            }
                            else if (randomValue < 0.6f)
                            {
                                return boss.TailState;   // 20% しっぽ
                            }
                            else if (randomValue < 0.8f)
                            {
                                return boss.BreathState; // 20% ブレス攻撃
                            }
                            else
                            {
                                return boss.RushState;   // 20% 突進攻撃
                            }
                        }

                    }
                }
                else
                {
                    //Debug.LogWarning("[BossTransition] Playerタグのオブジェクトが見つかりません！");
                }
            }
            else
            {
                // Debug.Log("[BossTransition] プレイヤーを認識できません。移動を停止します。");
                boss.StopMove();
            }
        }

        // かみつき攻撃が終わったとき
        if (currentState is BiteState)
        {
            if (boss.IsAttackFinished())
            {
                return boss.IdleState;
            }
        }
        // クロー攻撃が終わったとき
        if (currentState is ClawState)
        {
            if (boss.IsAttackFinished())
            {
                return boss.IdleState;
            }
        }
        // しっぽ回転攻撃が終わったとき
        if (currentState is TailState)
        {
            if (boss.IsAttackFinished())
            {
                return boss.IdleState;
            }
        }
        // ブレス攻撃が終わったとき
        if (currentState is BreathState)
        {
            if (boss.IsAttackFinished())
            {
                return boss.IdleState;
            }
        }
        // 突進攻撃が終わったとき
        if (currentState is RushState)
        {
            if (boss.IsAttackFinished())
            {
                return boss.IdleState;
            }
        }
        // Shot攻撃が終わったとき
        if (currentState is ShotState)
        {
            if (boss.IsAttackFinished())
            {
                return boss.IdleState;
            }
        }
        // ビーム攻撃が終わったとき
        if (currentState is BeamState)
        {
            if (boss.IsAttackFinished())
            {
                return boss.IdleState;
            }
        }
        return null;
    }
}
