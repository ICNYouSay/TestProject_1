
using Fusion;
using UnityEngine;

// カイル専用パッシブ「槍騎士の誇り」
public class CailPassive : NetworkBehaviour
{
    [Header("パッシブ設定")]
    [SerializeField] private float attackMultiplier = 1.2f;
    [SerializeField] private float buffDuration = 15.0f;

    // バフ終了時刻をネットワーク同期
    [Networked]
    private float AttackBuffEndTime { get; set; }

    // 現在バフが有効かどうか
    public bool IsAttackBuffActive
    {
        get
        {
            if (Runner == null)
                return false;

            return Runner.SimulationTime < AttackBuffEndTime;
        }
    }

    // ダメージ計算用の倍率
    public float GetDamageMultiplier()
    {
        return IsAttackBuffActive ? attackMultiplier : 1.0f;
    }

    // パッシブ発動
    public void ActivatePassive()
    {
        // StateAuthorityだけがバフを更新する
        if (Object == null || !Object.HasStateAuthority)
            return;

        // 効果時間を15秒に更新
        AttackBuffEndTime =
            (float)Runner.SimulationTime + buffDuration;

        Debug.Log(
            $"【カイルパッシブ】槍騎士の誇り発動！" +
            $"攻撃力{(attackMultiplier - 1.0f) * 100.0f:F0}%アップ！" +
            $"効果時間：{buffDuration}秒"
        );
    }
}
