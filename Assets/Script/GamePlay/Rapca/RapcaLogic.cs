
using Fusion;
using UnityEngine;

public class RapcaLogic : ICharacterLogic
{
    private Rapca_Animation RapcaAnim;
    public Animator _animator;

    public SkillHitbox timemagicHitbox;    // 特殊技A
    public SkillHitbox skillBHitbox;       // 特殊技B
    public SkillHitbox normalAttackHitbox; // 通常攻撃
    private PlayerStatus playerStatus;     // プレイヤーのステータス管理

    private PlayerController playerController;

    // 通常攻撃（3段コンボ）用変数
    private int comboStep = 0;
    private float lastAttackTime = 0f;
    private float comboResetTime = 1.0f;
    private float nextAttackTime = 0f;     // 次に攻撃できる時間（連打によるズレ防止）

    // コンボごとのダメージ用変数
    private int currentAttackDamage = 50;

    public void Initialize(CharacterAnimation anim)
    {
        RapcaAnim = anim as Rapca_Animation;

        // アニメーションがついているモデルの子供からSkillHitboxを自動取得する
        if (anim != null)
        {
            playerController = anim.transform.root.GetComponent<PlayerController>();

            _animator = anim.GetComponent<Animator>();
            if (_animator == null) _animator = anim.GetComponentInChildren<Animator>();
            if (_animator == null) _animator = anim.transform.root.GetComponentInChildren<Animator>();

            // ヒットボックス
            SkillHitbox[] hitboxes = anim.transform.root.GetComponentsInChildren<SkillHitbox>(true);

            foreach (var hb in hitboxes)
            {
                if (hb.gameObject.name == "Rapca_Timemagic_Hitbox") timemagicHitbox = hb;
                if (hb.gameObject.name == "Rapca_SkillB_Hitbox") skillBHitbox = hb;
                if (hb.gameObject.name == "Rapca_Normal_Hitbox") normalAttackHitbox = hb;
            }
        }

        // プレイヤーのステータス管理を取得
        if (anim != null)
        {
            playerStatus = anim.transform.root.GetComponent<PlayerStatus>();
        }
    }

    // 通常攻撃の処理
    public void NormalAttack(NetworkCharacterController ncc)
    {
        // まだ前の攻撃の硬直中なら入力を無視する
        if (Time.time < nextAttackTime)
        {
            return;
        }

        if (Time.time - lastAttackTime > comboResetTime)
        {
            comboStep = 0;
        }

        lastAttackTime = Time.time;
        comboStep++;
        if (comboStep > 3) comboStep = 1;

        ncc.Move(new Vector3(0, 0, 0));

        // AnimatorのAttackトリガーを引く（余分なTriggerをリセットしてからSet）
        if (_animator != null)
        {
            _animator.ResetTrigger("Attack");
            _animator.SetTrigger("Attack");
        }

        // 再生した段数を保存（3段目ではcomboStepを0に戻すため）
        int playedComboStep = comboStep;

        // 段数に応じたアニメーションと当たり判定を直接再生する
        switch (comboStep)
        {
            case 1:
                Debug.Log("【ラピカ通常 1段目】");
                if (_animator != null) _animator.Play("NormalAttack1", 0, 0f);
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(50, 0.1f, 0.15f);
                nextAttackTime = Time.time + 0.7f;
                break;

            case 2:
                Debug.Log("【ラピカ通常 2段目】");
                if (_animator != null) _animator.Play("NormalAttack2", 0, 0f);
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(70, 0.15f, 0.2f);
                nextAttackTime = Time.time + 0.8f;
                break;

            case 3:
                Debug.Log("【ラピカ通常 3段目フィニッシュ！】");
                if (_animator != null) _animator.Play("NormalAttack3", 0, 0f);
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(100, 0.2f, 0.25f);
                nextAttackTime = Time.time + 0.8f;
                comboStep = 0;
                break;
        }

        if (_animator != null)
        {
            _animator.SetBool("CanWalk", true);
        }

        // 通常攻撃の段数をネットワークに通知
        playerController?.NotifyRapcaNormalAttackAnimation(playedComboStep);
    }

    // 特殊技Aの処理
    public void UniqueSkillA(NetworkCharacterController ncc)
    {
        ncc.Move(new Vector3(0, 0, 0));
        RapcaAnim.TimeMagicPressed();

        // Animatorのトリガーを引く
        if (_animator != null)
        {
            _animator.SetTrigger("TimeMagic");
        }

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(3.0f);
        }

        // 特殊技の当たり判定を出す
        if (timemagicHitbox != null)
        {
            timemagicHitbox.TriggerSkillHitbox(800, 3.0f, 1.0f);
        }
    }

    // 特殊技Bの処理
    public void UniqueSkillB(NetworkCharacterController ncc)
    {
        // 発動中は移動を止める
        ncc.Move(Vector3.zero);

        // 移動ロック開始
        RapcaAnim.HopePressed();

        // Animatorのトリガーを引く
        if (_animator != null)
        {
            _animator.SetTrigger("Hope");
        }

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(5.0f);
        }

        // 味方全員に攻撃力アップのバフを付与
        ApplyPowerBuffToAllPlayers();
    }

    // 味方全員に攻撃力アップ・行動速度アップのバフを付与する
    private void ApplyPowerBuffToAllPlayers()
    {
        // Playerタグが付いているオブジェクトをすべて取得
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject player in players)
        {
            // プレイヤーのステータスを取得
            PlayerStatus status = player.GetComponent<PlayerStatus>();

            // バフマネージャーを取得
            BuffManager buffManager = player.GetComponent<BuffManager>();

            // 必要なコンポーネントがなければスキップ
            if (status == null || buffManager == null)
            {
                Debug.LogWarning("【ラピカ支援】PlayerStatusまたはBuffManagerが見つかりません！");
                continue;
            }

            // キャラクター固有の攻撃力を取得
            if (status.CharacterData == null)
            {
                Debug.LogWarning("【ラピカ支援】CharacterDataが見つかりません！");
                continue;
            }

            // 基礎攻撃力の30%分を計算
            float attackBonus = status.CharacterData.atk * 0.3f;

            // 20秒間の攻撃力アップバフを追加
            Buff buff = new Buff
            {
                attack = attackBonus,
                duration = 20.0f
            };

            // バフを追加
            buffManager.AddBuff(buff);

            // ネットワーク同期された行動速度バフを取得
            NetworkActionSpeedBuff networkBuff =
                player.GetComponent<NetworkActionSpeedBuff>();

            if (networkBuff != null)
            {
                // State Authorityに20秒間・2倍速の適用を要求
                networkBuff.RPC_ApplyActionSpeedBuff(20.0f, 2.0f);
            }
            else
            {
                Debug.LogWarning("【ラピカ支援】NetworkActionSpeedBuffが見つかりません！");
            }

            Debug.Log($"【ラピカ支援】攻撃力アップ！ +{attackBonus} / 20秒");
        }
    }

    public void Move(NetworkCharacterController ncc, Vector3 inputVector)
    {
        ncc.Move(inputVector);
    }

    public void Destroy()
    {
    }
}
