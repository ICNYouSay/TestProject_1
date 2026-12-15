
using Effekseer;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Fusion;

public class SkillHitbox : MonoBehaviour
{
    [Header("攻撃設定")]
    [SerializeField] private int attackDamage;

    [Header("攻撃タイミング設定（秒）")]
    [Tooltip("ボタンを押してから判定が出るまでの待ち時間（前隙）")]
    [SerializeField] private float startDelay;

    [Tooltip("判定が出ている持続時間")]
    [SerializeField] private float activeDuration;

    [Header("ヒットエフェクト")]
    [SerializeField] private EffekseerEmitter hitEffect;

    private BoxCollider _col;

    // この攻撃ですでに命中した敵
    private HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();

    // ストラ専用：GenerateNineの連続攻撃用
    private Coroutine straGenerateNineCoroutine;

    // 今回の攻撃がスキルかどうか
    private bool isSkillAttack = false;

    // 特殊技の保留を開始しているか
    private bool isUniqueSkillPending = false;

    // 行動速度バフ用の倍率
    private float actionSpeedMultiplier = 1.0f;

    // 行動速度倍率を設定する
    public void SetActionSpeedMultiplier(float multiplier)
    {
        actionSpeedMultiplier = Mathf.Max(0.01f, multiplier);
    }

    void Awake()
    {
        _col = GetComponent<BoxCollider>();
        if (_col != null) _col.enabled = false;
    }

    // 通常攻撃用
    public void TriggerHitbox()
    {
        StartHitbox(false);
    }

    // 引数で「ダメージ」「待ち時間」「持続時間」をその都度指定できる通常攻撃用
    public void TriggerHitbox(int damage, float delay, float duration)
    {
        attackDamage = damage;
        startDelay = delay;
        activeDuration = duration;

        StartHitbox(false);
    }

    // スキル攻撃用
    public void TriggerSkillHitbox(int damage, float delay, float duration)
    {
        attackDamage = damage;
        startDelay = delay;
        activeDuration = duration;

        StartHitbox(true);
    }

    // Hitboxの起動処理
    private void StartHitbox(bool skillAttack)
    {
        if (_col == null) return;

        StopStraGenerateNine();

        CancelInvoke();
        _col.enabled = false;

        // 前の特殊技の保留が残っていれば解除
        EndUniqueSkillPending();

        isSkillAttack = skillAttack;

        // 特殊技なら発動開始を通知
        if (isSkillAttack)
        {
            BeginUniqueSkillPending();
        }

        hitEnemies.Clear();

        float adjustedDelay = startDelay / actionSpeedMultiplier;
        float adjustedDuration = activeDuration / actionSpeedMultiplier;

        Invoke(nameof(ActivateHitbox), adjustedDelay);
        Invoke(nameof(DisableHitbox), adjustedDelay + adjustedDuration);
    }

    // ストラ専用：GenerateNine（9連撃）を開始する
    public void TriggerStraGenerateNine(
        int damage,
        float delay,
        float firstSixInterval,
        float pauseAfterSix,
        float lastThreeInterval,
        float hitDuration)
    {
        if (_col == null) return;

        StopStraGenerateNine();
        CancelInvoke();

        EndUniqueSkillPending();

        _col.enabled = false;

        isSkillAttack = true;

        // 9連撃全体を特殊技として保留する
        BeginUniqueSkillPending();

        hitEnemies.Clear();

        attackDamage = damage;

        straGenerateNineCoroutine = StartCoroutine(
            StraGenerateNineCoroutine(
                delay / actionSpeedMultiplier,
                firstSixInterval / actionSpeedMultiplier,
                pauseAfterSix / actionSpeedMultiplier,
                lastThreeInterval / actionSpeedMultiplier,
                hitDuration / actionSpeedMultiplier
            )
        );
    }

