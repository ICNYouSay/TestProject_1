
using Fusion;
using UnityEngine;

public class StraLogic : ICharacterLogic
{
    private Stra_Animation straAnim;
    public Animator _animator;

    public SkillHitbox JudgmentRayHitbox;   // 特殊技A
    public SkillHitbox GenerateNine_Hitbox;  // 特殊技B
    public SkillHitbox normalAttackHitbox;   // 通常攻撃
    private PlayerStatus playerStatus;       // プレイヤーのステータス管理

    private PlayerController playerController;

    // 通常攻撃（3段コンボ）用変数
    private int comboStep = 0;
    private float lastAttackTime = 0f;
    private float comboResetTime = 1.0f;
    private float nextAttackTime = 0f;       // 次に攻撃できる時間（連打によるズレ防止）

    public void Initialize(CharacterAnimation anim)
    {
        straAnim = anim as Stra_Animation;

        // アニメーションがついているモデルの子供からSkillHitboxを自動取得する
        if (anim != null)
        {
            playerStatus = anim.transform.root.GetComponent<PlayerStatus>();
            playerController = anim.transform.root.GetComponent<PlayerController>();

            _animator = anim.GetComponent<Animator>();

            if (_animator == null)
                _animator = anim.GetComponentInChildren<Animator>();

            if (_animator == null)
                _animator = anim.transform.root.GetComponentInChildren<Animator>();

            // ヒットボックス
            SkillHitbox[] hitboxes = anim.transform.root.GetComponentsInChildren<SkillHitbox>(true);

            foreach (var hb in hitboxes)
            {
                if (hb.gameObject.name == "Normal_Hitbox")
                    normalAttackHitbox = hb;

                if (hb.gameObject.name == "JudgmentRay_Hitbox")
                    JudgmentRayHitbox = hb;

                if (hb.gameObject.name == "GenerateNine_Hitbox")
                    GenerateNine_Hitbox = hb;
            }
        }
    }

    // 通常攻撃（3段コンボ）
    public void NormalAttack(NetworkCharacterController ncc)
    {
        // まだ前の攻撃の硬直中なら入力を無視する
        if (Time.time < nextAttackTime)
        {
            return;
        }

        // 一定時間攻撃しなければコンボをリセット
        if (Time.time - lastAttackTime > comboResetTime)
        {
            comboStep = 0;
        }

        lastAttackTime = Time.time;
        comboStep++;

        if (comboStep > 3)
            comboStep = 1;

        ncc.Move(Vector3.zero);

        // 段数に応じたアニメーションと当たり判定を直接再生する
        switch (comboStep)
        {
            case 1:
                Debug.Log("【ストラ通常 1段目】");
                if (_animator != null) _animator.Play("NormalAttack1", 0, 0f);
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(50, 0.05f, 0.15f);
                nextAttackTime = Time.time + 0.2f; // 1段目の硬直
                break;

            case 2:
                Debug.Log("【ストラ通常 2段目】");
                if (_animator != null) _animator.Play("NormalAttack2", 0, 0f);
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(70, 0.3f, 0.2f);
                nextAttackTime = Time.time + 0.3f; // 2段目の硬直
                break;

            case 3:
                Debug.Log("【ストラ通常 3段目フィニッシュ！】");
                if (_animator != null) _animator.Play("NormalAttack3", 0, 0f);
                if (normalAttackHitbox != null) normalAttackHitbox.TriggerHitbox(100, 0.3f, 0.25f);
                nextAttackTime = Time.time + 0.8f; // 3段目終わりの硬直
                comboStep = 0;
                break;
        }

        if (_animator != null)
        {
            _animator.SetBool("CanWalk", true);
        }

        // 何段目の攻撃かをネットワークに通知
        int playedComboStep = comboStep == 0 ? 3 : comboStep;
        playerController?.NotifyStraNormalAttackAnimation(playedComboStep);
    }

    // 特殊技A：JudgmentRay（1ヒット）
    public void UniqueSkillA(NetworkCharacterController ncc)
    {
        Debug.Log("【ストラ特殊技A：JudgmentRay】");

        ncc.Move(Vector3.zero);

        // 特殊技Aのアニメーション
        if (straAnim != null)
        {
            straAnim.PlayJudgmentRay();
        }

        // 特殊技発動中の無敵
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(7.0f);
        }

        // 1回だけダメージを与える
        if (JudgmentRayHitbox != null)
        {
            JudgmentRayHitbox.TriggerSkillHitbox(1100, 7.0f, 1.0f);
        }
    }

    // 特殊技B：GenerateNine（9ヒット）
    public void UniqueSkillB(NetworkCharacterController ncc)
    {
        Debug.Log("【ストラ特殊技B：GenerateNine】");

        ncc.Move(Vector3.zero);

        // 特殊技Bのアニメーション
        if (straAnim != null)
        {
            straAnim.PlayGenerateNine();
        }

        // 特殊技発動から終了まで無敵（約10秒）
        if (playerStatus != null)
        {
            playerStatus.SetInvincible(10.0f);
        }

        // 9連撃の当たり判定
        if (GenerateNine_Hitbox != null)
        {
            GenerateNine_Hitbox.TriggerStraGenerateNine
            (
                200,    // 1ヒットあたりのダメージ
                3.0f,   // 最初の攻撃までの待ち時間
                1.0f,   // 前半6発の間隔
                1.0f,   // 6発目の後の待機時間
                0.25f,  // 最後の3発の間隔
                0.08f   // 1発ごとの判定時間
            );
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
