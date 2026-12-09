
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class CailLogic : ICharacterLogic
{
    private Cail_Animation cailAnim;
    public Animator _animator;

    public SkillHitbox gungnirHitbox;       // 特殊技A
    public SkillHitbox yburnHitbox;         // 特殊技B
    public SkillHitbox normalAttackHitbox;  // 通常攻撃
    private PlayerStatus playerStatus;      // プレイヤーのステータス管理

    // 通常攻撃（3段コンボ）用変数
    private int comboStep = 0;              // 現在のコンボ段数（0: 未攻撃, 1: 1段目, 2: 2段目, 3: 3段目）
    private float lastAttackTime = 0f;      // 最後に攻撃した時間
    private float comboResetTime = 1.0f;    // コンボが途切れて1段目に戻るまでの猶予時間（秒）

    public void Initialize(CharacterAnimation anim)
    {
        cailAnim = anim as Cail_Animation;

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
                if (hb.gameObject.name == "Gungnir_Hitbox") gungnirHitbox = hb;
                if (hb.gameObject.name == "Yburn_Hitbox") yburnHitbox = hb;
                if (hb.gameObject.name == "Cail_Normal_Hitbox") normalAttackHitbox = hb;
            }
        }

    }

    // 通常攻撃の処理
    public void NormalAttack(NetworkCharacterController ncc)
    {
        if (Time.time - lastAttackTime > comboResetTime)
        {
            comboStep = 0;
        }

        lastAttackTime = Time.time;
        comboStep++;
        if (comboStep > 3) comboStep = 1;

        ncc.Move(new Vector3(0, 0, 0));

        // Triggerを鳴らすだけ
        if (_animator != null)
        {
            _animator.SetTrigger("Attack");
        }

        // 段数に応じた当たり判定を出す
        switch (comboStep)
        {
            case 1:
                Debug.Log("【通常攻撃 1段目】");
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(50, 0.12f, 0.2f);
                break;
            case 2:
                Debug.Log("【通常攻撃 2段目】");
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(70, 0.12f, 0.2f);
                break;
            case 3:
                Debug.Log("【通常攻撃 3段目フィニッシュ！】");
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(150, 0.2f, 0.3f);
                comboStep = 0;
                break;
        }

        _animator.SetBool("CanWalk", true);
    }

    // 特殊技Aの処理
    public void UniqueSkillA(NetworkCharacterController ncc)
    {
        cailAnim.GungnirPressed();
        ncc.Move(Vector3.zero);

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(3.0f);
        }

        // 特殊技の当たり判定を出す
        if (gungnirHitbox != null)
        {
            gungnirHitbox.TriggerSkillHitbox(1200, 3.0f, 0.3f);
        }
    }

    // 特殊技Bの処理
    public void UniqueSkillB(NetworkCharacterController ncc)
    {
        cailAnim.YburnPressed();

        ncc.Move(new Vector3(0, 0, 0));

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(4.5f);
        }

        // 特殊技の当たり判定を出す
        if (yburnHitbox != null)
        {
            yburnHitbox.TriggerSkillHitbox(1000, 4.5f, 0.3f);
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
