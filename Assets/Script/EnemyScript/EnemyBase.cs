
using NanoSockets;
using Unity.IO.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.UI;
using Fusion;

//敵キャラクターの基本的な機能を提供する抽象クラス
public abstract class EnemyBase : MonoBehaviour
{
    //敵キャラクターの状態を管理するステートマシン
    protected EnemyStateMachine stateMachine;

    //敵キャラクターの状態遷移を管理するインターフェース
    protected IEnemyTransition transition;

    //敵のステータスを管理するクラス
    protected EnemyStatus enemyStatus;

    // Stateインスタンス
    protected IdleState idleState;
    protected AttackState attackState;
    protected DyingState dyingState;

    // プロパティ
    //状態遷移を管理するインターフェースを取得するプロパティ
    public IEnemyTransition Transition => transition;

    //待機状態を取得するプロパティ
    public IdleState IdleState => idleState;

    //攻撃状態を取得するプロパティ
    public AttackState AttackState => attackState;

    //死亡状態を取得するプロパティ
    public DyingState DyingState => dyingState;

    // ステータスを取得するプロパティ
    public EnemyStatus EnemyStatus => enemyStatus;

    // HPバーのGameObjectを保持する変数
    public GameObject HPBar;

    // HPバーのImageコンポーネントを持つ2Dオブジェクトを保持する変数
    public Image HPBar_Fill;

    // 報酬・死亡処理の二重実行防止
    private bool rewardProcessed = false;

    // 初期化
    protected virtual void Awake()
    {
        // StateMachine生成
        stateMachine = new EnemyStateMachine();

        //敵のステータスを管理するクラスを取得
        enemyStatus = GetComponent<EnemyStatus>();

        // State生成
        idleState = new IdleState();//待機状態
        attackState = new AttackState();//攻撃状態
        dyingState = new DyingState();//死亡状態
    }

    // 開始
    protected virtual void Start()
    {
        // 初期State
        ChangeState(idleState);

        // HPバーを非表示にする
        if (HPBar != null)
        {
            HPBar.SetActive(false); // HPバーを非表示にする
        }
    }

    // 更新
    protected virtual void Update()
    {
        stateMachine.Update(this);

        // HPBarがある時だけカメラを向くようにガード
        if (HPBar != null)
        {
            var mainCam = GameObject.FindGameObjectWithTag("MainCamera");
            if (mainCam != null)
            {
                HPBar.transform.LookAt(mainCam.transform);
            }
        }

        //テスト
        //TakeDamage(11);
    }

    // FixedUpdate
    protected virtual void FixedUpdate()
    {
        stateMachine.FixedUpdate(this);
    }

    // State変更
    public void ChangeState(EnemyState nextState)
    {
        stateMachine.ChangeState(this, nextState);
    }

    //体力の減少処理
    public virtual void TakeDamage(int damage)
    {
        // ネットワークオブジェクトのStateAuthorityだけが処理
        NetworkObject netObj = GetComponentInParent<NetworkObject>();

        if (netObj != null && !netObj.HasStateAuthority)
        {
            return;
        }

        ApplyDamage(damage, null);
    }

    // 攻撃者情報付きの体力減少処理
    public virtual void TakeDamage(int damage, PlayerStatus attackerStatus)
    {
        // ネットワークオブジェクトのStateAuthorityだけが処理
        NetworkObject netObj = GetComponentInParent<NetworkObject>();

        if (netObj == null || !netObj.HasStateAuthority)
        {
            return;
        }

        ApplyDamage(damage, attackerStatus);
    }

