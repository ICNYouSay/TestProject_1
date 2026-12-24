
using UnityEngine;
using Fusion;

// ゴブリン共通の処理
public class GoblinEnemy : SoldierEnemy
{
    [Header("ネットワーク移動")]
    [SerializeField]
    private NetworkCharacterController networkCC;

    [Header("Animator")]
    [SerializeField]
    private Animator animator;

    [SerializeField]
    private NetworkMecanimAnimator networkMecanimAnimator;

    [SerializeField]
    private string isMovingParameterName = "IsMoving";

    [SerializeField]
    private string attackTriggerName = "Attack";

    [Header("索敵設定")]
    [SerializeField]
    private float detectionRange = 8f;

    [Header("追跡制限")]
    [SerializeField]
    private float chaseLimit = 12f;

    [Header("攻撃アニメーション")]
    [SerializeField]
    private float attackDuration = 0.67f;

    [Header("場外判定")]
    [SerializeField]
    private float outOfBoundsY = -5f;

    private bool outOfBoundsProcessed = false;

    private Vector3 homePosition;
    private Transform targetPlayer;
    private float networkDeltaTime;

    private GoblinChaseState chaseState;
    private GoblinReturnState returnState;

    public NetworkCharacterController NetworkCC => networkCC;
    public Vector3 HomePosition => homePosition;
    public Transform TargetPlayer => targetPlayer;

    public float DetectionRange => detectionRange;
    public float ChaseLimit => chaseLimit;
    public float AttackRange => attackRange;
    public float AttackDuration => attackDuration;
    public float NetworkDeltaTime => networkDeltaTime;

    private bool outOfBoundsLogged = false;
    protected override void Awake()
    {
        base.Awake();

        if (networkCC == null)
            networkCC = GetComponent<NetworkCharacterController>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (networkMecanimAnimator == null)
            networkMecanimAnimator =
                GetComponent<NetworkMecanimAnimator>();

        // ゴブリン専用Stateを生成
        idleState = new GoblinIdleState();
        attackState = new GoblinAttackState();

        chaseState = new GoblinChaseState();
        returnState = new GoblinReturnState();

        // ゴブリン専用Transition
        transition = new GoblinTransition();
    }

    protected override void Start()
    {
        homePosition = transform.position;

        base.Start();
    }

    // FusionのネットワークTickから呼び出す
    public void NetworkTick(float deltaTime)
    {
        // 場外判定
        if (CheckOutOfBounds())
            return;

        networkDeltaTime = deltaTime;

        stateMachine.Update(this);
        stateMachine.FixedUpdate(this);
    }


    // 場外判定
    private bool CheckOutOfBounds()
    {
        // すでに死亡処理が完了している場合
        if (outOfBoundsProcessed)
            return true;

        // ネットワークオブジェクトを取得
        NetworkObject netObj =
            GetComponentInParent<NetworkObject>();

        // StateAuthority以外では処理しない
        if (netObj == null || !netObj.HasStateAuthority)
            return false;

        // 指定した高さより上なら問題なし
        if (transform.position.y > outOfBoundsY)
            return false;

        // 場外に落ちたことを最初の1回だけログ出力
        if (!outOfBoundsLogged)
        {
            Debug.LogWarning(
                $"【ゴブリン場外判定】{gameObject.name} " +
                $"Y座標={transform.position.y:F2} / " +
                $"判定値={outOfBoundsY}"
            );

            outOfBoundsLogged = true;
        }

        // EnemyStatusがない場合
        if (enemyStatus == null)
        {
            Debug.LogError(
                "【ゴブリン場外判定】EnemyStatusがありません！"
            );

            return true;
        }

        // すでに死亡している場合
        if (enemyStatus.IsDead())
        {
            outOfBoundsProcessed = true;
            return true;
        }

        // 防御力を無視して強制死亡
        ForceDeath();

        if (enemyStatus.IsDead())
        {
            outOfBoundsProcessed = true;

            Debug.Log(
                $"【ゴブリン場外処理完了】{gameObject.name} を死亡扱いにしました。"
            );
        }

        return true;
    }


