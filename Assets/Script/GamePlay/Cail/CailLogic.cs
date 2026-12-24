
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

    private PlayerController playerController;

    // 通常攻撃（3段コンボ）用変数
    private int comboStep = 0;              // 現在のコンボ段数（0: 未攻撃, 1: 1段目, 2: 2段目, 3: 3段目）
    private float lastAttackTime = 0f;      // 最後に攻撃した時間
    private float comboResetTime = 1.2f;    // コンボが途切れて1段目に戻るまでの猶予時間（秒）
    private float nextAttackTime = 0f;      // 次に攻撃できる時間（連打によるズレ防止）

    public void Initialize(CharacterAnimation anim)
    {
        cailAnim = anim as Cail_Animation;

        // アニメーションがついているモデルの子供からSkillHitboxを自動取得する
        if (anim != null)
        {
            playerStatus = anim.transform.root.GetComponent<PlayerStatus>();
            playerController = anim.transform.root.GetComponent<PlayerController>();

            _animator = anim.GetComponent<Animator>();
            if (_animator == null) _animator = anim.GetComponentInChildren<Animator>();
            if (_animator == null) _animator = anim.transform.root.GetComponentInChildren<Animator>();

            // ヒットボックス
            SkillHitbox[] hitboxes =
                anim.transform.root.GetComponentsInChildren<SkillHitbox>(true);

            foreach (var hb in hitboxes)
            {
                if (hb.gameObject.name == "Gungnir_Hitbox") gungnirHitbox = hb;
                if (hb.gameObject.name == "Yburn_Hitbox") yburnHitbox = hb;
                if (hb.gameObject.name == "Cail_Normal_Hitbox") normalAttackHitbox = hb;
            }

            // カイルのパッシブ対象スキルを設定
            if (gungnirHitbox != null)
                gungnirHitbox.SetCailPassiveEligible(true);

            if (yburnHitbox != null)
                yburnHitbox.SetCailPassiveEligible(true);
        }
    }

    // 通常攻撃の処理
    public void NormalAttack(NetworkCharacterController ncc)
    {
        // まだ前の攻撃の硬直中なら入力を無視する（連打で3連撃以上出る・アニメとズレるのを防止）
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

        // 通常攻撃アニメーションの再生
        if (_animator != null)
        {
            _animator.ResetTrigger("Attack");
            _animator.SetTrigger("Attack");

            Debug.Log("【Cail】Attack Trigger送信");
        }
        else
        {
            Debug.LogError("【Cail】Animatorが取得できていません！");
        }

        // 段数に応じた当たり判定と硬直時間を出す
        switch (comboStep)
        {
            case 1:
                Debug.Log("【通常攻撃 1段目】");

                if (normalAttackHitbox != null)
                    normalAttackHitbox.TriggerHitbox(50, 0.2f, 0.2f);

                nextAttackTime = Time.time + 0.15f;
                break;

            case 2:
                Debug.Log("【通常攻撃 2段目】");

                if (normalAttackHitbox != null)
                    normalAttackHitbox.TriggerHitbox(70, 0.2f, 0.2f);

                nextAttackTime = Time.time + 0.15f;
                break;

            case 3:
                Debug.Log("【通常攻撃 3段目フィニッシュ！】");

                if (normalAttackHitbox != null)
                    normalAttackHitbox.TriggerHitbox(150, 0.3f, 0.3f);

                nextAttackTime = Time.time + 0.5f;
                comboStep = 0;
                break;
        }

        if (_animator != null)
        {
            _animator.SetBool("CanWalk", true);
        }

        // ネットワーク上の他プレイヤーにも攻撃を通知
        playerController?.NotifyNormalAttackAnimation();
    }

    // 特殊技Aの処理
    public void UniqueSkillA(NetworkCharacterController ncc)
    {
        cailAnim.GungnirPressed();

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
