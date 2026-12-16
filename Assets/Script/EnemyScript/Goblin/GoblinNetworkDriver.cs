
using UnityEngine;
using Fusion;

[RequireComponent(typeof(NetworkObject))]
public class GoblinNetworkDriver : NetworkBehaviour
{
    private GoblinEnemy goblin;

    private bool awakeLogged;
    private bool tickLogged;
    private bool authorityLogged;

    private void Awake()
    {
        goblin = GetComponent<GoblinEnemy>();

        Debug.Log(
            $"[GoblinDriver] Awake! " +
            $"GoblinEnemy={(goblin != null ? "あり" : "なし")}"
        );

        awakeLogged = true;
    }

    public override void FixedUpdateNetwork()
    {
        if (!tickLogged)
        {
            Debug.Log(
                $"[GoblinDriver] FixedUpdateNetwork実行！ " +
                $"StateAuthority={Object.HasStateAuthority}"
            );

            tickLogged = true;
        }

        if (!Object.HasStateAuthority)
            return;

        if (!authorityLogged)
        {
            Debug.Log("[GoblinDriver] StateAuthority確認！");
            authorityLogged = true;
        }

        if (goblin == null)
            goblin = GetComponent<GoblinEnemy>();

        if (goblin == null)
        {
            Debug.LogError("[GoblinDriver] GoblinEnemyが見つかりません！");
            return;
        }

        goblin.NetworkTick(Runner.DeltaTime);
    }

    //=================================
    // プレイヤーからのダメージ要求
    //=================================

    public void RequestPlayerDamage(int damage, NetworkObject attackerObject)
    {
        if (attackerObject == null)
            return;

        if (Object.HasStateAuthority)
        {
            ProcessPlayerDamage(damage, attackerObject);
        }
        else
        {
            RPC_RequestPlayerDamage(damage, attackerObject);
        }
    }

    // StateAuthorityにダメージ処理を依頼
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestPlayerDamage(
        int damage,
        NetworkObject attackerObject)
    {
        ProcessPlayerDamage(damage, attackerObject);
    }

    // 実際のダメージ処理
    private void ProcessPlayerDamage(
        int damage,
        NetworkObject attackerObject)
    {
        if (!Object.HasStateAuthority)
            return;

        if (damage <= 0 || attackerObject == null)
            return;

        if (goblin == null)
            goblin = GetComponent<GoblinEnemy>();

        if (goblin == null)
        {
            Debug.LogError("[GoblinDriver] GoblinEnemyが見つかりません！");
            return;
        }

        PlayerStatus attackerStatus =
            attackerObject.GetComponent<PlayerStatus>();

        if (attackerStatus == null)
        {
            Debug.LogWarning("[GoblinDriver] 攻撃者のPlayerStatusがありません！");
            return;
        }

        Debug.Log(
            $"【ゴブリン被弾要求】攻撃者：{attackerObject.name} / ダメージ：{damage}"
        );

        goblin.TakeDamage(damage, attackerStatus);
    }
}
