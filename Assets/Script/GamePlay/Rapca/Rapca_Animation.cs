
using Fusion;
using UnityEngine;
using System.Collections;

public class Rapca_Animation : CharacterAnimation
{
    private CharacterController controller;
    private Animator anim;
    private NetworkCharacterController _ncc;
    private PlayerController playerController;

    // キー入力判定用フラグ
    public bool _TimeMagicPressed;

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

        if (controller == null)
            controller = GetComponentInParent<CharacterController>();

        if (_ncc == null)
            _ncc = GetComponentInParent<NetworkCharacterController>();

        if (playerController == null)
            playerController = GetComponentInParent<PlayerController>();
    }

    private void Update()
    {
    }

    public void NormalAttacked()
    {
        CacheReferences();

        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }

    // 他プレイヤー側の通常攻撃アニメーション
    public void ApplyNetworkNormalAttack(int comboStep)
    {
        CacheReferences();

        if (anim == null)
            return;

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

    public void TimeMagicPressed()
    {
        CacheReferences();

        // 自分の画面だけメッセージを表示
        if (playerController != null && playerController.IsLocalPlayer)
        {
            MessageWindowManager.Instance.ShowPlayerMessage("封印されし禁断の時魔法 !", 2.0f);
        }

        Debug.Log("禁断の時魔法 発動！");
        _TimeMagicPressed = true;

        // 移動ロック
        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
        }

        // ネットワークに特殊技Aを通知
        playerController?.NotifyRapcaSkillAnimation(1);

        // 保険タイマー開始
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
    }

    // 特殊技A終了時に呼び出す
    public void TimeMagicFinished()
    {
        CacheReferences();

        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        Debug.Log("禁断の時魔法 終了！");

        _TimeMagicPressed = false;

        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }

    // 特殊技B発動時に呼び出す
    public void HopePressed()
    {
        CacheReferences();

        // 自分の画面だけメッセージを表示
        if (playerController != null && playerController.IsLocalPlayer)
        {
            MessageWindowManager.Instance.ShowPlayerMessage("解放されし希望の伝説 !", 2.0f);
        }

        Debug.Log("希望の力 発動！");

        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
        }

        // ネットワークに特殊技Bを通知
        playerController?.NotifyRapcaSkillAnimation(2);

        // 保険タイマー開始
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
    }

    // 特殊技B終了時に呼び出す
    public void HopeFinished()
    {
        CacheReferences();

        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        Debug.Log("希望の力 終了！");

        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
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
                anim.ResetTrigger("TimeMagic");
                anim.SetTrigger("TimeMagic");

                _TimeMagicPressed = true;

                if (resetCoroutine != null) StopCoroutine(resetCoroutine);
                resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
                break;

            case 2:
                anim.SetBool("CanWalk", false);
                anim.ResetTrigger("Hope");
                anim.SetTrigger("Hope");

                if (resetCoroutine != null) StopCoroutine(resetCoroutine);
                resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
                break;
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

        _TimeMagicPressed = false;

        Debug.Log("【ラピカ保険発動】時間経過で CanWalk を true に戻しました！");
    }
}
