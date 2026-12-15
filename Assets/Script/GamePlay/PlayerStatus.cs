
using Fusion;
using UnityEngine;
using System.Collections;

//プレイヤーのステータスを管理するクラス
public class PlayerStatus : NetworkBehaviour
{
    [Header("キャラクターデータ")]
    [SerializeField]
    private CharacterData characterData;

    [Header("バフマネージャー")]
    [SerializeField]
    private BuffManager buffManager;

    [Header("アビリティ一覧を保管してるSO")]
    [SerializeField]
    private AbilityList abilityList;

    [Header("無敵フラグ")]
    public bool isInvincible = false;
    private Coroutine invincibleCoroutine;

    //=================================
    //ネットワーク同期するステータス
    //=================================

    //最大HP
    [Networked]
    public float maxHP { get; private set; }

    //現在HP
    [Networked]
    public float currentHP { get; private set; }

    //攻撃力
    [Networked]
    public float baseAttack { get; private set; }

    public float Attack
    {
        get
        {
            float attack = baseAttack;

            if (attack == 0 && characterData != null)
            {
                attack = characterData.atk;
            }

            return attack + buffManager.GetAttackBuff();
        }
    }

    // 防御力
    [Networked]
    public float baseDefence { get; private set; }

    public float Defence
    {
        get
        {
            return baseDefence + buffManager.GetDefenceBuff();
        }
    }

    //========================
    // パワー
    //========================

    //現在のパワー
    [Networked]
    public float Power { get; private set; }

    //パワーの最大値
    private const float MaxPower = 10000f;

    [Header("特殊技パワーリセット設定")]
    [SerializeField]
    [Min(0.1f)]
    private float powerResetDelay = 10.0f;

    //特殊技の発動中に保留する数
    [Networked]
    private int PendingUniqueSkillCount { get; set; }

    //最後に特殊技がボスへ命中してからのタイマー
    [Networked]
    private TickTimer PowerResetTimer { get; set; }

    //--------------------
    // パワーを加算する処理
    //--------------------
    public void AddPower(float amount)
    {
        if (Object.HasStateAuthority)
        {
            ApplyPower(amount);
        }
        else
        {
            RPC_AddPower(amount);
        }
    }

    // StateAuthorityにパワー加算を依頼
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_AddPower(float amount)
    {
        ApplyPower(amount);
    }

    // 実際にパワーを加算
    private void ApplyPower(float amount)
    {
        Power = Mathf.Clamp(Power + amount, 0f, MaxPower);

        Debug.Log($"【パワー獲得】{gameObject.name} 現在のパワー：{Power}");
    }

    //--------------------
    // パワーを設定する処理
    //--------------------
    public void SetPower(float amount)
    {
        if (!Object.HasStateAuthority) return;

        Power = Mathf.Clamp(amount, 0f, MaxPower);

        if (Power <= 0)
        {
            PowerResetTimer = TickTimer.None;
        }

        Debug.Log($"【パワー設定】{gameObject.name} 現在のパワー：{Power}");
    }

