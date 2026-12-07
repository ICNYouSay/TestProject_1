
using Fusion;
using UnityEngine;

public class Stra_Animation : CharacterAnimation
{
    private Animator anim;
    private NetworkCharacterController _ncc;

    void Start()
    {
        anim = GetComponent<Animator>();
        _ncc = GetComponentInParent<NetworkCharacterController>();
    }

    // ’ÊíUŒ‚
    public void NormalAttacked()
    {
        if (anim != null)
        {
            anim.SetBool("CanWalk", true);
        }
    }

    // ’ÊíUŒ‚ƒAƒjƒ[ƒVƒ‡ƒ“
    public void PlayNormalAttack()
    {
        if (anim != null)
        {
            anim.SetTrigger("Attack");
        }
    }

    // “Áê‹ZAFJudgmentRay
    public void PlayJudgmentRay()
    {
        if (anim != null)
        {
            anim.SetTrigger("JudgmentRay");
        }
    }

    // “Áê‹ZBFGenerateNine
    public void PlayGenerateNine()
    {
        if (anim != null)
        {
            anim.SetTrigger("GenerateNine");
        }
    }
}
