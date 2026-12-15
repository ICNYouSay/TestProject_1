
using UnityEngine;
using Fusion;

// ボス専用のステータス
[RequireComponent(typeof(NetworkObject))]
public class BossStatus : NetworkBehaviour
{
    [Header("最大HP")]
    [SerializeField]
    private float initialMaxHP = 500000;

    [Header("基礎防御力")]
    [SerializeField]
    private float baseDefence = 20;

    [Header("基礎攻撃力")]
    [SerializeField]
    private float baseAttack = 50;

    [Header("譲渡パワー量")]
    [SerializeField]
    private float givePower = 5;

    [Header("経験値")]
    [SerializeField]
    private float experience = 50;

    [Header("バフマネージャー")]
    [SerializeField]
    public BuffManager buffManager;

    //=================================
    // ネットワーク同期するHP
    //=================================

    // 最大HP
    [Networked]
    public float MaxHP { get; private set; }

    // 現在HP
    [Networked]
    public float CurrentHP { get; private set; }

    public event System.Action<float> OnDamage;

    // バフ込みの攻撃力
    public float AttackPower
    {
        get
        {
            if (buffManager == null)
                return baseAttack;

            return baseAttack + buffManager.GetAttackBuff();
        }
    }

    // バフ込みの防御力
    public float Defence
    {
        get
        {
            if (buffManager == null)
                return baseDefence;

            return baseDefence + buffManager.GetDefenceBuff();
        }
    }

    //=================================
    // 初期化
    //=================================

    public override void Spawned()
    {
        // StateAuthority側だけでHPを初期化する
        if (Object.HasStateAuthority)
        {
            MaxHP = initialMaxHP;
            CurrentHP = MaxHP;

            Debug.Log($"【ボス初期化】HPを満タン（{MaxHP}）に設定しました！");
        }
    }

    //=================================
    // ダメージ処理
    //=================================

    public void TakeDamage(float damage)
    {
        // StateAuthority以外ではHPを変更しない
        if (!Object.HasStateAuthority) return;

        // バフ込み防御力を使用
        float finalDamage = Mathf.Max(0, damage - Defence);

        CurrentHP -= finalDamage;

        if (CurrentHP < 0)
        {
            CurrentHP = 0;
        }

        Debug.Log($"【ボス被弾】{finalDamage} ダメージを受けた！ 残りHP: {CurrentHP}");

        OnDamage?.Invoke(finalDamage);
    }

    //=================================
    // 死亡判定
    //=================================

    public bool IsDead()
    {
        return CurrentHP <= 0;
    }

    //=================================
    // その他のステータス取得
    //=================================

    public float GivePower => givePower;
    public float Experience => experience;
}
