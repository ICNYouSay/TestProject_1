
using Fusion;
using UnityEngine;

public class Michael_Animation : CharacterAnimation
{
    private CharacterController controller;
    private Animator anim;
    private NetworkCharacterController _ncc;

    // キー入力判定用フラグ
    public bool _StraightPressed;
    public bool _KOStarPunchPressed;

    void Start()
    {
        controller = GetComponentInParent<CharacterController>();
        anim = GetComponent<Animator>();
        _ncc = GetComponentInParent<NetworkCharacterController>();
    }

    private void Update()
    {
    }

    public void StraightPressed()
    {
        Debug.Log("G.O.ストレート発動！");
        anim.SetBool("CanWalk", false);
        _StraightPressed = true;
    }

    public void StraightFinished()
    {
        Debug.Log("【確認】StraightFinishedが呼ばれた！");

        anim.SetBool("CanWalk", true);
        _StraightPressed = false;

        Debug.Log("【確認】CanWalk = " + anim.GetBool("CanWalk"));
    }

    public void KOStarPunchPressed()
    {
        Debug.Log("K.O.スターパンチ発動！");
        _KOStarPunchPressed = true;

        // Animator側のトリガーを引く
        if (anim != null)
        {
            anim.SetTrigger("KOStarPunch");
        }
    }

    public void KOStarPunchFinished()
    {
        anim.SetBool("CanWalk", true);
        _KOStarPunchPressed = false;

        Debug.Log("K.O.スターパンチ終了！ CanWalk = " + anim.GetBool("CanWalk"));
    }

}