    // Unity標準Updateによる二重実行を防止
    protected override void Update()
    {
        if (HPBar != null)
        {
            GameObject mainCam =
                GameObject.FindGameObjectWithTag("MainCamera");

            if (mainCam != null)
                HPBar.transform.LookAt(mainCam.transform);
        }
    }

    protected override void FixedUpdate()
    {
        // AI更新はGoblinNetworkDriverに任せる
    }

    // 最も近い索敵範囲内のプレイヤーを取得
    public Transform FindNearestPlayer()
    {
        GameObject[] players =
            GameObject.FindGameObjectsWithTag("Player");

        // Debug.Log($"索敵中：Playerタグの数 = {players.Length}");

        Transform nearest = null;
        float nearestDistance = detectionRange;

        foreach (GameObject player in players)
        {
            float distance = Vector3.Distance(
                transform.position,
                player.transform.position
            );

            // Debug.Log($"ゴブリンとプレイヤーの距離：{distance:F2} / 索敵範囲：{detectionRange}");

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = player.transform;
            }

            // Debug.Log($"[位置確認] Goblin={transform.position} / Player={player.transform.position}");
        }

        targetPlayer = nearest;
        return targetPlayer;
    }

    public float GetDistanceToPlayer()
    {
        if (targetPlayer == null)
            return Mathf.Infinity;

        return Vector3.Distance(
            transform.position,
            targetPlayer.position
        );
    }

    public float GetDistanceFromHome()
    {
        // 現在位置と拠点位置を取得
        Vector3 currentPosition = transform.position;
        Vector3 targetPosition = homePosition;

        // 高さの違いは距離判定に含めない
        currentPosition.y = 0f;
        targetPosition.y = 0f;

        return Vector3.Distance(
            currentPosition,
            targetPosition
        );
    }

    public GoblinChaseState ChaseState => chaseState;
    public GoblinReturnState ReturnState => returnState;

    // ネットワーク移動
    public void MoveNetwork(Vector3 direction)
    {
        // Debug.Log($"[GoblinMove] 移動方向={direction}");

        if (networkCC == null)
        {
            // Debug.LogError("[GoblinMove] NetworkCharacterControllerが見つかりません！");
            return;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        // 移動中かどうかをAnimatorに反映
        SetMovingAnimation(direction.sqrMagnitude > 0.001f);

        networkCC.Move(direction);
    }

    public void StopNetworkMove()
    {
        MoveNetwork(Vector3.zero);
    }

    // 移動停止
    public override void StopMove()
    {
        StopNetworkMove();
    }

    // 攻撃
    public override void Attack()
    {
        if (!attackFinished)
            return;

        Transform target = FindNearestPlayer();

        if (target == null)
            return;

        if (Vector3.Distance(transform.position, target.position)
            > attackRange)
        {
            return;
        }

        attackFinished = false;

        if (enemyHitbox != null)
            enemyHitbox.TriggerAttack();

        Debug.Log("ゴブリン攻撃開始");
    }

    // 攻撃終了
    public void FinishAttack()
    {
        attackFinished = true;
    }

    // 移動状態をAnimatorに反映
    private void SetMovingAnimation(bool isMoving)
    {
        if (animator != null)
        {
            animator.SetBool(
                isMovingParameterName,
                isMoving
            );
        }
    }

    // 待機アニメーション
    public override void PlayIdleAnimation()
    {
        SetMovingAnimation(false);
    }

    // 歩行アニメーション
    public void PlayWalkAnimation()
    {
        SetMovingAnimation(true);
    }

    // 攻撃アニメーション
    public override void PlayAttackAnimation()
    {
        if (networkMecanimAnimator != null)
        {
            // Fusion経由で攻撃アニメーションを同期
            networkMecanimAnimator.SetTrigger(attackTriggerName);
        }
        else if (animator != null)
        {
            animator.ResetTrigger(attackTriggerName);
            animator.SetTrigger(attackTriggerName);
        }
    }
}
