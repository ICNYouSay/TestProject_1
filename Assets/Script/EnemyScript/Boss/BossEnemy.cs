
using UnityEngine;
using UnityEngine.Playables;
using Fusion;

// ボス敵のベースクラス
public class BossEnemy : EnemyBase
{
    [Header("ボスの設定")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float attackRange;
    [SerializeField] private EnemyHitbox biteHitbox;
    [SerializeField] private EnemyHitbox clawHitbox;
    [SerializeField] private EnemyHitbox tailHitbox;
    [SerializeField] private GameObject fireballPrefab;
    [SerializeField] private Transform fireballPoint;
    [SerializeField] private GameObject shotPrefab;
    [SerializeField] private Transform shotPoint;
    [SerializeField] private float breathDelay;

    [Header("Shot攻撃設定")]
    [Tooltip("Shot攻撃の発射前の待ち時間")]
    [SerializeField] private float shotDelay = 1.5f;

    [SerializeField] private EnemyHitbox rushHitbox;
    [SerializeField] private EnemyHitbox beamHitbox;

    [Header("攻撃倍率設定")]
    [SerializeField] private float basePower = 1000f;

    [Header("形態変化の設定")]
    [SerializeField] private bool isPhase2 = false;

    private Animator anim;

    // Fusionのアニメーション同期用
    private NetworkMecanimAnimator networkAnim;

    // FusionのNetworkObject
    private Fusion.NetworkObject networkObject;

    private CharacterController charController;
    private NetworkCharacterController networkController;

    private bool isNetworkTick = false;

    private BiteState biteState;
    private ClawState clawState;
    private TailState tailstate;
    private BreathState breathState;
    private RushState rushState;
    private Phase2TransitionState phase2TransitionState;
    private ShotState shotState;
    private BeamState beamState;
    private BossDyingState bossDyingState;

    // ボスの攻撃範囲予測表示
    private BossAttackWarning bossAttackWarning;

    [Header("ターゲット設定")]
    [SerializeField] private Transform currentTarget;

    private float attackTimer;
    private float invincibilityTimer = 0.0f;

    private BossStatus bossStatus;

    [Header("ボスの状態フラグ")]
    public bool isDefeated = false;
    public bool isInvincible = false;
    private bool isStandPoseInvincible = false;

    public BiteState BiteState => biteState;
    public ClawState ClawState => clawState;
    public TailState TailState => tailstate;
    public BreathState BreathState => breathState;
    public RushState RushState => rushState;
    public Phase2TransitionState Phase2TransitionState => phase2TransitionState;
    public ShotState ShotState => shotState;
    public BeamState BeamState => beamState;
    public BossDyingState BossDyingState => bossDyingState;
    public float AttackRange => attackRange;
    public bool IsPhase2 => isPhase2;
    public Transform CurrentTarget => currentTarget;

    [Header("ボス撃破用のTimeLine")]
    [SerializeField]
    public PlayableDirector BossDefeatedTimeLine;

    public float NetworkDeltaTime { get; private set; }

    private bool isStarting = false;

    // BGM変更済みかどうか
    private bool phase2BGMChanged = false;

    protected override void Awake()
    {
        base.Awake();

        transition = new BossTransition();

        anim = GetComponentInChildren<Animator>();

        // Fusionのアニメーション同期コンポーネントを取得
        networkAnim = GetComponent<NetworkMecanimAnimator>();

        if (networkAnim == null)
        {
            Debug.LogError("[BossEnemy] NetworkMecanimAnimatorが見つかりません！");
        }

        // FusionのNetworkObjectを取得
        networkObject = GetComponent<Fusion.NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError("[BossEnemy] NetworkObjectが見つかりません！");
        }

        charController = GetComponent<CharacterController>();

        networkController = GetComponent<NetworkCharacterController>();

        if (networkController == null)
        {
            Debug.LogError("[BossEnemy] NetworkCharacterControllerが見つかりません！");
        }
        else
        {
            networkController.maxSpeed = moveSpeed;
        }

        bossStatus = GetComponent<BossStatus>();

        biteState = new BiteState();
        clawState = new ClawState();
        tailstate = new TailState();
        breathState = new BreathState();
        rushState = new RushState();
        phase2TransitionState = new Phase2TransitionState();
        shotState = new ShotState();
        beamState = new BeamState();
        bossDyingState = new BossDyingState();

        // 攻撃範囲予測表示を取得
        bossAttackWarning = GetComponent<BossAttackWarning>();

        if (bossAttackWarning == null)
        {
            Debug.LogWarning("[BossEnemy] BossAttackWarningが見つかりません！");
        }
    }

