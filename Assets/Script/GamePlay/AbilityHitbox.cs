
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using Effekseer;

// 汎用アビリティ専用の攻撃判定
// 既存のSkillHitboxとは独立して動作する
public class AbilityHitbox : MonoBehaviour
{
    public enum HitboxShape
    {
        Box,
        Sphere,
        Capsule
    }

    public enum HitMode
    {
        // 1体につき1回だけ命中
        Single,

        // 持続中、指定間隔で繰り返し命中
        Repeat
    }

    [Header("攻撃判定の種類")]
    [SerializeField] private HitboxShape hitboxShape = HitboxShape.Box;

    [Header("攻撃設定")]
    [SerializeField] private int attackDamage = 100;

    [Tooltip("攻撃判定が発生するまでの時間")]
    [SerializeField] private float startDelay = 0.3f;

    [Tooltip("攻撃判定が持続する時間")]
    [SerializeField] private float activeDuration = 0.5f;

    [Header("連続ヒット設定")]
    [SerializeField] private HitMode hitMode = HitMode.Single;

    [Tooltip("1体の敵に命中する最大回数。0なら制限なし")]
    [SerializeField] private int maxHitsPerEnemy = 0;

    [Tooltip("連続ヒット時の命中間隔")]
    [SerializeField] private float hitInterval = 0.2f;

    [Header("Box判定設定")]
    [SerializeField] private Vector3 boxCenter = Vector3.zero;
    [SerializeField] private Vector3 boxSize = Vector3.one;

    [Header("Sphere判定設定")]
    [SerializeField] private Vector3 sphereCenter = Vector3.zero;
    [SerializeField] private float sphereRadius = 1f;

    [Header("Capsule判定設定")]
    [SerializeField] private Vector3 capsuleCenter = Vector3.zero;
    [SerializeField] private float capsuleRadius = 0.5f;
    [SerializeField] private float capsuleHeight = 2f;

    [Tooltip("0:X軸 1:Y軸 2:Z軸")]
    [SerializeField, Range(0, 2)]
    private int capsuleDirection = 1;

    [Header("ヒットエフェクト")]
    [SerializeField] private EffekseerEmitter hitEffect;

    // 各形状のCollider
    private BoxCollider boxCollider;
    private SphereCollider sphereCollider;
    private CapsuleCollider capsuleCollider;

    // 現在使用しているCollider
    private Collider activeCollider;

    // 攻撃中の敵ごとのヒット情報
    private class HitRecord
    {
        public int hitCount;
        public float nextHitTime;
    }

    private Dictionary<EnemyBase, HitRecord> hitRecords =
        new Dictionary<EnemyBase, HitRecord>();

    private Coroutine attackCoroutine;

    private bool isAttacking;

    // 攻撃設定をInspectorから確認するためのプロパティ
    public bool IsAttacking => isAttacking;

    private void Awake()
    {
        InitializeColliders();
        DisableAllColliders();
    }

    // Colliderを準備する
    private void InitializeColliders()
    {
        boxCollider = GetComponent<BoxCollider>();

        if (boxCollider == null)
            boxCollider = gameObject.AddComponent<BoxCollider>();

        sphereCollider = GetComponent<SphereCollider>();

        if (sphereCollider == null)
            sphereCollider = gameObject.AddComponent<SphereCollider>();

        capsuleCollider = GetComponent<CapsuleCollider>();

        if (capsuleCollider == null)
            capsuleCollider = gameObject.AddComponent<CapsuleCollider>();

        // Box
        boxCollider.isTrigger = true;
        boxCollider.center = boxCenter;
        boxCollider.size = boxSize;

        // Sphere
        sphereCollider.isTrigger = true;
        sphereCollider.center = sphereCenter;
        sphereCollider.radius = sphereRadius;

        // Capsule
        capsuleCollider.isTrigger = true;
        capsuleCollider.center = capsuleCenter;
        capsuleCollider.radius = capsuleRadius;
        capsuleCollider.height = Mathf.Max(capsuleHeight, capsuleRadius * 2f);
        capsuleCollider.direction = capsuleDirection;

        // 使用する形状を選択
        switch (hitboxShape)
        {
            case HitboxShape.Box:
                activeCollider = boxCollider;
                break;

            case HitboxShape.Sphere:
                activeCollider = sphereCollider;
                break;

            case HitboxShape.Capsule:
                activeCollider = capsuleCollider;
                break;
        }
    }

    // 全Colliderを停止
    private void DisableAllColliders()
    {
        if (boxCollider != null)
            boxCollider.enabled = false;

        if (sphereCollider != null)
            sphereCollider.enabled = false;

        if (capsuleCollider != null)
            capsuleCollider.enabled = false;
    }

    // Inspector設定でアビリティ攻撃を開始
    public void TriggerAbility()
    {
        StartAbility(
            attackDamage,
            startDelay,
            activeDuration
        );
    }

    // ダメージ・前隙・持続時間を指定して攻撃
    public void TriggerAbility(int damage, float delay, float duration)
    {
        StartAbility(damage, delay, duration);
    }

    // 攻撃開始処理
    private void StartAbility(int damage, float delay, float duration)
    {
        if (activeCollider == null)
        {
            Debug.LogError(
                "[AbilityHitbox] 攻撃判定Colliderが設定されていません！"
            );
            return;
        }

        StopAbility();

        attackDamage = damage;
        startDelay = Mathf.Max(0f, delay);
        activeDuration = Mathf.Max(0f, duration);

        hitRecords.Clear();

        attackCoroutine = StartCoroutine(AbilityCoroutine());
    }

