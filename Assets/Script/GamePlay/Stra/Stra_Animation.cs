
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
        CacheReferences();
    }

    private void CacheReferences()
    {
        if (anim == null)
        {
            anim = GetComponent<Animator>();

            if (anim == null)
                anim = GetComponentInChildren<Animator>(true);
        }

        if (_ncc == null)
            _ncc = GetComponentInParent<NetworkCharacterController>();

        if (playerController == null)
            playerController = GetComponentInParent<PlayerController>();
    }

    // 通常攻撃
    public void NormalAttacked()
    {
        CacheReferences();

        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }

    // 通常攻撃アニメーション
    public void PlayNormalAttack(int comboStep)
    {
        CacheReferences();

        if (anim != null)
        {
            // 前回のTriggerが残っている場合に備えてリセット
            anim.ResetTrigger("Attack");

            // 通常攻撃アニメーション開始
            anim.SetTrigger("Attack");
        }
    }

    // 他プレイヤー側の通常攻撃アニメーション
    public void ApplyNetworkNormalAttack(int comboStep)
    {
        CacheReferences();

        if (anim == null)
            return;

        // 3段コンボの該当するアニメーションを再生
        switch (comboStep)
        {
            case 1:
                anim.Play("NormalAttack1", 0, 0f);
                break;

            case 2:
                anim.Play("NormalAttack2", 0, 0f);
                break;

            case 3:
                anim.Play("NormalAttack3", 0, 0f);
                break;
        }
    }

    // 特殊技A：JudgmentRay
    public void PlayJudgmentRay()
    {
        CacheReferences();

        // 自分の画面だけメッセージを表示
        if (playerController != null && playerController.IsLocalPlayer)
        {
            MessageWindowManager.Instance.ShowPlayerMessage("ジャッジメント・レイ !", 6.5f);
        }

        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
            anim.ResetTrigger("JudgmentRay");
            anim.SetTrigger("JudgmentRay");
        }

        // ネットワークに特殊技Aを通知
        playerController?.NotifyStraSkillAnimation(1);

        // 保険タイマー開始
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
    }

    // 特殊技B：GenerateNine
    public void PlayGenerateNine()
    {
        CacheReferences();

        // 自分の画面だけメッセージを表示
        if (playerController != null && playerController.IsLocalPlayer)
        {
            MessageWindowManager.Instance.ShowPlayerMessage("ジェネレイト・ナイン !", 9.5f);
        }

        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
            anim.ResetTrigger("GenerateNine");
            anim.SetTrigger("GenerateNine");
        }

        // ネットワークに特殊技Bを通知
        playerController?.NotifyStraSkillAnimation(2);

        // GenerateNineは9連撃で長めなので仮で4.5秒に設定
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(4.5f));
    }

    // 他プレイヤー側のスキルアニメーション
    public void ApplyNetworkSkillState(int state)
    {
        CacheReferences();

        if (anim == null)
            return;

        switch (state)
        {
            case 1:
                anim.SetBool("CanWalk", false);
                anim.ResetTrigger("JudgmentRay");
                anim.SetTrigger("JudgmentRay");

                if (resetCoroutine != null) StopCoroutine(resetCoroutine);
                resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
                break;

            case 2:
                anim.SetBool("CanWalk", false);
                anim.ResetTrigger("GenerateNine");
                anim.SetTrigger("GenerateNine");

                if (resetCoroutine != null) StopCoroutine(resetCoroutine);
                resetCoroutine = StartCoroutine(ForceResetWalk(4.5f));
                break;
        }
    }

    // 特殊技A終了時に呼び出す
    public void JudgmentRayFinished()
    {
        CacheReferences();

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
        CacheReferences();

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
