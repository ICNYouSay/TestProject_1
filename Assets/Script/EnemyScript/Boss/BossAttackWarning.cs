
using Fusion;
using UnityEngine;

// ボス攻撃の予測表示を管理するクラス
[RequireComponent(typeof(NetworkObject))]
public class BossAttackWarning : NetworkBehaviour
{
    [Header("攻撃予測表示")]
    [SerializeField] private MeshRenderer tailWarningRenderer;
    [SerializeField] private MeshRenderer biteWarningRenderer;
    [SerializeField] private MeshRenderer clawWarningRenderer;
    [SerializeField] private MeshRenderer breathWarningRenderer;
    [SerializeField] private MeshRenderer shotWarningRenderer;
    [SerializeField] private MeshRenderer beamWarningRenderer;
    [SerializeField] private MeshRenderer rushWarningRenderer;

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

    [Header("攻撃直前と判定する時間")]
    [SerializeField] private float fastBlinkTime = 0.5f;

    // 各攻撃の予測表示終了タイマー（全プレイヤーに同期）
    [Networked] private TickTimer TailWarningTimer { get; set; }
    [Networked] private TickTimer BiteWarningTimer { get; set; }
    [Networked] private TickTimer ClawWarningTimer { get; set; }
    [Networked] private TickTimer BreathWarningTimer { get; set; }
    [Networked] private TickTimer ShotWarningTimer { get; set; }
    [Networked] private TickTimer BeamWarningTimer { get; set; }
    [Networked] private TickTimer RushWarningTimer { get; set; }

    private MaterialPropertyBlock propertyBlock;

