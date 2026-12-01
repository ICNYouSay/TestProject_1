using Fusion;
using UnityEngine;

public class StraLogic : ICharacterLogic
{
    private Stra_Animation straAnim;
    public Animator _animator;

    public SkillHitbox skillAHitbox;        // 特殊技A
    public SkillHitbox skillBHitbox;        // 特殊技B
    public SkillHitbox normalAttackHitbox;  // 通常攻撃
    private PlayerStatus playerStatus;     // プレイヤーのステータス管理

    public void Initialize(CharacterAnimation anim)
    {
        straAnim = anim as Stra_Animation;

        // アニメーションがついているモデルの子供からSkillHitboxを自動取得する
        if (anim != null)
        {
            _animator = anim.GetComponent<Animator>();
            if (_animator == null) _animator = anim.GetComponentInChildren<Animator>();
            if (_animator == null) _animator = anim.transform.root.GetComponentInChildren<Animator>();

            // ヒットボックス
            SkillHitbox[] hitboxes = anim.transform.root.GetComponentsInChildren<SkillHitbox>(true);

            foreach (var hb in hitboxes)
            {
                if (hb.gameObject.name == "Stra_Normal_Hitbox") normalAttackHitbox = hb;
                if (hb.gameObject.name == "Stra_SkillA_Hitbox") skillAHitbox = hb;
            }
        }
    }

    // 通常攻撃の処理
    public void NormalAttack(NetworkCharacterController ncc)
    {
        Debug.Log("【ストラ通常攻撃】");
        ncc.Move(new Vector3(0, 0, 0));

        if (_animator != null)
        {
            _animator.SetTrigger("Attack");
        }

        if (normalAttackHitbox != null)
        {
            normalAttackHitbox.TriggerHitbox(50, 0.1f, 0.2f);
        }
    }

    // 特殊技Aの処理
    public void UniqueSkillA(NetworkCharacterController ncc)
    {
        Debug.Log("【ストラ特殊技A】");
        ncc.Move(new Vector3(0, 0, 0));

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(3.0f);
        }

        // 特殊技の当たり判定を出す
        if (skillAHitbox != null)
        {
            skillAHitbox.TriggerHitbox(100, 0.2f, 0.3f);
        }
    }

    // 特殊技Bの処理
    public void UniqueSkillB(NetworkCharacterController ncc)
    {
        Debug.Log("【ストラ特殊技B】");
    }

    public void Move(NetworkCharacterController ncc, Vector3 inputVector)
    {
        ncc.Move(inputVector);
    }

    public void Destroy()
    {
    }
}