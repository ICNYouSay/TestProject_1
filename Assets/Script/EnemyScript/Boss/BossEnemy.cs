using UnityEngine;
using UnityEngine.Playables;
using Fusion;

// ボス敵のベースクラス
public class BossEnemy : EnemyBase
{
    [Header("ボスの設定")]
    [SerializeField] private float moveSpeed;                     // ボスの移動速度
    [SerializeField] private float attackRange;                   // 攻撃が届く距離
    [SerializeField] private EnemyHitbox biteHitbox;              // かみつき攻撃の当たり判定
    [SerializeField] private EnemyHitbox clawHitbox;              // クロー攻撃の当たり判定
    [SerializeField] private EnemyHitbox tailHitbox;              // しっぽ攻撃の当たり判定
    [SerializeField] private GameObject fireballPrefab;           // ブレスの弾のプレハブ
    [SerializeField] private Transform  fireballPoint;            // ブレスの発射位置
    [SerializeField] private GameObject shotPrefab;               // Shotの弾のプレハブ
    [SerializeField] private Transform shotPoint;                 // Shotの発射位置
    [SerializeField] private float breathDelay;                   // 溜めモーションの待ち時間（秒）
    [SerializeField] private EnemyHitbox rushHitbox;              // 突進の当たり判定

    [Header("形態変化の設定")]
    [SerializeField] private bool isPhase2 = false;               // 第2形態の判定
    
    private Animator anim;                                        // アニメーション
    private CharacterController charController;                   // CharacterController用
    private NetworkCharacterController networkController;         // Fusionのネットワーク移動を管理するコンポーネント

    // ネットワーク更新中かどうか
    private bool isNetworkTick = false;

    private BiteState biteState;                                  // かみつき攻撃のステート
    private ClawState clawState;                                  // クロー攻撃のステート
    private TailState tailstate;                                  // しっぽ攻撃のステート
    private BreathState breathState;                              // ブレス攻撃のステート
    private RushState rushState;                                  // 突進攻撃のステート
    private Phase2TransitionState phase2TransitionState;          // 第2形態のステート
    private ShotState shotState;                                  // Shot攻撃のステート
    private BossDyingState bossDyingState;                        // ボス死亡時のステート

    [Header("ターゲット設定")]
    [SerializeField] private Transform currentTarget;             // 今狙っているターゲット

    private float attackTimer;                                    // 攻撃の硬直用タイマー   
    private float invincibilityTimer = 0.0f;                      // ヒットストップ後の無敵時間

    private BossStatus bossStatus;                                // ステータス

    [Header("ボスの状態フラグ")]
    public bool isDefeated = false; 　　　　　　　　　　　　　　　// ボス撃破フラグ
    public bool isInvincible = false;                             // 無敵かどうか
    private bool isStandPoseInvincible = false;                   // StandPose専用の無敵フラグ
    public BiteState BiteState => biteState;
    public ClawState ClawState => clawState;
    public TailState TailState => tailstate;
    public BreathState BreathState => breathState;
    public RushState RushState => rushState;
    public Phase2TransitionState Phase2TransitionState => phase2TransitionState;
    public ShotState ShotState => shotState;
    public BossDyingState BossDyingState => bossDyingState;
    public float AttackRange => attackRange;
    public bool IsPhase2 => isPhase2;
    public Transform CurrentTarget => currentTarget;

    [Header("ボス撃破用のTimeLine")]
    [SerializeField]
    public PlayableDirector BossDefeatedTimeLine;                 // ボス撃破時のTimeLineをInspectorで割り当てる

    public float NetworkDeltaTime { get; private set; }           // Fusionのネットワーク更新時間

    // 二重実行防止
    private bool isStarting = false;


    protected override void Awake()
    {
        base.Awake();

        // ボス専用のTransitionをここに割り当てる
        transition = new BossTransition();

        // プレハブ内のGomegajiusからAnimatorを探す
        anim = GetComponentInChildren<Animator>();

        // CharacterControllerを取得する
        charController = GetComponent<CharacterController>();

        // NetworkCharacterControllerを取得する
        networkController = GetComponent<NetworkCharacterController>();

        if (networkController == null)
        {
            Debug.LogError("[BossEnemy] NetworkCharacterControllerが見つかりません！");
        }
        else
        {
            // ボスの移動速度をFusion側に設定
            networkController.maxSpeed = moveSpeed;
        }

        // BossStatusを取得する
        bossStatus = GetComponent<BossStatus>();

        // ステートの生成
        biteState = new BiteState();
        clawState = new ClawState();
        tailstate = new TailState();
        breathState = new BreathState();
        rushState = new RushState();
        phase2TransitionState = new Phase2TransitionState();
        shotState = new ShotState();
        bossDyingState = new BossDyingState();
    }