    private Color tailColor = Color.white;
    private Color biteColor = Color.white;
    private Color clawColor = Color.white;
    private Color breathColor = Color.white;
    private Color shotColor = Color.white;
    private Color beamColor = Color.white;
    private Color rushColor = Color.white;

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            TailWarningTimer = TickTimer.None;
            BiteWarningTimer = TickTimer.None;
            ClawWarningTimer = TickTimer.None;
            BreathWarningTimer = TickTimer.None;
            ShotWarningTimer = TickTimer.None;
            BeamWarningTimer = TickTimer.None;
            RushWarningTimer = TickTimer.None;
        }

        propertyBlock = new MaterialPropertyBlock();

        InitializeRenderer(tailWarningRenderer, ref tailColor);
        InitializeRenderer(biteWarningRenderer, ref biteColor);
        InitializeRenderer(clawWarningRenderer, ref clawColor);
        InitializeRenderer(breathWarningRenderer, ref breathColor);
        InitializeRenderer(shotWarningRenderer, ref shotColor);
        InitializeRenderer(beamWarningRenderer, ref beamColor);
        InitializeRenderer(rushWarningRenderer, ref rushColor);
    }

    // Rendererの初期化
    private void InitializeRenderer(MeshRenderer renderer, ref Color originalColor)
    {
        if (renderer == null)
        {
            Debug.LogWarning("[BossAttackWarning] Rendererが設定されていません！");
            return;
        }

        renderer.enabled = false;

        Material mat = renderer.sharedMaterial;

        if (mat != null)
        {
            if (mat.HasProperty("_BaseColor"))
                originalColor = mat.GetColor("_BaseColor");
            else if (mat.HasProperty("_Color"))
                originalColor = mat.GetColor("_Color");
        }
        else
        {
            Debug.LogWarning(
                $"[BossAttackWarning] {renderer.name} にMaterialがありません！"
            );
        }
    }

    // 警告表示タイマーを作成
    private TickTimer CreateWarningTimer(float duration, string attackName)
    {
        if (!Object.HasStateAuthority)
        {
            Debug.LogWarning(
                $"[攻撃予測] {attackName}：StateAuthorityではないためタイマーを設定できません。"
            );

            return TickTimer.None;
        }

        if (duration <= 0f)
        {
            Debug.LogWarning(
                $"[攻撃予測] {attackName}：表示時間が0以下です。 Duration:{duration}"
            );

            return TickTimer.None;
        }

        TickTimer timer = TickTimer.CreateFromSeconds(Runner, duration);

        Debug.Log(
            $"【攻撃予測タイマー設定】{attackName} / " +
            $"Duration:{duration:F2}秒 / " +
            $"Remaining:{timer.RemainingTime(Runner)}"
        );

        return timer;
    }

    // しっぽ攻撃
    public void ShowTailWarning(float duration)
    {
        if (!Object.HasStateAuthority || duration <= 0f)
            return;

        TailWarningTimer = CreateWarningTimer(duration, "しっぽ攻撃");
    }

    // 噛みつき攻撃
    public void ShowBiteWarning(float duration)
    {
        if (!Object.HasStateAuthority || duration <= 0f)
            return;

        BiteWarningTimer = CreateWarningTimer(duration, "噛みつき攻撃");
    }

    // クロー攻撃
    public void ShowClawWarning(float duration)
    {
        if (!Object.HasStateAuthority || duration <= 0f)
            return;

        ClawWarningTimer = CreateWarningTimer(duration, "クロー攻撃");
    }

    // ブレス攻撃
    public void ShowBreathWarning(float duration)
    {
        if (!Object.HasStateAuthority || duration <= 0f)
            return;

        BreathWarningTimer = CreateWarningTimer(duration, "ブレス攻撃");
    }

    // Shot攻撃
    public void ShowShotWarning(float duration)
    {
        if (!Object.HasStateAuthority || duration <= 0f)
            return;

        ShotWarningTimer = CreateWarningTimer(duration, "Shot攻撃");
    }

    // ビーム攻撃
    public void ShowBeamWarning(float duration)
    {
        if (!Object.HasStateAuthority || duration <= 0f)
            return;

        BeamWarningTimer = CreateWarningTimer(duration, "ビーム攻撃");
    }

    // 突進攻撃
    public void ShowRushWarning(float duration)
    {
        if (!Object.HasStateAuthority || duration <= 0f)
            return;

        RushWarningTimer = CreateWarningTimer(duration, "突進攻撃");
    }

    // 全プレイヤーの画面で表示状態を更新
    public override void Render()
    {
        UpdateWarning(tailWarningRenderer, TailWarningTimer, tailColor);
        UpdateWarning(biteWarningRenderer, BiteWarningTimer, biteColor);
        UpdateWarning(clawWarningRenderer, ClawWarningTimer, clawColor);
        UpdateWarning(breathWarningRenderer, BreathWarningTimer, breathColor);
        UpdateWarning(shotWarningRenderer, ShotWarningTimer, shotColor);
        UpdateWarning(beamWarningRenderer, BeamWarningTimer, beamColor);
        UpdateWarning(rushWarningRenderer, RushWarningTimer, rushColor);
    }

    // 警告表示・点滅処理
    private void UpdateWarning(
        MeshRenderer renderer,
        TickTimer timer,
        Color originalColor)
    {
        if (renderer == null)
            return;

        bool shouldShow = !timer.ExpiredOrNotRunning(Runner);

        if (!shouldShow)
        {
            renderer.enabled = false;
            return;
        }

        renderer.enabled = true;

        float remainingTime = timer.RemainingTime(Runner) ?? 0f;

        Debug.Log(
            $"【警告表示中】{renderer.name} / 残り時間：{remainingTime:F2}秒"
        );

        // 攻撃直前は点滅を速くする
        float speedMultiplier =
            remainingTime < fastBlinkTime
            ? fastBlinkMultiplier
            : 1f;

        float blink = Mathf.PingPong(
            Time.time * blinkSpeed * speedMultiplier,
            1f
        );

        float alpha = Mathf.Lerp(minAlpha, maxAlpha, blink);

        Color warningColor = originalColor;
        warningColor.a = alpha;

        renderer.GetPropertyBlock(propertyBlock);

        Material mat = renderer.sharedMaterial;

        if (mat != null)
        {
            if (mat.HasProperty("_BaseColor"))
                propertyBlock.SetColor("_BaseColor", warningColor);
            else if (mat.HasProperty("_Color"))
                propertyBlock.SetColor("_Color", warningColor);
        }

        renderer.SetPropertyBlock(propertyBlock);
    }
}
