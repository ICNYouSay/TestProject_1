
using Fusion;
using UnityEngine;

// ボス攻撃の予測表示を管理するクラス
[RequireComponent(typeof(NetworkObject))]
public class BossAttackWarning : NetworkBehaviour
{
    [Header("しっぽ攻撃の予測表示")]
    [SerializeField] private MeshRenderer tailWarningRenderer;

    [Header("点滅設定")]
    [Tooltip("警告表示中の最低透明度")]
    [Range(0f, 1f)]
    [SerializeField] private float minAlpha = 0.15f;

    [Tooltip("警告表示中の最高透明度")]
    [Range(0f, 1f)]
    [SerializeField] private float maxAlpha = 0.5f;

    [Tooltip("点滅速度")]
    [SerializeField] private float blinkSpeed = 4f;

    [Tooltip("攻撃直前に点滅を速くする倍率")]
    [SerializeField] private float fastBlinkMultiplier = 3f;

    // 予測表示の終了タイマー（全プレイヤーに同期）
    [Networked]
    private TickTimer TailWarningTimer { get; set; }

    private MaterialPropertyBlock propertyBlock;
    private Color originalColor = Color.white;

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            TailWarningTimer = TickTimer.None;
        }

        propertyBlock = new MaterialPropertyBlock();

        if (tailWarningRenderer != null)
        {
            tailWarningRenderer.enabled = false;

            Material mat = tailWarningRenderer.sharedMaterial;

            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor"))
                    originalColor = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    originalColor = mat.GetColor("_Color");
            }
        }
    }

    // StateAuthorityから呼び出す
    public void ShowTailWarning(float duration)
    {
        if (!Object.HasStateAuthority)
            return;

        if (duration <= 0)
            return;

        TailWarningTimer =
            TickTimer.CreateFromSeconds(Runner, duration);

        Debug.Log("【攻撃予測】しっぽ攻撃の範囲を表示！");
    }

    // 全プレイヤーの画面で表示状態を更新
    public override void Render()
    {
        if (tailWarningRenderer == null)
            return;

        bool shouldShow =
            !TailWarningTimer.ExpiredOrNotRunning(Runner);

        if (!shouldShow)
        {
            tailWarningRenderer.enabled = false;
            return;
        }

        tailWarningRenderer.enabled = true;

        // 残り時間を取得
        float remainingTime =
            TailWarningTimer.RemainingTime(Runner) ?? 0f;

        // 攻撃が近づくほど点滅を速くする
        float speedMultiplier =
            remainingTime < 0.5f
            ? fastBlinkMultiplier
            : 1f;

        float blink =
            Mathf.PingPong(
                Time.time * blinkSpeed * speedMultiplier,
                1f
            );

        // 透明度を変化させる
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, blink);

        Color warningColor = originalColor;
        warningColor.a = alpha;

        tailWarningRenderer.GetPropertyBlock(propertyBlock);

        Material mat = tailWarningRenderer.sharedMaterial;

        if (mat != null)
        {
            if (mat.HasProperty("_BaseColor"))
                propertyBlock.SetColor("_BaseColor", warningColor);
            else if (mat.HasProperty("_Color"))
                propertyBlock.SetColor("_Color", warningColor);
        }

        tailWarningRenderer.SetPropertyBlock(propertyBlock);
    }
}
