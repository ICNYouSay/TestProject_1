
using Effekseer;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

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

    // 多段攻撃用
    private Coroutine multiHitCoroutine;

    void Awake()
    {
        _col = GetComponent<BoxCollider>();
        if (_col != null) _col.enabled = false; // 最初はOFF
    }

    // スキル発動時に呼ぶ
    // 待ち時間 → ON → OFF を自動で行う
    public void TriggerHitbox()
    {
        if (_col == null) return;

        // 実行中の多段攻撃を停止
        StopMultiHit();

        // 過去の予約をリセット＆確実にOFFにしておく
        CancelInvoke();
        _col.enabled = false;

        // 新しい攻撃なので命中履歴をリセット
        hitEnemies.Clear();

        // 指定した秒数後に判定をONにする
        Invoke(nameof(ActivateHitbox), startDelay);

        // その後さらにactiveDuration秒後に判定をOFFにする
        Invoke(nameof(DisableHitbox), startDelay + activeDuration);
    }

    // 引数で「ダメージ」「待ち時間」「持続時間」をその都度指定できる便利バージョン
    public void TriggerHitbox(int damage, float delay, float duration)
    {
        attackDamage = damage;
        startDelay = delay;
        activeDuration = duration;

        // 通常の起動処理を呼ぶ
        TriggerHitbox();
    }

    // 多段攻撃を開始する
    public void TriggerMultiHit(
        int damage,
        float delay,
        float firstSixInterval,
        float lastThreeInterval,
        float hitDuration)
    {
        if (_col == null) return;

        // 以前の攻撃を停止
        StopMultiHit();
        CancelInvoke();

        _col.enabled = false;

        // 新しい攻撃なので命中履歴をリセット
        hitEnemies.Clear();

        // ダメージ設定
        attackDamage = damage;

        // 多段攻撃開始
        multiHitCoroutine = StartCoroutine(
            MultiHitCoroutine(delay, firstSixInterval, lastThreeInterval, hitDuration)
        );
    }

    // 9回の攻撃判定を順番に発生させる
    private IEnumerator MultiHitCoroutine(
        float delay,
        float firstSixInterval,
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

            Debug.Log($"【多段攻撃】{i + 1} / 9 HIT");

            // 攻撃判定を維持
            yield return new WaitForSeconds(hitDuration);

            // 攻撃判定OFF
            _col.enabled = false;

            // 最後の攻撃なら終了
            if (i == 8)
                break;

            // 1～6発目は0.4秒間隔
            // 7～9発目は0.12秒間隔
            // 6発目と7発目の間も0.12秒間隔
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
        multiHitCoroutine = null;

        Debug.Log("【多段攻撃終了】");
    }

    // 実行中の多段攻撃を停止する
    private void StopMultiHit()
    {
        if (multiHitCoroutine != null)
        {
            StopCoroutine(multiHitCoroutine);
            multiHitCoroutine = null;
        }
    }

    private void ActivateHitbox()
    {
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

                enemy.TakeDamage(attackDamage);
                Debug.Log($"【命中】{enemy.gameObject.name} に {attackDamage} ダメージ！");
            }
        }
    }
}
