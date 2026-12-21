using Fusion;
using UnityEngine;
using System.Collections;

public class Cail_Animation : CharacterAnimation
{
    private CharacterController controller;
    private Animator anim;
    private NetworkCharacterController _ncc;
    private PlayerController playerController;

    // キー入力判定用フラグ
    public bool _GungnirPressed;
    public bool _YburnPressed;

    private Coroutine resetCoroutine; // 保険用のタイマー

    void Start()
    {
        controller = GetComponentInParent<CharacterController>();
        anim = GetComponent<Animator>();
        _ncc = GetComponentInParent<NetworkCharacterController>();
        playerController = GetComponentInParent<PlayerController>();
    }

    private void Update()
    {
    }

    public void NormalAttacked()
    {
        anim.SetBool("CanWalk", true);
    }

    public void GungnirPressed()
    {
        if (anim.GetInteger("Gungnir") == 0)
        {
            anim.SetInteger("Gungnir", 1);
            anim.SetBool("CanWalk", false);
            Debug.Log("Gungnir=1");
            _GungnirPressed = true;

            // もしイベントが呼ばれなくても、指定秒数後には必ず動けるようにする（保険）
            if (resetCoroutine != null) StopCoroutine(resetCoroutine);
            resetCoroutine = StartCoroutine(ForceResetWalk(3.5f));
        }
    }

    public void GungnirJumped()
    {
        MessageWindowManager.Instance.ShowPlayerMessage("グングニル !", 2.0f);
        anim.SetInteger("Gungnir", 2);
        Debug.Log("Gungnir=2");
    }

    public void GungnirAttacked()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        anim.SetInteger("Gungnir", 0);
        anim.SetBool("CanWalk", true);
        Debug.Log("Gungnir=0");
        _GungnirPressed = false;
    }

    public void YburnPressed()
    {
        if (anim.GetInteger("Yburn") == 0)
        {
            anim.SetInteger("Yburn", 1);
            anim.SetBool("CanWalk", false);
            Debug.Log("Yburn=1");
            _YburnPressed = true;

            // もしイベントが呼ばれなくても、指定秒数後には必ず動けるようにする（保険）
            if (resetCoroutine != null) StopCoroutine(resetCoroutine);
            resetCoroutine = StartCoroutine(ForceResetWalk(5.0f));
        }
    }

    public void YburnJumped()
    {
        MessageWindowManager.Instance.ShowPlayerMessage("パワーオブワイバーン !", 2.0f);
        anim.SetInteger("Yburn", 2);
        Debug.Log("Yburn=2");
    }

    public void YburnAttacked()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        anim.SetInteger("Yburn", 0);
        anim.SetBool("CanWalk", true);
        Debug.Log("Yburn=0");
        _YburnPressed = false;
    }

    // 強制的に動けるように戻すタイマー
    private IEnumerator ForceResetWalk(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (anim != null)
        {
            anim.SetInteger("Gungnir", 0);
            anim.SetInteger("Yburn", 0);
            anim.SetBool("CanWalk", true);
        }
        _GungnirPressed = false;
        _YburnPressed = false;
        Debug.Log("【カイル保険発動】時間経過で CanWalk を true に戻しました！");
    }
}