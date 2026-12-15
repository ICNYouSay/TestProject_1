
using Fusion;
using UnityEngine;

// ボスのネットワーク処理を管理するクラス
[RequireComponent(typeof(NetworkObject))]
public class BossNetworkDriver : NetworkBehaviour
{
    // ボス本体
    private BossEnemy boss;

    // デバッグログの二重表示防止
    private bool hasLoggedStart = false;
    private bool hasLoggedAuthority = false;

    // 初期化
    private void Awake()
    {
        boss = GetComponent<BossEnemy>();

        if (boss == null)
        {
            Debug.LogError("[BossDriver] BossEnemyが見つかりません！");
        }
        else
        {
            Debug.Log("[BossDriver] BossEnemy取得成功！");
        }
    }

    // Fusionのネットワーク更新
    public override void FixedUpdateNetwork()
    {
        if (!hasLoggedStart)
        {
            Debug.Log("[BossDriver] FixedUpdateNetwork実行！");
            hasLoggedStart = true;
        }

        if (!Object.HasStateAuthority)
            return;

        if (!hasLoggedAuthority)
        {
            Debug.Log("[BossDriver] StateAuthority確認！");
            hasLoggedAuthority = true;
        }

        if (boss == null)
        {
            boss = GetComponent<BossEnemy>();

            if (boss == null)
                return;
        }

        boss.NetworkTick(Runner.DeltaTime);
    }

    //========================
    // プレイヤーからの攻撃要求
    //========================
    public void RequestPlayerDamage(
        int damage,
        bool isSkillAttack,
        NetworkObject attackerObject)
    {
        if (Object.HasStateAuthority)
        {
            ProcessPlayerDamage(damage, isSkillAttack, attackerObject);
        }
        else
        {
            RPC_RequestPlayerDamage(
                damage,
                isSkillAttack,
                attackerObject
            );
        }
    }

    // StateAuthorityにダメージ処理を依頼
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestPlayerDamage(
        int damage,
        bool isSkillAttack,
        NetworkObject attackerObject)
    {
        ProcessPlayerDamage(damage, isSkillAttack, attackerObject);
    }

    // 実際のダメージ処理
    private void ProcessPlayerDamage(
        int damage,
        bool isSkillAttack,
        NetworkObject attackerObject)
    {
        if (!Object.HasStateAuthority) return;

        if (boss == null)
        {
            boss = GetComponent<BossEnemy>();
        }

        if (boss == null || attackerObject == null)
            return;

        PlayerStatus attackerStatus =
            attackerObject.GetComponent<PlayerStatus>();

        if (attackerStatus == null)
        {
            Debug.LogWarning("[BossDriver] 攻撃者のPlayerStatusがありません！");
            return;
        }

        // パワーが0なら通常攻撃・特殊技ともに無効
        if (attackerStatus.Power <= 0)
        {
            Debug.Log($"【ボス攻撃無効】{attackerObject.name} のパワーが0です！");
            return;
        }

        // ボス側でダメージ処理を実行
        bool damageAccepted = boss.TakePlayerDamage(
            damage,
            isSkillAttack,
            attackerStatus
        );

        if (!damageAccepted)
            return;

        // 特殊技がボスに実際に命中した場合だけタイマーを更新
        if (isSkillAttack)
        {
            attackerStatus.NotifyUniqueSkillHit();
        }
    }
}
