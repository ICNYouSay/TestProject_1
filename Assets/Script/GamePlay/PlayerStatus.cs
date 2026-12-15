
using Fusion;
using UnityEngine;
using UnityEngine.Rendering.VirtualTexturing;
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
    private Coroutine invincibleCoroutine; // プレイヤーが無敵かどうか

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
            // 基礎攻撃力が0の場合はキャラ固有の攻撃力を使用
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
            Rpc_AddPower(amount);
        }
    }

    // StateAuthorityにパワー加算を依頼
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void Rpc_AddPower(float amount)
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
        // StateAuthority以外は変更できない
        if (!Object.HasStateAuthority) return;

        Power = Mathf.Clamp(amount, 0f, MaxPower);

        Debug.Log($"【パワー設定】{gameObject.name} 現在のパワー：{Power}");
    }

    //========================
    // キャラクターデータから初期化
    //========================
    public void Initialize(CharacterData data)
    {
        //キャラクターデータを取得
        characterData = data;

        int abi_hp = 0;
        int abi_atk = 0;
        int abi_def = 0;

        //最大体力をデータから取得(現在HPも設定)
        for (int i = 0; i < GameData.EquippedAbilities.Length; i++)
        {
            if (GameData.EquippedAbilities[i] != -1)
            {
                abi_hp += abilityList.abilities[GameData.EquippedAbilities[i]].hp;
                abi_atk += abilityList.abilities[GameData.EquippedAbilities[i]].atk;
                abi_def += abilityList.abilities[GameData.EquippedAbilities[i]].def;
            }
        }

        // ネットワークステータスの初期化はStateAuthorityのみ
        if (Object.HasStateAuthority)
        {
            maxHP = abi_hp * data.hp;
            currentHP = maxHP;

            //攻撃力/防御力をデータから取得
            baseAttack = abi_atk * data.atk;
            baseDefence = abi_def * data.def;

            //パワーを初期化
            Power = 0;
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
        // キャラクターデータを取得
        characterData = data;

        // ネットワークステータスの初期化はStateAuthorityのみ
        if (Object.HasStateAuthority)
        {
            // キャラクター固有のステータスを設定
            maxHP = data.hp;
            currentHP = maxHP;

            baseAttack = data.atk;
            baseDefence = data.def;

            //パワーを初期化
            Power = 0;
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
        // StateAuthority以外は変更できない
        if (!Object.HasStateAuthority) return;

        // 無敵状態ならダメージを一切受け付けない
        if (isInvincible)
        {
            Debug.Log("無敵状態でダメージを防いだ");
            return;
        }

        // 最低1ダメージ保証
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
        // StateAuthority以外は変更できない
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
        // すでに無敵時間の処理が動いていたら停止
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
