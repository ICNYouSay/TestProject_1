using Fusion;
using UnityEngine;
using UnityEngine.InputSystem.XR;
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

    public void TimeMagicPressed()
    {
        MessageWindowManager.Instance.ShowPlayerMessage("封印されし禁断の時魔法 !", 2.0f);

        Debug.Log("禁断の時魔法 発動！");
        _TimeMagicPressed = true;

        // 移動ロック
        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
        }

        // 保険タイマー開始
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
    }

    // 特殊技A終了時に呼び出す
    public void TimeMagicFinished()
    {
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
        MessageWindowManager.Instance.ShowPlayerMessage("解放されし希望の伝説 !", 2.0f);

        Debug.Log("希望の力 発動！");

        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
        }

        // 保険タイマー開始
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(ForceResetWalk(3.0f));
    }

    // 特殊技B終了時に呼び出す
    public void HopeFinished()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        Debug.Log("希望の力 終了！");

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
        _TimeMagicPressed = false;
        Debug.Log("【ラピカ保険発動】時間経過で CanWalk を true に戻しました！");
    }
}