    // 更新
    protected override void Update()
    {
        // EnemyBase.Update()は呼び出さない
        // ステートマシンの更新はNetworkTick()側で行う

        if (anim != null)
            anim.Update(Time.deltaTime);

        if (HPBar != null)
        {
            var mainCam = GameObject.FindGameObjectWithTag("MainCamera");

            if (mainCam != null)
            {
                HPBar.transform.LookAt(mainCam.transform);
            }
        }

        if (invincibilityTimer > 0)
        {
            invincibilityTimer -= Time.deltaTime;
            isInvincible = (invincibilityTimer > 0);
        }
    }

    // プレイヤーを見つけているか
    public bool CanSeePlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return false;

        float dist = Vector3.Distance(transform.position, player.transform.position);

        return dist < 60.0f;
    }

    // Fusionのネットワーク更新から呼び出すボスAI処理
    public void NetworkTick(float deltaTime)
    {
        if (stateMachine == null) return;

        isNetworkTick = true;

        try
        {
            NetworkDeltaTime = deltaTime;

            attackTimer += deltaTime;

            UpdateTarget();

            stateMachine.Update(this);
        }
        finally
        {
            isNetworkTick = false;
        }
    }

    // 追跡処理
    public override void Chase()
    {
        if (currentTarget == null)
            return;

        if (networkController == null)
        {
            Debug.LogError("[BossEnemy] NetworkCharacterControllerが見つかりません！");
            return;
        }

        float dist = Vector3.Distance(transform.position, currentTarget.position);

        if (dist > attackRange)
        {
            Vector3 direction = currentTarget.position - transform.position;
            direction.y = 0;

            if (direction.sqrMagnitude > 0.001f)
            {
                networkController.Move(direction);
            }

            if (isPhase2)
                PlayAnimation("StandMove");
            else
                PlayAnimation("Move");
        }
        else
        {
            StopMove();
        }
    }

    // ターゲットの処理
    public void UpdateTarget()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        if (players.Length == 0) return;

        Transform nearestPlayer = null;
        float shortestDistance = Mathf.Infinity;
        Vector3 currentPosition = transform.position;

        foreach (var player in players)
        {
            float distanceToPlayer =
                Vector3.Distance(currentPosition, player.transform.position);

            if (distanceToPlayer < shortestDistance)
            {
                shortestDistance = distanceToPlayer;
                nearestPlayer = player.transform;
            }
        }

        currentTarget = nearestPlayer;
    }

    //========================
    // プレイヤーから通常攻撃を受けたときの処理
    //========================
    public override void TakeDamage(int damage)
    {
        // 攻撃者情報のないダメージは受け付けない
        Debug.LogWarning("[BossEnemy] 攻撃者情報のないダメージ要求を拒否しました。");
    }

    // プレイヤーからスキル攻撃を受けたときの処理
    public void TakeSkillDamage(int damage)
    {
        Debug.LogWarning("[BossEnemy] 攻撃者情報のないスキルダメージ要求を拒否しました。");
    }

    //========================
    // 攻撃者情報付きのダメージ処理
    //========================
    public bool TakePlayerDamage(
        int damage,
        bool isSkill,
        PlayerStatus attacker)
    {
        return ApplyDamage(damage, isSkill, attacker);
    }

    // ダメージ処理
    private bool ApplyDamage(
        int damage,
        bool isSkill,
        PlayerStatus attacker)
    {
        // 攻撃者がいない場合は拒否
        if (attacker == null)
        {
            Debug.LogWarning("[BossEnemy] 攻撃者が確認できないためダメージを拒否！");
            return false;
        }

        // パワーが0ならダメージを与えられない
        if (attacker.Power <= 0)
        {
            Debug.Log("【ボス攻撃無効】パワーが0のためダメージを拒否！");
            return false;
        }

        // 無敵状態ならダメージ処理を呼ばない
        if (isInvincible || isStandPoseInvincible)
        {
            Debug.Log("ボスは無敵だ！攻撃は効かない！");
            return false;
        }

        if (bossStatus == null)
        {
            Debug.LogError("[BossEnemy] BossStatusが見つかりません！");
            return false;
        }

        // パワー1000を基準に攻撃倍率を計算
        float powerMultiplier = attacker.Power / basePower;

        // カイルのパッシブ倍率を取得
        float cailPassiveMultiplier = 1.0f;

        CailPassive cailPassive =
            attacker.GetComponent<CailPassive>();

        if (cailPassive == null)
        {
            cailPassive =
                attacker.GetComponentInChildren<CailPassive>(true);
        }

        if (cailPassive != null)
        {
            cailPassiveMultiplier =
                cailPassive.GetDamageMultiplier();
        }

        // マイケルのパッシブ倍率を取得
        float michaelPassiveMultiplier = 1.0f;

        MichaelPassive michaelPassive =
            attacker.GetComponent<MichaelPassive>();

        if (michaelPassive == null)
        {
            michaelPassive =
                attacker.GetComponentInChildren<MichaelPassive>(true);
        }

        if (michaelPassive != null)
        {
            michaelPassiveMultiplier =
                michaelPassive.GetDamageMultiplier(bossStatus);
        }

        // ストラのパッシブ倍率を取得
        float straPassiveMultiplier = 1.0f;

        StraPassive straPassive =
            attacker.GetComponent<StraPassive>();

        if (straPassive == null)
        {
            straPassive =
                attacker.GetComponentInChildren<StraPassive>(true);
        }

        if (straPassive != null)
        {
            straPassiveMultiplier =
                straPassive.GetDamageMultiplier();
        }

        // パワー倍率とパッシブ倍率を適用
        int finalDamage = Mathf.RoundToInt(
            damage *
            powerMultiplier *
            cailPassiveMultiplier *
            michaelPassiveMultiplier *
            straPassiveMultiplier
        );

        Debug.Log(
            $"【パワー倍率】{attacker.Power} / {basePower} = {powerMultiplier:F2}倍"
        );

        Debug.Log(
            $"【カイルパッシブ倍率】{cailPassiveMultiplier:F2}倍"
        );

        Debug.Log(
            $"【マイケルパッシブ倍率】{michaelPassiveMultiplier:F2}倍"
        );

        Debug.Log(
            $"【ストラパッシブ倍率】{straPassiveMultiplier:F2}倍"
        );

        Debug.Log(
            $"【最終ダメージ】基礎ダメージ：{damage} → 適用後：{finalDamage}"
        );

        // ボスにダメージを与える
        bossStatus.TakeDamage(finalDamage);

        // HPが0になったら死亡ステートへ
        if (bossStatus.IsDead())
        {
            ChangeState(bossDyingState);
            return true;
        }

        // スキル攻撃の場合のみ怯みアニメーション
        if (isSkill)
        {
            if (isPhase2)
            {
                PlayAnimation("StandKnock");
            }
            else
            {
                PlayAnimation("Knock");
            }
        }

        // まだ第2形態ではなくHPが最大HPの半分以下になった時
        if (!isPhase2)
        {
            if (bossStatus.CurrentHP <= bossStatus.MaxHP / 2)
            {
                TriggerPhase2();
                ChangeState(phase2TransitionState);
            }
        }

        return true;
    }

    // 第2形態に移行するときの処理
    private void TriggerPhase2()
    {
        isPhase2 = true;
        Debug.Log("ボスのHPが半分を切った！第2形態に突入！");

        moveSpeed += 3.0f;

        //BGMM変更
        // 全プレイヤーのBGMを変更
        RpcChangeBGM("GamePlay_2");
    }

    // 全クライアントのBGMを変更する
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RpcChangeBGM(string bgmName)
    {
        Debug.Log($"RpcChangeBGM 呼び出し : {bgmName}");

        // SoundManagerが存在する場合のみ変更
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.ChangeBGM(bgmName);
        }
    }

    // 移動停止
    public override void StopMove()
    {
        base.StopMove();

        if (isNetworkTick && networkController != null)
        {
            networkController.Move(Vector3.zero);
        }

        if (anim != null)
        {
            //anim.speed = 0.0f;
        }
    }

    // 攻撃タイマーのリセット用
    public void ResetAttackTimer()
    {
        attackTimer = 0f;
    }

    // かみつき攻撃の処理
    public void BiteAttack()
    {
        Debug.Log("ボスの「かみつき」処理実行！");

        if (biteHitbox != null)
        {
            // 攻撃前の予測表示
            if (bossAttackWarning != null)
            {
                bossAttackWarning.ShowBiteWarning(
                    biteHitbox.StartDelay
                );
            }

            biteHitbox.TriggerAttack();
        }
    }

    // クロー攻撃の処理
    public void ClawAttack()
    {
        Debug.Log("ボスの「クロー」処理実行！");

        if (clawHitbox != null)
        {
            // 攻撃前の予測表示
            if (bossAttackWarning != null)
            {
                bossAttackWarning.ShowClawWarning(
                    clawHitbox.StartDelay
                );
            }

            clawHitbox.TriggerAttack();
        }
    }

    // しっぽ攻撃の処理
    public void TailAttack()
    {
        Debug.Log("ボスの「しっぽ回転」処理実行！");

        if (tailHitbox != null)
        {
            // 攻撃前の予測表示
            if (bossAttackWarning != null)
            {
                bossAttackWarning.ShowTailWarning(
                    tailHitbox.StartDelay
                );
            }

            // 既存の攻撃処理
            tailHitbox.TriggerAttack();
        }
    }

    // ブレス攻撃の処理
    public void BreathAttack()
    {
        Debug.Log("ボスの「ブレス」予備動作スタート！");

        // 攻撃前の予測表示
        if (bossAttackWarning != null)
        {
            bossAttackWarning.ShowBreathWarning(breathDelay);
        }

        StartCoroutine(ShootFireballAfterDelay(breathDelay));
    }

    // 溜めが終わった瞬間に弾を生み出す
    private System.Collections.IEnumerator ShootFireballAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (fireballPrefab != null && fireballPoint != null)
        {
            Instantiate(fireballPrefab, fireballPoint.position, fireballPoint.rotation);
            Debug.Log("火球を発射しました！");
        }
    }

    // Shot攻撃の処理
    public void ShotAttack()
    {
        Debug.Log("ボスの「Shot」予備動作スタート！");

        // 攻撃前の予測表示
        if (bossAttackWarning != null)
        {
            bossAttackWarning.ShowShotWarning(shotDelay);
        }

        StartCoroutine(ShootShotAfterDelay(shotDelay));
    }

    // 溜めが終わった瞬間にShotの弾を生み出す
    private System.Collections.IEnumerator ShootShotAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (shotPrefab != null && shotPoint != null)
        {
            Instantiate(shotPrefab, shotPoint.position, shotPoint.rotation);
            Debug.Log("Shotの弾を発射しました！");
        }
        else
        {
            Debug.LogWarning("[BossEnemy] Shot用Prefabまたは発射位置が設定されていません！");
        }
    }

    // ビーム攻撃の処理
    public void BeamAttack()
    {
        Debug.Log("ボスの「ビーム」処理実行！");

        if (beamHitbox != null)
        {
            // 攻撃前の予測表示
            if (bossAttackWarning != null)
            {
                bossAttackWarning.ShowBeamWarning(
                    beamHitbox.StartDelay
                );
            }

            beamHitbox.TriggerAttack();
        }
    }

    // 突進の処理
    public void RushAttack()
    {
        Debug.Log("ボスの「突進」処理実行！");

        if (rushHitbox != null)
        {
            // 攻撃前の予測表示
            if (bossAttackWarning != null)
            {
                bossAttackWarning.ShowRushWarning(
                    rushHitbox.StartDelay
                );
            }

            rushHitbox.TriggerAttack();
        }
    }

    // 突進中の移動用関数
    public void MoveForRush(float speed)
    {
        if (networkController == null)
            return;

        networkController.maxSpeed = speed;

        Vector3 moveDir = transform.forward;

        networkController.Move(moveDir);
    }

    // 通常移動速度に戻す
    public void RestoreMoveSpeed()
    {
        if (networkController == null)
            return;

        networkController.maxSpeed = moveSpeed;
    }

    // 攻撃の終了処理
    public override bool IsAttackFinished()
    {
        if (attackTimer >= 4.0f)
        {
            return true;
        }

        return false;
    }

    // アニメーションのトリガーを安全に引く共通関数
    public void PlayAnimation(string triggerName)
    {
        if (anim != null)
        {
            if (anim.GetCurrentAnimatorStateInfo(0).IsName(triggerName))
            {
                return;
            }

            // FusionのStateAuthorityからアニメーションを同期する
            if (networkAnim != null && networkObject != null)
            {
                if (networkObject.HasStateAuthority)
                {
                    networkAnim.SetTrigger(triggerName);
                }
            }
            else
            {
                // NetworkMecanimAnimatorが存在しない場合の通常再生
                anim.SetTrigger(triggerName);
            }
        }
    }

    // 死亡時のカメラ演出
    public void PlayDeathCamera()
    {
        Debug.Log("【デバッグ】PlayDeathCameraが呼ばれました！");

        if (BossDefeatedTimeLine != null)
        {
            Debug.Log("【デバッグ】Timelineが割り当てられています！再生します！");
            BossDefeatedTimeLine.Play();
        }
        else
        {
            Debug.LogError("【エラー】Timelineが割り当てられていません！");
        }

        StartCoroutine(DestroyBossAfterDelay(12.0f));
    }

    // ボスの消滅処理
    private System.Collections.IEnumerator DestroyBossAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        isDefeated = true;
        Debug.Log("【ボス完全撃破】撃破フラグをONにしました！");

        GameLauncher launcher = FindFirstObjectByType<GameLauncher>();

        if (launcher != null)
        {
            launcher.OnBossDefeated();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("ResultScene");
        }

        var netObj = GetComponentInParent<Fusion.NetworkObject>();

        if (netObj != null && netObj.Runner != null)
        {
            netObj.Runner.Despawn(netObj);
            netObj.Runner.Shutdown();
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    // StandPose開始時に無敵にする
    public void StartStandPoseInvincibility()
    {
        isStandPoseInvincible = true;
        Debug.Log("【StandPose】無敵開始！");
    }

    // StandPose終了時に無敵を解除する
    public void EndStandPoseInvincibility()
    {
        isStandPoseInvincible = false;
        Debug.Log("【StandPose】無敵終了！");
    }

    public override bool IsDead()
    {
        if (bossStatus == null) return false;

        return bossStatus.IsDead();
    }
}
