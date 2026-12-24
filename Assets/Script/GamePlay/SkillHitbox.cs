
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

    // カイルのパッシブ対象スキルかどうか
    private bool isCailPassiveEligible = false;

    // 今回の攻撃でパッシブを発動済みかどうか
    private bool cailPassiveTriggeredThisCast = false;

    // 行動速度バフ用の倍率
    private float actionSpeedMultiplier = 1.0f;

    // 行動速度倍率を設定する
    public void SetActionSpeedMultiplier(float multiplier)
    {
        actionSpeedMultiplier = Mathf.Max(0.01f, multiplier);
    }

    // カイルのパッシブ対象スキルを設定
    public void SetCailPassiveEligible(bool eligible)
    {
        isCailPassiveEligible = eligible;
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

        isSkillAttack = skillAttack;

        hitEnemies.Clear();

        // 攻撃ごとにパッシブ発動判定をリセット
        cailPassiveTriggeredThisCast = false;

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

        _col.enabled = false;

        isSkillAttack = true;

        hitEnemies.Clear();

        cailPassiveTriggeredThisCast = false;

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

        Debug.Log("【GenerateNine】9発終了！");
    }

    // ストラ専用：実行中のGenerateNineを停止する
    private void StopStraGenerateNine()
    {
        if (straGenerateNineCoroutine != null)
        {
            StopCoroutine(straGenerateNineCoroutine);
            straGenerateNineCoroutine = null;
        }
    }

    private void ActivateHitbox()
    {
        Debug.Log($"【Hitbox有効化】{gameObject.name} / Time={Time.time}");

        if (_col != null) _col.enabled = true;
    }

    public void DisableHitbox()
    {
        if (_col != null) _col.enabled = false;
    }

    private void OnDisable()
    {
        CancelInvoke();

        if (straGenerateNineCoroutine != null)
        {
            StopCoroutine(straGenerateNineCoroutine);
            straGenerateNineCoroutine = null;
        }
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
        // 自分自身への接触を除外
        if (other.gameObject == transform.root.gameObject ||
            other.transform.IsChildOf(transform.root))
        {
            return;
        }

        // 親も含めて敵を取得
        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();

        if (enemy == null)
            return;

        // 同じ攻撃中の同じ敵への重複ヒットを防ぐ
        if (!hitEnemies.Add(enemy))
            return;

        if (hitEffect != null)
        {
            hitEffect.Play();
        }

        PlayerStatus attackerStatus =
            transform.root.GetComponent<PlayerStatus>();

        if (attackerStatus == null)
        {
            attackerStatus =
                transform.root.GetComponentInChildren<PlayerStatus>();
        }

        // 攻撃者情報を取得できなければ処理しない
        if (attackerStatus == null || attackerStatus.Object == null)
        {
            Debug.LogError("[SkillHitbox] 攻撃者のPlayerStatusが見つかりません！");
            return;
        }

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

            driver.RequestPlayerDamage(
                attackDamage,
                isSkillAttack,
                attackerStatus.Object
            );
        }
        // ゴブリンに命中した場合
        else if (enemy is GoblinEnemy goblin)
        {
            GoblinNetworkDriver driver =
                goblin.GetComponent<GoblinNetworkDriver>();

            if (driver == null)
            {
                Debug.LogError("[SkillHitbox] GoblinNetworkDriverが見つかりません！");
                return;
            }

            driver.RequestPlayerDamage(
                attackDamage,
                attackerStatus.Object
            );
        }
        // その他の敵に命中した場合
        else
        {
            enemy.TakeDamage(attackDamage, attackerStatus);
        }

        // カイルのパッシブ判定
        TryActivateCailPassive(attackerStatus);

        Debug.Log(
            $"【命中】{enemy.gameObject.name} に {attackDamage} ダメージ！"
        );
    }

    // カイルのパッシブを発動する
    private void TryActivateCailPassive(PlayerStatus attackerStatus)
    {
        // 対象スキル以外では発動しない
        if (!isCailPassiveEligible)
            return;

        // 同じ攻撃中に複数回発動させない
        if (cailPassiveTriggeredThisCast)
            return;

        // スキル攻撃以外では発動しない
        if (!isSkillAttack)
            return;

        // 攻撃者のStateAuthority側だけで発動する
        if (!attackerStatus.Object.HasStateAuthority)
            return;

        CailPassive passive =
            attackerStatus.GetComponent<CailPassive>();

        if (passive == null)
        {
            passive =
                attackerStatus.GetComponentInChildren<CailPassive>(true);
        }

        if (passive == null)
        {
            Debug.LogWarning("[SkillHitbox] CailPassiveが見つかりません！");
            return;
        }

        cailPassiveTriggeredThisCast = true;
        passive.ActivatePassive();
    }
}
