
using Fusion;
using UnityEngine;
using System.Collections;

public class Michael_Animation : CharacterAnimation
{
    private CharacterController controller;
    private Animator anim;
    private NetworkCharacterController _ncc;
    private PlayerController playerController;

    public bool _StraightPressed;
    public bool _KOStarPunchPressed;

    private Coroutine resetCoroutine;

    void Start()
    {
        controller = GetComponentInParent<CharacterController>();
        anim = GetComponent<Animator>();
        _ncc = GetComponentInParent<NetworkCharacterController>();
        playerController = GetComponentInParent<PlayerController>();
    }

    public void StraightPressed()
    {
        MessageWindowManager.Instance.ShowPlayerMessage("G.O.ストレート !", 3.0f);

        Debug.Log("G.O.ストレート ！");
        anim.SetBool("CanWalk", false);
        _StraightPressed = true;

        // ネットワーク上の他プレイヤーにも発動を通知
        playerController?.NotifyMichaelSkillAnimation(1);

        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(1.5f));
    }

    public void StraightFinished()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);

        anim.SetBool("CanWalk", true);
        _StraightPressed = false;

        // ネットワーク上の他プレイヤーにも終了を通知
        playerController?.NotifyMichaelSkillAnimation(0);

        Debug.Log("【確認】CanWalk = " + anim.GetBool("CanWalk"));
    }

    public void KOStarPunchPressed()
    {
        MessageWindowManager.Instance.ShowPlayerMessage("K.O.スターパンチ !", 3.5f);

        Debug.Log("K.O.スターパンチ発動！");
        anim.SetBool("CanWalk", false);
        _KOStarPunchPressed = true;

        if (anim != null)
        {
            anim.SetTrigger("KOStarPunch");
        }

        // ネットワーク上の他プレイヤーにも発動を通知
        playerController?.NotifyMichaelSkillAnimation(2);

        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.5f));
    }

    public void KOStarPunchFinished()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);

        anim.SetBool("CanWalk", true);
        _KOStarPunchPressed = false;

        // ネットワーク上の他プレイヤーにも終了を通知
        playerController?.NotifyMichaelSkillAnimation(0);

        Debug.Log("K.O.スターパンチ終了！ CanWalk = " + anim.GetBool("CanWalk"));
    }

    // ネットワーク経由で受け取ったスキル状態をAnimatorに反映
    public void ApplyNetworkSkillState(int state)
    {
        if (anim == null)
            return;

        switch (state)
        {
            case 0:
                anim.SetBool("CanWalk", true);
                _StraightPressed = false;
                _KOStarPunchPressed = false;
                break;

            case 1:
                anim.ResetTrigger("GOStraight");
                anim.SetBool("CanWalk", false);
                anim.SetTrigger("GOStraight");

                _StraightPressed = true;
                _KOStarPunchPressed = false;
                break;

            case 2:
                anim.ResetTrigger("KOStarPunch");
                anim.SetBool("CanWalk", false);
                anim.SetTrigger("KOStarPunch");

                _StraightPressed = false;
                _KOStarPunchPressed = true;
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

        _StraightPressed = false;
        _KOStarPunchPressed = false;

        // タイマーによる強制終了もネットワークに通知
        playerController?.NotifyMichaelSkillAnimation(0);

        Debug.Log("【保険発動】時間経過で CanWalk を true に戻しました！");
    }
}
