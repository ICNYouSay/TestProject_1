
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
        // 同じオブジェクトにあるBossEnemyを取得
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
        // FixedUpdateNetworkの実行確認
        if (!hasLoggedStart)
        {
            Debug.Log("[BossDriver] FixedUpdateNetwork実行！");
            hasLoggedStart = true;
        }

        // StateAuthorityを持つプレイヤーだけがAIを実行する
        if (!Object.HasStateAuthority)
            return;

        // StateAuthorityの確認
        if (!hasLoggedAuthority)
        {
            Debug.Log("[BossDriver] StateAuthority確認！");
            hasLoggedAuthority = true;
        }

        // BossEnemyが取得できていなければ再取得
        if (boss == null)
        {
            boss = GetComponent<BossEnemy>();

            if (boss == null)
                return;
        }

        // ボスのAIをネットワーク更新で実行
        boss.NetworkTick(Runner.DeltaTime);
    }
}
