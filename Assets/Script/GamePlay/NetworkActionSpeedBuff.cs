
using Fusion;
using UnityEngine;

// 行動速度バフのネットワーク同期を管理するクラス
public class NetworkActionSpeedBuff : NetworkBehaviour
{
    // 行動速度の倍率を同期
    [Networked] private float ActionSpeedMultiplier { get; set; }

    // バフの効果時間をネットワーク上で管理
    [Networked] private TickTimer ActionSpeedTimer { get; set; }

    private PlayerController playerController;
    private float lastAppliedMultiplier = -1f;

    public override void Spawned()
    {
        playerController = GetComponent<PlayerController>();

        // 初期状態を反映
        ApplyCurrentBuff();
    }

    // ネットワーク同期された値を各クライアントに反映
    public override void Render()
    {
        ApplyCurrentBuff();
    }

    // 行動速度バフを適用する要求
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ApplyActionSpeedBuff(float duration, float multiplier)
    {
        if (!Object.HasStateAuthority) return;

        // バフ倍率と効果時間を設定
        ActionSpeedMultiplier = Mathf.Max(1.0f, multiplier);
        ActionSpeedTimer = TickTimer.CreateFromSeconds(Runner, duration);
    }

    // 現在のバフ状態をPlayerControllerに反映
    private void ApplyCurrentBuff()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (playerController == null) return;

        // タイマーが動作中で、まだ期限切れでなければバフ中
        bool isBuffActive =
            ActionSpeedTimer.IsRunning &&
            !ActionSpeedTimer.Expired(Runner);

        float multiplier = isBuffActive ? ActionSpeedMultiplier : 1.0f;

        // 前回と同じ倍率なら処理しない
        if (Mathf.Approximately(lastAppliedMultiplier, multiplier)) return;

        playerController.SetActionSpeedMultiplier(multiplier);
        lastAppliedMultiplier = multiplier;
    }
}
