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

    private Coroutine resetCoroutine; // 保険用のタイマー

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

        // もしイベントが呼ばれなくても1.5秒後には必ず動けるようにする（保険）
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(1.5f));
    }

    public void StraightFinished()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        anim.SetBool("CanWalk", true);
        _StraightPressed = false;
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

        // もしイベントが呼ばれなくても、3.5秒後には必ず動けるようにする（保険）
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.5f));
    }

    public void KOStarPunchFinished()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        anim.SetBool("CanWalk", true);
        _KOStarPunchPressed = false;
        Debug.Log("K.O.スターパンチ終了！ CanWalk = " + anim.GetBool("CanWalk"));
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
        Debug.Log("【保険発動】時間経過で CanWalk を true に戻しました！");
    }
}