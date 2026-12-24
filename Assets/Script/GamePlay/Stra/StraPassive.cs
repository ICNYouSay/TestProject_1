
using Fusion;
using UnityEngine;

// ƒXƒgƒ‰ê—pƒpƒbƒVƒuuX‚ç‚¹‚·‚¬‚½~“ñ•av
public class StraPassive : NetworkBehaviour
{
    // ƒSƒuƒŠƒ“Œ‚”j”‚ğƒlƒbƒgƒ[ƒN“¯Šú
    [Networked]
    public int GoblinKillCount { get; private set; }

    // Å‘åŒ‚”j”
    private const int MaxKillCount = 25;

    // 1‘Ì‚É‚Â‚«ã¸‚·‚éUŒ‚”{—¦
    private const float MultiplierPerKill = 0.02f;

    // ƒXƒgƒ‰–{l‚©‚Ç‚¤‚©Šm”F
    private bool IsStra()
    {
        PlayerStatus status = GetComponent<PlayerStatus>();

        if (status == null || status.CharacterData == null)
            return false;

        string characterName = status.CharacterData.characterName;

        return characterName == "ƒXƒgƒ‰" || characterName == "Stra";
    }

    // ƒSƒuƒŠƒ“Œ‚”j‚ğ“o˜^
    public void RegisterGoblinKill()
    {
        if (!IsStra())
            return;

        if (Object == null)
            return;

        // StateAuthority‚¾‚¯‚ªŒ‚”j”‚ğXV
        if (Object.HasStateAuthority)
        {
            AddGoblinKill();
        }
        else
        {
            RPC_RegisterGoblinKill();
        }
    }

    // StateAuthority‚ÉŒ‚”j”‚Ì‰ÁZ‚ğˆË—Š
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RegisterGoblinKill()
    {
        AddGoblinKill();
    }

    // ÀÛ‚ÌŒ‚”j”‰ÁZˆ—
    private void AddGoblinKill()
    {
        if (!Object.HasStateAuthority)
            return;

        if (GoblinKillCount >= MaxKillCount)
            return;

        GoblinKillCount++;

        Debug.Log(
            $"yƒXƒgƒ‰ƒpƒbƒVƒuzƒSƒuƒŠƒ“Œ‚”jI " +
            $"Œ‚”j”F{GoblinKillCount}/{MaxKillCount} " +
            $"UŒ‚—ÍF{GetDamageMultiplier():F2}”{"
        );
    }

    // UŒ‚”{—¦‚ğæ“¾
    public float GetDamageMultiplier()
    {
        if (!IsStra())
            return 1.0f;

        int killCount = Mathf.Min(GoblinKillCount, MaxKillCount);

        return 1.0f + killCount * MultiplierPerKill;
    }
}
