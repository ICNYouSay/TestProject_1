
using Fusion;
using UnityEngine;

public class Stra_Animation : CharacterAnimation
{
    private Animator anim;
    private NetworkCharacterController _ncc;

    void Start()
    {
        anim = GetComponent<Animator>();

        if (anim == null)
            anim = GetComponentInChildren<Animator>(true);

        _ncc = GetComponentInParent<NetworkCharacterController>();
    }

    // 通常攻撃
    public void NormalAttacked()
    {
        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }

    // 通常攻撃アニメーション
    public void PlayNormalAttack(int comboStep)
    {
        if (anim != null)
        {
            // 現在のコンボ段階をAnimatorに渡す
            anim.SetInteger("ComboStep", comboStep);

            // 前回のTriggerが残っている場合に備えてリセット
            anim.ResetTrigger("Attack");

            // 通常攻撃アニメーション開始
            anim.SetTrigger("Attack");
        }
    }

    // 特殊技A：JudgmentRay
    public void PlayJudgmentRay()
    {
        if (anim != null)
        {
            anim.SetTrigger("JudgmentRay");
        }
    }

    // 特殊技B：GenerateNine
    public void PlayGenerateNine()
    {
        if (anim != null)
        {
            anim.SetTrigger("GenerateNine");
        }
    }
}