    // ストラ専用：GenerateNineの9回の攻撃判定を順番に発生させる
    private IEnumerator StraGenerateNineCoroutine(
        float delay,
        float firstSixInterval,
        float pauseAfterSix,
        float lastThreeInterval,
        float hitDuration)
    {
        yield return new WaitForSeconds(delay);

        for (int i = 0; i < 9; i++)
        {
            hitEnemies.Clear();

            _col.enabled = true;

            Debug.Log($"【GenerateNine】{i + 1} / 9 HIT");

            yield return new WaitForSeconds(hitDuration);

            _col.enabled = false;

            if (i == 8)
                break;

            if (i == 5)
            {
                Debug.Log("【GenerateNine】前半6発終了！後半まで待機");

                yield return new WaitForSeconds(pauseAfterSix);
                continue;
            }

            float interval = (i < 5)
                ? firstSixInterval
                : lastThreeInterval;

            yield return new WaitForSeconds(
                Mathf.Max(0f, interval - hitDuration)
            );
        }

        _col.enabled = false;
        straGenerateNineCoroutine = null;

        // 9連撃が終わったので保留解除
        EndUniqueSkillPending();

        Debug.Log("【GenerateNine】9発終了！");
    }

    // ストラ専用：実行中のGenerateNineを停止する
    private void StopStraGenerateNine()
    {
        if (straGenerateNineCoroutine != null)
        {
            StopCoroutine(straGenerateNineCoroutine);
            straGenerateNineCoroutine = null;

            EndUniqueSkillPending();
        }
    }

    // 特殊技の発動開始をPlayerStatusに通知
    private void BeginUniqueSkillPending()
    {
        if (isUniqueSkillPending) return;

        PlayerStatus status = GetAttackerStatus();

        if (status == null) return;

        status.BeginUniqueSkill();
        isUniqueSkillPending = true;
    }

    // 特殊技の終了をPlayerStatusに通知
    private void EndUniqueSkillPending()
    {
        if (!isUniqueSkillPending) return;

        PlayerStatus status = GetAttackerStatus();

        if (status != null)
        {
            status.EndUniqueSkill();
        }

        isUniqueSkillPending = false;
    }

    // 攻撃者のPlayerStatusを取得
    private PlayerStatus GetAttackerStatus()
    {
        PlayerStatus status = transform.root.GetComponent<PlayerStatus>();

        if (status == null)
        {
            status = transform.root.GetComponentInChildren<PlayerStatus>();
        }

        return status;
    }

    private void ActivateHitbox()
    {
        Debug.Log($"【Hitbox有効化】{gameObject.name} / Time={Time.time}");

        if (_col != null) _col.enabled = true;
    }

    public void DisableHitbox()
    {
        if (_col != null) _col.enabled = false;

        EndUniqueSkillPending();
    }

    private void OnDisable()
    {
        CancelInvoke();

        if (straGenerateNineCoroutine != null)
        {
            StopCoroutine(straGenerateNineCoroutine);
            straGenerateNineCoroutine = null;
        }

        EndUniqueSkillPending();
    }

    private void OnDestroy()
    {
        EndUniqueSkillPending();
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) return;

        bool isActive = col.enabled;
        Gizmos.color = isActive ? Color.red : new Color(0, 1, 0, 0.2f);

        Gizmos.matrix = Matrix4x4.TRS(
            transform.position,
            transform.rotation,
            transform.lossyScale
        );

        Gizmos.DrawWireCube(col.center, col.size);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == this.transform.root.gameObject ||
            other.transform.IsChildOf(this.transform.root))
        {
            return;
        }

        if (!other.CompareTag("Enemy")) return;

        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();

        if (enemy == null) return;

        if (!hitEnemies.Add(enemy)) return;

        if (hitEffect != null)
        {
            hitEffect.Play();
        }

        PlayerStatus attackerStatus = GetAttackerStatus();

        // ボスに命中した場合
        if (enemy is BossEnemy boss)
        {
            BossNetworkDriver driver =
                boss.GetComponent<BossNetworkDriver>();

            if (driver == null)
            {
                Debug.LogError("[SkillHitbox] BossNetworkDriverが見つかりません！");
                return;
            }

            if (attackerStatus == null || attackerStatus.Object == null)
            {
                Debug.LogError("[SkillHitbox] 攻撃者のPlayerStatusが見つかりません！");
                return;
            }

            // ボスのStateAuthorityにダメージ処理を依頼する
            driver.RequestPlayerDamage(
                attackDamage,
                isSkillAttack,
                attackerStatus.Object
            );
        }
        else
        {
            // それ以外の敵は攻撃者情報と一緒にダメージ処理
            enemy.TakeDamage(attackDamage, attackerStatus);
        }

        Debug.Log($"【命中】{enemy.gameObject.name} に {attackDamage} ダメージ！");
    }
}