    // 更新
    protected override void Update()
    {
        // EnemyBase.Update()は呼び出さない
        // ステートマシンの更新はNetworkTick()側で行う

        // アニメーションの更新
        if (anim != null)
            anim.Update(Time.deltaTime);

        // HPバーがある場合はカメラの方向を向かせる
        if (HPBar != null)
        {
            var mainCam = GameObject.FindGameObjectWithTag("MainCamera");

            if (mainCam != null)
            {
                HPBar.transform.LookAt(mainCam.transform);
            }
        }

        // 無敵タイマーのカウントダウン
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

        // ボスの索敵範囲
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
            // Fusionの更新時間を保存
            NetworkDeltaTime = deltaTime;

            // 攻撃タイマーを更新
            attackTimer += deltaTime;

            // ターゲットを更新
            UpdateTarget();

            // ステートマシンを更新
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
        // ターゲットが存在するか確認
        if (currentTarget == null)
            return;

        // NetworkCharacterControllerが存在するか確認
        if (networkController == null)
        {
            Debug.LogError("[BossEnemy] NetworkCharacterControllerが見つかりません！");
            return;
        }

        // プレイヤーとの距離を計算
        float dist = Vector3.Distance(transform.position, currentTarget.position);

        // 攻撃範囲よりも遠い場合は追跡する
        if (dist > attackRange)
        {
            // プレイヤーの方向を計算
            Vector3 direction = currentTarget.position - transform.position;
            direction.y = 0;

            // 移動方向がある場合のみ移動
            if (direction.sqrMagnitude > 0.001f)
            {
                // Fusionのネットワーク移動を実行
                networkController.Move(direction);
            }

            // 形態に応じて移動アニメーションを再生
            if (isPhase2)
                PlayAnimation("StandMove");
            else
                PlayAnimation("Move");
        }
        else
        {
            // 攻撃範囲内に入ったら移動を止める
            StopMove();
        }
    }

    // ターゲットの処理
    public void UpdateTarget()
    {
        // シーン内にあるPlayerタグがついたオブジェクトをすべて配列として取得する
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");

        // プレイヤーが1人も見つからなかったらこれ以上処理をしない
        if (players.Length == 0) return;

        // 一番近いプレイヤーを入れるための変数
        Transform nearestPlayer = null;

        // 最短距離を比較するための変数
        float shortestDistance = Mathf.Infinity;

        // ボス自身の現在の位置を取得する
        Vector3 currentPosition = transform.position;

        // 見つかったプレイヤー全員を一人ずつチェックしていく
        foreach (var player in players)
        {
            // ボスと今チェックしているプレイヤーとの直線距離を計算する
            float distanceToPlayer = Vector3.Distance(currentPosition, player.transform.position);

            // もしこれまでに記録した最短距離よりも近かったら
            if (distanceToPlayer < shortestDistance)
            {
                // 最短距離の記録を更新する
                shortestDistance = distanceToPlayer;

                // 一番近いプレイヤーとしてこの人を記憶する
                nearestPlayer = player.transform;
            }
        }

        // 最終的に一番近かったプレイヤーをボスが狙うターゲットとして設定する
        currentTarget = nearestPlayer;
    }



    // プレイヤーから通常攻撃を受けたときの処理
    public override void TakeDamage(int damage)
    {
        ApplyDamage(damage, false);
    }

    // プレイヤーからスキル攻撃を受けたときの処理
    public void TakeSkillDamage(int damage)
    {
        ApplyDamage(damage, true);
    }

