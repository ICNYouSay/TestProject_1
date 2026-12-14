using Fusion;
using UnityEngine;
using UnityEngine.InputSystem.XR;

public class Rapca_Animation : CharacterAnimation
{
    private CharacterController controller;
    private Animator anim;
    private NetworkCharacterController _ncc;

    // キー入力判定用フラグ
    public bool _TimeMagicPressed;

    void Start()
    {
        controller = GetComponentInParent<CharacterController>();
        anim = GetComponent<Animator>();
        _ncc = GetComponentInParent<NetworkCharacterController>();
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
        Debug.Log("禁断の時魔法 発動！");
        _TimeMagicPressed = true;

        // 移動ロック
        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
        }
    }

    // 特殊技A終了時に呼び出す
    public void TimeMagicFinished()
    {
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
        Debug.Log("希望の力 発動！");

        if (anim != null)
        {
            anim.SetBool("CanWalk", false);
        }
    }

    // 特殊技B終了時に呼び出す
    public void HopeFinished()
    {
        Debug.Log("希望の力 終了！");

        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }
}