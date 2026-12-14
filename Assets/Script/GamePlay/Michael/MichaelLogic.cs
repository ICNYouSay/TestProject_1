using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class MichaelLogic : ICharacterLogic
{
    private Michael_Animation MichaelAnim;
    public Animator _animator;

    // マイケル用のヒットボックス
    public SkillHitbox straightHitbox;     // 特殊技A
    public SkillHitbox kostarpunchHitbox;  // 特殊技B
    public SkillHitbox normalAttackHitbox; // 通常攻撃
    private PlayerStatus playerStatus;     // プレイヤーのステータス管理

    // マイケル用の通常攻撃（2段コンボ）変数
    private int comboStep = 0;
    private float lastAttackTime = 0f;
    private float comboResetTime = 1.0f;
    private float nextAttackTime = 0f;     // 次に攻撃できる時間（連打によるズレ防止）

    public void Initialize(CharacterAnimation anim)
    {
        MichaelAnim = anim as Michael_Animation;

        // アニメーションがついているモデルの子供からSkillHitboxを自動取得する
        if (anim != null)
        {
            playerStatus = anim.transform.root.GetComponent<PlayerStatus>();

            _animator = anim.GetComponent<Animator>();
            if (_animator == null) _animator = anim.GetComponentInChildren<Animator>();
            if (_animator == null) _animator = anim.transform.root.GetComponentInChildren<Animator>();

            // ヒットボックス
            SkillHitbox[] hitboxes = anim.transform.root.GetComponentsInChildren<SkillHitbox>(true);

            foreach (var hb in hitboxes)
            {
                if (hb.gameObject.name == "Michael_Normal_Hitbox") normalAttackHitbox = hb;
                if (hb.gameObject.name == "Michael_Straight_Hitbox") straightHitbox = hb;
                if (hb.gameObject.name == "Michael_KOStarPunch_Hitbox") kostarpunchHitbox = hb;
            }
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
        if (comboStep > 2) comboStep = 1; // 2段でループ

        ncc.Move(new Vector3(0, 0, 0));

        // AnimatorのAttackトリガーを引く（余分なTriggerをリセットしてからSet）
        if (_animator != null)
        {
            _animator.ResetTrigger("Attack");
            _animator.SetTrigger("Attack");
        }

        // 段数に応じた当たり判定と硬直時間を出す
        switch (comboStep)
        {
            case 1:
                Debug.Log("【マイケル通常 1段目】");
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(60, 0.1f, 0.15f);
                nextAttackTime = Time.time + 0.25f; // 1段目の硬直時間
                break;
            case 2:
                Debug.Log("【マイケル通常 2段目フィニッシュ！】");
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(90, 0.1f, 0.25f);
                nextAttackTime = Time.time + 0.7f;  // 2段目終わりの硬直時間
                comboStep = 0;
                break;
        }
    }

    // 特殊技Aの処理
    public void UniqueSkillA(NetworkCharacterController ncc)
    {
        Debug.Log("【マイケル特殊技】G.O.ストレート！");

        MichaelAnim.StraightPressed();
        ncc.Move(new Vector3(0, 0, 0));

        // Animator側の「GOStraight」トリガーを引く
        if (_animator != null)
        {
            _animator.SetTrigger("GOStraight");
        }

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(3.0f);
        }

        // 特殊技の当たり判定を出す
        if (straightHitbox != null)
        {
            straightHitbox.TriggerSkillHitbox(600, 2.75f, 0.4f);
        }
    }

    // 特殊技Bの処理
    public void UniqueSkillB(NetworkCharacterController ncc)
    {
        Debug.Log("【マイケル特殊技】K.O.スターパンチ！");

        // MichaelAnim 経由で発動させる
        if (MichaelAnim != null)
        {
            MichaelAnim.KOStarPunchPressed();
        }

        ncc.Move(new Vector3(0, 0, 0));

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(3.0f);
        }

        // 特殊技の当たり判定を出す
        if (kostarpunchHitbox != null)
        {
            kostarpunchHitbox.TriggerSkillHitbox(1200, 3.0f, 0.5f);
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