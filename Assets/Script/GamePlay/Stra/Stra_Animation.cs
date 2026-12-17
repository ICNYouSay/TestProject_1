using Fusion;
using UnityEngine;
using System.Collections;

public class Stra_Animation : CharacterAnimation
{
    private Animator anim;
    private NetworkCharacterController _ncc;
    private PlayerController playerController;

    private Coroutine resetCoroutine; // 保険用のタイマー

    void Start()
    {
        anim = GetComponent<Animator>();

        if (anim == null)
            anim = GetComponentInChildren<Animator>(true);

        _ncc = GetComponentInParent<NetworkCharacterController>();
        playerController = GetComponentInParent<PlayerController>();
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
            // 前回のTriggerが残っている場合に備えてリセット
            anim.ResetTrigger("Attack");

            // 通常攻撃アニメーション開始
            anim.SetTrigger("Attack");
        }
    }

    // 特殊技A：JudgmentRay
    public void PlayJudgmentRay()
    {
        MessageWindowManager.Instance.ShowPlayerMessage("ジャッジメント・レイ !", 6.5f);

        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
            anim.SetTrigger("JudgmentRay");
        }

        // 保険タイマー開始
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
    }

    // 特殊技B：GenerateNine
    public void PlayGenerateNine()
    {
        MessageWindowManager.Instance.ShowPlayerMessage("ジェネレイト・ナイン !", 9.5f);

        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
            anim.SetTrigger("GenerateNine");
        }

        // GenerateNineは9連撃で長めなので仮で4.5秒に設定
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(4.5f));
    }

    // 特殊技A終了時に呼び出す
    public void JudgmentRayFinished()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        Debug.Log("JudgmentRay 終了！");

        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }

    // 特殊技B終了時に呼び出す
    public void GenerateNineFinished()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        Debug.Log("GenerateNine 終了！");

        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }

    // 強制的に動けるように戻すタイマー
    private IEnumerator ForceResetWalk(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
        Debug.Log("【ストラ保険発動】時間経過で CanWalk を true に戻しました！");
    }
}