    // ダメージ処理
    private void ApplyDamage(int damage, bool isSkill)
    {
        // 無敵状態ならダメージ処理を呼ばない
        if (isInvincible || isStandPoseInvincible)
        {
            Debug.Log("ボスは無敵だ！攻撃は効かない！");
            return;
        }

        // 通常のダメージ処理を呼ぶ
        if (bossStatus != null)
        {
            bossStatus.TakeDamage(damage);
        }

        // ダメージを受けたら0.2秒だけ無敵にする
        invincibilityTimer = 0.2f;
        isInvincible = true;

        // HPが0になったら死亡ステートへ
        if (bossStatus != null && bossStatus.IsDead())
        {
            ChangeState(bossDyingState);
            return;
        }


        // スキル攻撃の場合のみ怯みアニメーション
        if (isSkill)
        {
            // 第2形態なら立ち姿の怯みを再生
            if (isPhase2)
            {
                PlayAnimation("StandKnock");
            }
            // 第1形態なら通常の怯みを再生
            else
            {
                PlayAnimation("Knock");
            }
        }


        // まだ第2形態ではなくHPが最大HPの半分以下になった時
        if (!isPhase2 && bossStatus != null)
        {
            if (bossStatus.CurrentHP <= bossStatus.MaxHP / 2)
            {
                TriggerPhase2();
                ChangeState(phase2TransitionState);
            }
        }
    }

    // 第2形態に移行するときの処理
    private void TriggerPhase2()
    {
        isPhase2 = true;
        Debug.Log("ボスのHPが半分を切った！第2形態に突入！");

        // ここで第2形態の強化を行う
        moveSpeed += 3.0f; // 移動速度アップ

    }

    // 移動停止
    public override void StopMove()
    {
        // EnemyBase側の停止処理
        base.StopMove();

        // ネットワーク更新中の場合はFusion側の移動も停止
        if (isNetworkTick && networkController != null)
        {
            networkController.Move(Vector3.zero);
        }

        // アニメーションを止める
        //PlayAnimation("Stop");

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
            biteHitbox.TriggerAttack();
        }
    }
    // クロー攻撃の処理
    public void ClawAttack()
    {
        Debug.Log("ボスの「クロー」処理実行！");
        if (clawHitbox != null)
        {
            clawHitbox.TriggerAttack();
        }
    }
    // しっぽ攻撃の処理
    public void TailAttack()
    {
        Debug.Log("ボスの「しっぽ回転」処理実行！");
        if (tailHitbox != null)
        {
            tailHitbox.TriggerAttack();
        }
    }
    // ブレス攻撃の処理
    public void BreathAttack()
    {
        Debug.Log("ボスの「ブレス」予備動作スタート！");

        // 溜め時間を待ってから弾を発射を開始
        StartCoroutine(ShootFireballAfterDelay(breathDelay));
    }

    // 溜めが終わった瞬間に弾を生み出す
    private System.Collections.IEnumerator ShootFireballAfterDelay(float delay)
    {
        // 指定した溜め時間待つ
        yield return new WaitForSeconds(delay);

        // 溜めが終わった瞬間に弾を生成
        if (fireballPrefab != null && fireballPoint != null)
        {
            Instantiate(fireballPrefab, fireballPoint.position, fireballPoint.rotation);
            Debug.Log("火球を発射しました！");
        }
    }

    // Shot攻撃の処理
    public void ShotAttack()
    {
        Debug.Log("ボスの「Shot」処理実行！");

        // 発射位置から弾を生成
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

    // 突進攻撃の処理
    public void RushAttack()
    {
        Debug.Log("ボスの「突進」処理実行！");
        if (rushHitbox != null)
        {
            rushHitbox.TriggerAttack();
        }
    }

    // 突進中の移動用関数
    public void MoveForRush(float speed)
    {
        if (networkController == null)
            return;

        // 突進中だけ最大速度を変更
        networkController.maxSpeed = speed;

        // ボスの正面方向へ突進する
        Vector3 moveDir = transform.forward;

        // Fusionのネットワーク移動を実行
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
        // NetworkTickで加算した時間を判定する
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
            // もし今すでにそのアニメーションを再生中なら連打して巻き戻さない
            if (anim.GetCurrentAnimatorStateInfo(0).IsName(triggerName))
            {
                return; // すでに再生中だから何もしない
            }

            anim.SetTrigger(triggerName);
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

        // 演出が終わったあとにボスを消す(12秒後)
        StartCoroutine(DestroyBossAfterDelay(12.0f));
    }

    // ボスの消滅処理
    private System.Collections.IEnumerator DestroyBossAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        // 撃破フラグをONにする
        isDefeated = true;
        Debug.Log("【ボス完全撃破】撃破フラグをONにしました！");

        // GameLauncherを探してボスが倒されたことを直接通知する
        GameLauncher launcher = FindFirstObjectByType<GameLauncher>();
        if (launcher != null)
        {
            launcher.OnBossDefeated();
        }
        else
        {
            // 万が一GameLauncherが見つからない場合の保険
            UnityEngine.SceneManagement.SceneManager.LoadScene("ResultScene");
        }

        // その後ボスを消去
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