    // 実際のダメージ処理
    private void ApplyDamage(int damage, PlayerStatus attackerStatus)
    {
        // すでに死亡処理済みなら何もしない
        if (rewardProcessed || enemyStatus == null || enemyStatus.IsDead())
        {
            return;
        }

        // カイルのパッシブ倍率を取得
        float cailPassiveMultiplier = 1.0f;

        if (attackerStatus != null)
        {
            CailPassive passive =
                attackerStatus.GetComponent<CailPassive>();

            if (passive == null)
            {
                passive =
                    attackerStatus.GetComponentInChildren<CailPassive>(true);
            }

            if (passive != null)
            {
                cailPassiveMultiplier = passive.GetDamageMultiplier();
            }
        }

        // ストラのパッシブ倍率を取得
        float straPassiveMultiplier = 1.0f;

        if (attackerStatus != null)
        {
            StraPassive straPassive =
                attackerStatus.GetComponent<StraPassive>();

            if (straPassive == null)
            {
                straPassive =
                    attackerStatus.GetComponentInChildren<StraPassive>(true);
            }

            if (straPassive != null)
            {
                straPassiveMultiplier =
                    straPassive.GetDamageMultiplier();
            }
        }

        // パッシブ倍率を適用
        int finalDamage = Mathf.RoundToInt(
            damage *
            cailPassiveMultiplier *
            straPassiveMultiplier
        );

        enemyStatus.TakeDamage(finalDamage);

        if (HPBar != null)
        {
            HPBar.SetActive(true);

            if (HPBar_Fill != null)
            {
                HPBar_Fill.fillAmount =
                    (float)enemyStatus.CurrentHP / enemyStatus.MaxHP;
            }
        }

        // HPが0以下になったら
        if (enemyStatus.IsDead())
        {
            ProcessDeath(attackerStatus);
        }
    }

    // 場外落下など、強制的に死亡させる処理
    public void ForceDeath()
    {
        NetworkObject netObj = GetComponentInParent<NetworkObject>();

        if (netObj == null || !netObj.HasStateAuthority)
            return;

        if (rewardProcessed || enemyStatus == null || enemyStatus.IsDead())
            return;

        // 防御力を無視してHPを0にする
        enemyStatus.ForceDeath();

        // 攻撃者なしで死亡処理を実行
        ProcessDeath(null);
    }

    // 共通の死亡処理
    private void ProcessDeath(PlayerStatus attackerStatus)
    {
        // 二重実行防止
        if (rewardProcessed)
            return;

        rewardProcessed = true;

        // ゴブリンを倒した場合、ストラのパッシブを発動
        // 場外落下ではattackerStatusがnullなので発動しない
        if (this is GoblinEnemy && attackerStatus != null)
        {
            StraPassive straPassive =
                attackerStatus.GetComponent<StraPassive>();

            if (straPassive == null)
            {
                straPassive =
                    attackerStatus.GetComponentInChildren<StraPassive>(true);
            }

            if (straPassive != null)
            {
                straPassive.RegisterGoblinKill();
            }
        }

        // 攻撃者にパワーを付与
        if (attackerStatus != null)
        {
            attackerStatus.AddPower(enemyStatus.GivePower);

            Debug.Log(
                $"【敵撃破報酬】{attackerStatus.gameObject.name} に " +
                $"{enemyStatus.GivePower} パワーを付与しました。"
            );
        }

        ChangeState(dyingState);

        // ボスの場合は消滅処理を自分で管理させるためにスキップする
        if (this is BossEnemy)
        {
            Debug.Log("ボス死亡ステートへ移行。消滅はボス側で行います。");
            return;
        }

        // 雑魚敵はここから下の即消滅処理を行う
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (var col in colliders)
            col.enabled = false;

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (var ren in renderers)
            ren.enabled = false;

        var netObj = GetComponentInParent<NetworkObject>();

        if (netObj != null && netObj.Runner != null)
        {
            netObj.Runner.Despawn(netObj);
        }
        else
        {
            Destroy(this.gameObject);
        }

        Debug.Log($"【完全消滅】{gameObject.name} を消去しました！");
    }

    //体力が0かどうかを判定する関数
    public virtual bool IsDead()
    {
        if (enemyStatus == null)
        {
            Debug.LogWarning("EnemyStatusがアタッチされていません。");
            return false;
        }

        return enemyStatus.IsDead();
    }

    //死亡処理
    public virtual void Die()
    {

    }

    //移動
    public virtual void StopMove()
    {
        //移動停止の処理
        //Debug.Log("移動停止");

        transform.Translate(Vector3.zero);
    }

    //追跡
    public virtual void Chase()
    {
    }

    //攻撃
    public virtual void Attack()
    {
    }

    //攻撃終了したか
    public virtual bool IsAttackFinished()
    {
        return true;
    }

    //====================================

    //=====================================
    //アニメーション
    //=====================================

    //Idleアニメーション
    public virtual void PlayIdleAnimation()
    {
    }

    //Attackアニメーション
    public virtual void PlayAttackAnimation()
    {
    }

    //=====================================
}
