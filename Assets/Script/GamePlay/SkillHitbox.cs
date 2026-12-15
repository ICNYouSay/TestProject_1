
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
    [SerializeField] private float startDelay;    // 攻撃を突き出す瞬間の秒数

    [Tooltip("判定が出ている持続時間")]
    [SerializeField] private float activeDuration; // 判定を残す秒数

    [Header("ヒットエフェクト")]
    [SerializeField] private EffekseerEmitter hitEffect;

    private BoxCollider _col;

    // この攻撃ですでに命中した敵
    private HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();

    // ストラ専用：GenerateNineの連続攻撃用
    private Coroutine straGenerateNineCoroutine;

    // 今回の攻撃がスキルかどうか
    private bool isSkillAttack = false;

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
        if (_col != null) _col.enabled = false; // 最初はOFF
    }

    // 通常攻撃用
    // 待ち時間 → ON → OFF を自動で行う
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

        // 実行中のストラ専用連続攻撃を停止
        StopStraGenerateNine();

        // 過去の予約をリセット＆確実にOFFにしておく
        CancelInvoke();
        _col.enabled = false;

        // 今回の攻撃がスキルかどうか設定
        isSkillAttack = skillAttack;

        // 新しい攻撃なので命中履歴をリセット
        hitEnemies.Clear();

        // 行動速度に合わせて時間を調整
        float adjustedDelay = startDelay / actionSpeedMultiplier;
        float adjustedDuration = activeDuration / actionSpeedMultiplier;

        // 指定した秒数後に判定をONにする
        Invoke(nameof(ActivateHitbox), adjustedDelay);

        // その後さらにactiveDuration秒後に判定をOFFにする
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

        // 以前の連続攻撃を停止
        StopStraGenerateNine();
        CancelInvoke();

        _col.enabled = false;

        // スキル攻撃として設定
        isSkillAttack = true;

        // 新しい攻撃なので命中履歴をリセット
        hitEnemies.Clear();

        // ダメージ設定
        attackDamage = damage;

        // GenerateNine開始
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
        // 技の発動から最初の攻撃まで待つ
        yield return new WaitForSeconds(delay);

        for (int i = 0; i < 9; i++)
        {
            // 今回の攻撃用に命中履歴をリセット
            hitEnemies.Clear();

            // 攻撃判定ON
            _col.enabled = true;

            Debug.Log($"【GenerateNine】{i + 1} / 9 HIT");

            // 攻撃判定を維持
            yield return new WaitForSeconds(hitDuration);

            // 攻撃判定OFF
            _col.enabled = false;

            // 最後の攻撃なら終了
            if (i == 8)
                break;

            // 6発目の後は専用の待機時間を設ける
            if (i == 5)
            {
                Debug.Log("【GenerateNine】前半6発終了！後半まで待機");

                yield return new WaitForSeconds(pauseAfterSix);
                continue;
            }

            // 1～6発目は一定間隔
            // 7～9発目は短い間隔
            float interval = (i < 5)
                ? firstSixInterval
                : lastThreeInterval;

            // 次の攻撃まで待つ
            yield return new WaitForSeconds(
                Mathf.Max(0f, interval - hitDuration)
            );
        }

        // 攻撃終了後は確実にOFF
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

        if (_col != null) _col.enabled = true; // 判定ON
    }

    public void DisableHitbox()
    {
        if (_col != null) _col.enabled = false; // 判定OFF
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) return;

        bool isActive = col.enabled;
        Gizmos.color = isActive ? Color.red : new Color(0, 1, 0, 0.2f);

        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
        Gizmos.DrawWireCube(col.center, col.size);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == this.transform.root.gameObject || other.transform.IsChildOf(this.transform.root))
        {
            return;
        }

        if (other.CompareTag("Enemy"))
        {
            EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                // 同じ敵にすでに命中していたら処理しない
                if (!hitEnemies.Add(enemy))
                    return;

                // ヒットエフェクトが設定されている場合のみ再生
                if (hitEffect != null)
                {
                    hitEffect.Play();
                }

                // 攻撃者のPlayerStatusを取得
                PlayerStatus attackerStatus =
                    transform.root.GetComponentInChildren<PlayerStatus>();

                // ボスに命中した場合
                if (enemy is BossEnemy boss)
                {
                    if (isSkillAttack)
                    {
                        // スキル攻撃なら怯ませる
                        boss.TakeSkillDamage(attackDamage);
                    }
                    else
                    {
                        // 通常攻撃ならダメージのみ
                        boss.TakeDamage(attackDamage);
                    }
                }
                else
                {
                    // それ以外の敵は攻撃者情報と一緒にダメージ処理
                    enemy.TakeDamage(attackDamage, attackerStatus);
                }

                Debug.Log($"【命中】{enemy.gameObject.name} に {attackDamage} ダメージ！");
            }
        }
    }
}