    // 攻撃判定の発生・終了
    private IEnumerator AbilityCoroutine()
    {
        isAttacking = true;

        // 前隙
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        if (activeDuration <= 0f)
        {
            FinishAbility();
            yield break;
        }

        // 攻撃判定を有効化
        activeCollider.enabled = true;

        Debug.Log(
            $"【AbilityHitbox開始】{gameObject.name} / " +
            $"Damage:{attackDamage} / Shape:{hitboxShape}"
        );

        // 持続時間
        yield return new WaitForSeconds(activeDuration);

        FinishAbility();
    }

    // 攻撃終了
    private void FinishAbility()
    {
        DisableAllColliders();

        isAttacking = false;
        attackCoroutine = null;

        Debug.Log($"【AbilityHitbox終了】{gameObject.name}");
    }

    // 攻撃を強制停止
    public void StopAbility()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        DisableAllColliders();

        isAttacking = false;
        hitRecords.Clear();
    }

    private void OnDisable()
    {
        StopAbility();
    }

    // Colliderに入ったとき
    private void OnTriggerEnter(Collider other)
    {
        ProcessHit(other);
    }

    // Collider内にいる間
    private void OnTriggerStay(Collider other)
    {
        if (hitMode == HitMode.Repeat)
        {
            ProcessHit(other);
        }
    }

    // 命中処理
    private void ProcessHit(Collider other)
    {
        if (!isAttacking)
            return;

        // 自分自身への接触を除外
        if (other.gameObject == transform.root.gameObject ||
            other.transform.IsChildOf(transform.root))
        {
            return;
        }

        // 敵を取得
        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();

        if (enemy == null)
            return;

        // 攻撃中の敵ごとのヒット情報を取得
        if (!hitRecords.TryGetValue(enemy, out HitRecord record))
        {
            record = new HitRecord();
            hitRecords.Add(enemy, record);
        }

        // 単発攻撃は1回だけ
        if (hitMode == HitMode.Single && record.hitCount >= 1)
            return;

        // 最大ヒット回数を確認
        if (maxHitsPerEnemy > 0 &&
            record.hitCount >= maxHitsPerEnemy)
        {
            return;
        }

        // 連続ヒット間隔を確認
        if (record.hitCount > 0 &&
            Time.time < record.nextHitTime)
        {
            return;
        }

        // 攻撃者のPlayerStatusを取得
        PlayerStatus attackerStatus =
            transform.root.GetComponent<PlayerStatus>();

        if (attackerStatus == null)
        {
            attackerStatus =
                transform.root.GetComponentInChildren<PlayerStatus>();
        }

        if (attackerStatus == null || attackerStatus.Object == null)
        {
            Debug.LogError(
                "[AbilityHitbox] 攻撃者のPlayerStatusが見つかりません！"
            );
            return;
        }

        // ヒット情報を更新
        record.hitCount++;

        record.nextHitTime =
            Time.time + Mathf.Max(0.01f, hitInterval);

        // ヒットエフェクト
        if (hitEffect != null)
        {
            hitEffect.Play();
        }

        // ボスに命中した場合
        if (enemy is BossEnemy boss)
        {
            BossNetworkDriver driver =
                boss.GetComponent<BossNetworkDriver>();

            if (driver == null)
            {
                Debug.LogError(
                    "[AbilityHitbox] BossNetworkDriverが見つかりません！"
                );
                return;
            }

            // false：既存の通常ダメージ経路を使用
            // スキル専用の怯み処理を呼び出さない
            driver.RequestPlayerDamage(
                attackDamage,
                false,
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
                Debug.LogError(
                    "[AbilityHitbox] GoblinNetworkDriverが見つかりません！"
                );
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

        Debug.Log(
            $"【アビリティ命中】{enemy.gameObject.name} / " +
            $"{attackDamage}ダメージ / " +
            $"Hit:{record.hitCount}"
        );
    }

    // Sceneビューで攻撃範囲を表示
    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;

        switch (hitboxShape)
        {
            case HitboxShape.Box:
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(boxCenter, boxSize);
                break;

            case HitboxShape.Sphere:
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(sphereCenter, sphereRadius);
                break;

            case HitboxShape.Capsule:
                Gizmos.color = Color.yellow;

                // カプセルの中心線を表示
                Vector3 axis = capsuleDirection == 0
                    ? Vector3.right
                    : capsuleDirection == 1
                        ? Vector3.up
                        : Vector3.forward;

                float halfLine = Mathf.Max(
                    0f,
                    capsuleHeight * 0.5f - capsuleRadius
                );

                Vector3 pointA =
                    capsuleCenter + axis * halfLine;

                Vector3 pointB =
                    capsuleCenter - axis * halfLine;

                Gizmos.DrawWireSphere(pointA, capsuleRadius);
                Gizmos.DrawWireSphere(pointB, capsuleRadius);
                Gizmos.DrawLine(
                    pointA + Vector3.Cross(axis, Vector3.up).normalized * capsuleRadius,
                    pointB + Vector3.Cross(axis, Vector3.up).normalized * capsuleRadius
                );
                break;
        }
    }
}
