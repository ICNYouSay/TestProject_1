
using Fusion;
using UnityEngine;
using UnityEngine.Serialization;

// 敵のステータスを管理するクラス
public class EnemyStatus : NetworkBehaviour
{
    [Header("最大HP")]
    [FormerlySerializedAs("maxHP")]
    [SerializeField]
    private float initialMaxHP = 500;

    [Header("基礎防御力")]
    [SerializeField]
    private float baseDefence = 10;

    [Header("基礎攻撃力")]
    [SerializeField]
    private float baseAttack = 20;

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

    [Networked]
    public float MaxHP { get; private set; }

    [Networked]
    public float CurrentHP { get; private set; }

    public event System.Action<float> OnDamage;

    //========================
    // バフ込みの攻撃力
    //========================
    public float AttackPower
    {
        get
        {
            if (buffManager == null)
                return baseAttack;

            return baseAttack + buffManager.GetAttackBuff();
        }
    }

    //========================
    // バフ込みの防御力
    //========================
    public float Defence
    {
        get
        {
            if (buffManager == null)
                return baseDefence;

            return baseDefence + buffManager.GetDefenceBuff();
        }
    }

    //--------------------
    // 初期化
    //--------------------
    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            MaxHP = initialMaxHP;
            CurrentHP = MaxHP;

            Debug.Log(
                $"【敵初期化】{gameObject.name} HPを満タン（{MaxHP}）に設定しました！"
            );
        }
    }

    //--------------------
    // 更新
    //--------------------
    public override void FixedUpdateNetwork()
    {
        base.FixedUpdateNetwork();
    }

    //--------------------
    // ダメージ処理
    //--------------------
    public void TakeDamage(float damage)
    {
        if (!Object.HasStateAuthority)
            return;

        if (IsDead())
            return;

        // バフ込み防御力を使用
        float finalDamage = Mathf.Max(0, damage - Defence);

        CurrentHP -= finalDamage;

        if (CurrentHP < 0)
        {
            CurrentHP = 0;
        }

        Debug.Log(
            $"【敵被弾】{finalDamage} ダメージ！ 残りHP：{CurrentHP}"
        );

        OnDamage?.Invoke(finalDamage);
    }

    //--------------------
    // 強制死亡（防御力を無視）
    //--------------------
    public void ForceDeath()
    {
        if (Object == null || !Object.HasStateAuthority)
            return;

        if (IsDead())
            return;

        CurrentHP = 0;

        Debug.Log(
            $"【敵強制死亡】{gameObject.name} HPを0にしました。"
        );

        OnDamage?.Invoke(0);
    }

    //--------------------
    // 回復
    //--------------------
    public void Heal(float healAmount)
    {
        if (!Object.HasStateAuthority)
            return;

        if (IsDead())
            return;

        CurrentHP += healAmount;

        if (CurrentHP > MaxHP)
        {
            CurrentHP = MaxHP;
        }
    }

    //--------------------
    // 死亡判定
    //--------------------
    public bool IsDead()
    {
        return CurrentHP <= 0;
    }

    //--------------------
    // Getter
    //--------------------
    public float GivePower => givePower;

    public float Experience => experience;
}