    //========================
    // 特殊技の発動開始通知
    //========================
    public void BeginUniqueSkill()
    {
        if (Object == null) return;

        if (Object.HasStateAuthority)
        {
            ApplyBeginUniqueSkill();
        }
        else
        {
            RPC_BeginUniqueSkill();
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_BeginUniqueSkill()
    {
        ApplyBeginUniqueSkill();
    }

    private void ApplyBeginUniqueSkill()
    {
        PendingUniqueSkillCount++;

        Debug.Log($"【特殊技開始】{gameObject.name} 保留数：{PendingUniqueSkillCount}");
    }

    //========================
    // 特殊技の終了通知
    //========================
    public void EndUniqueSkill()
    {
        if (Object == null) return;

        if (Object.HasStateAuthority)
        {
            ApplyEndUniqueSkill();
        }
        else
        {
            RPC_EndUniqueSkill();
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_EndUniqueSkill()
    {
        ApplyEndUniqueSkill();
    }

    private void ApplyEndUniqueSkill()
    {
        PendingUniqueSkillCount = Mathf.Max(0, PendingUniqueSkillCount - 1);

        Debug.Log($"【特殊技終了】{gameObject.name} 保留数：{PendingUniqueSkillCount}");
    }

    //========================
    // 特殊技がボスに命中した通知
    //========================
    public void NotifyUniqueSkillHit()
    {
        if (Object == null) return;

        if (Object.HasStateAuthority)
        {
            ApplyUniqueSkillHit();
        }
        else
        {
            RPC_NotifyUniqueSkillHit();
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_NotifyUniqueSkillHit()
    {
        ApplyUniqueSkillHit();
    }

    private void ApplyUniqueSkillHit()
    {
        if (Power <= 0) return;

        // 命中するたびにタイマーを最初からやり直す
        PowerResetTimer = TickTimer.CreateFromSeconds(
            Runner,
            powerResetDelay
        );

        Debug.Log($"【特殊技命中】{gameObject.name} パワーリセットまで {powerResetDelay} 秒");
    }

    //========================
    // パワーリセットのネットワーク更新
    //========================
    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        if (Power <= 0) return;

        // 特殊技が発動中ならリセットを保留する
        if (PendingUniqueSkillCount > 0) return;

        // タイマーが終了していなければ何もしない
        if (!PowerResetTimer.Expired(Runner)) return;

        // パワーを0にする
        Power = 0;

        PowerResetTimer = TickTimer.None;

        Debug.Log($"【パワーリセット】{gameObject.name} のパワーが0になりました！");
    }

    //========================
    // キャラクターデータから初期化
    //========================
    public void Initialize(CharacterData data)
    {
        characterData = data;

        int abi_hp = 0;
        int abi_atk = 0;
        int abi_def = 0;

        for (int i = 0; i < GameData.EquippedAbilities.Length; i++)
        {
            if (GameData.EquippedAbilities[i] != -1)
            {
                abi_hp += abilityList.abilities[GameData.EquippedAbilities[i]].hp;
                abi_atk += abilityList.abilities[GameData.EquippedAbilities[i]].atk;
                abi_def += abilityList.abilities[GameData.EquippedAbilities[i]].def;
            }
        }

        if (Object.HasStateAuthority)
        {
            maxHP = abi_hp * data.hp;
            currentHP = maxHP;

            baseAttack = abi_atk * data.atk;
            baseDefence = abi_def * data.def;

            Power = 0;
            PendingUniqueSkillCount = 0;
            PowerResetTimer = TickTimer.None;
        }

        Debug.Log(data.name + "の最大体力は" + maxHP);
        Debug.Log(data.name + "の現在体力は" + currentHP);
        Debug.Log(data.name + "の攻撃力は" + baseAttack);
        Debug.Log(data.name + "の防御力は" + baseDefence);
    }

    //========================
    // キャラクター固有ステータスから初期化
    //========================
    public void InitializeBaseStatus(CharacterData data)
    {
        characterData = data;

        if (Object.HasStateAuthority)
        {
            maxHP = data.hp;
            currentHP = maxHP;

            baseAttack = data.atk;
            baseDefence = data.def;

            Power = 0;
            PendingUniqueSkillCount = 0;
            PowerResetTimer = TickTimer.None;
        }

        Debug.Log(data.characterName + "の最大体力は" + maxHP);
        Debug.Log(data.characterName + "の現在体力は" + currentHP);
        Debug.Log(data.characterName + "の攻撃力は" + baseAttack);
        Debug.Log(data.characterName + "の防御力は" + baseDefence);
    }

    public void Update()
    {
        //Debug.Log("現在の体力 = " + currentHP);
    }

    //--------------------
    // HPを減らす処理
    //--------------------
    public void TakeDamage(float damage)
    {
        if (!Object.HasStateAuthority) return;

        if (isInvincible)
        {
            Debug.Log("無敵状態でダメージを防いだ");
            return;
        }

        float finalDamage = Mathf.Max(1, damage - Defence);

        currentHP -= finalDamage;

        Debug.Log("現在の体力 = " + currentHP);

        if (currentHP <= 0)
        {
            currentHP = 0;
        }
    }

    //========================
    // 回復処理
    //========================
    public void Heal(float healAmount)
    {
        if (!Object.HasStateAuthority) return;

        currentHP += healAmount;

        if (currentHP > maxHP)
        {
            currentHP = maxHP;
        }
    }

    //========================
    // 死亡判定
    //========================
    public bool IsDead()
    {
        return currentHP <= 0;
    }

    //========================
    // 一定時間無敵にする処理
    //========================
    public void SetInvincible(float duration)
    {
        if (invincibleCoroutine != null)
        {
            StopCoroutine(invincibleCoroutine);
        }

        invincibleCoroutine = StartCoroutine(InvincibleCoroutine(duration));
    }

    private IEnumerator InvincibleCoroutine(float duration)
    {
        isInvincible = true;

        Debug.Log("無敵状態開始");

        yield return new WaitForSeconds(duration);

        isInvincible = false;
        invincibleCoroutine = null;

        Debug.Log("無敵状態終了");
    }

    //========================
    // CharacterData取得
    //========================
    public CharacterData CharacterData => characterData;
}
