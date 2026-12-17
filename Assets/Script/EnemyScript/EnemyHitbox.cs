
using UnityEngine;
using System.Collections.Generic;

public class EnemyHitbox : MonoBehaviour
{
    [Header("攻撃設定")]
    // プレイヤーに与えるダメージ
    [SerializeField] private float attackDamage;

    [Header("攻撃タイミング設定（秒）")]
    [Tooltip("攻撃開始から判定が出るまでの待ち時間（前隙）")]
    [SerializeField] private float startDelay;

    [Tooltip("判定が出ている時間")]
    [SerializeField] private float activeDuration;

    // 攻撃判定が有効になるまでの時間
    public float StartDelay => startDelay;

    private BoxCollider _col;
    private SphereCollider _sphereCol;

    // 1回の攻撃でダメージを与えたプレイヤーを記録
    private HashSet<PlayerStatus> hitPlayers = new HashSet<PlayerStatus>();



    void Awake()
    {
        _col = GetComponent<BoxCollider>();
        _sphereCol = GetComponent<SphereCollider>();

        // 最初は必ずOFFにしておく
        if (_col != null) _col.enabled = false;
        if (_sphereCol != null) _sphereCol.enabled = false;

        // もし「Fireball（飛ぶ弾）」がついているなら、自動でTriggerAttackをスタートさせる！
        if (GetComponent<Fireball>() != null)
        {
            TriggerAttack();
        }
    }

    // 敵が攻撃する時に呼ぶ関数
    public void TriggerAttack()
    {
        // どちらもなければ終了
        if (_col == null && _sphereCol == null) return;

        // 新しい攻撃なので、命中記録をリセット
        hitPlayers.Clear();

        CancelInvoke();
        if (_col != null) _col.enabled = false;
        if (_sphereCol != null) _sphereCol.enabled = false;

        Invoke(nameof(ActivateHitbox), startDelay);
        Invoke(nameof(DisableHitbox), startDelay + activeDuration);
    }

    private void ActivateHitbox()
    {
        // 判定ON
        if (_col != null) _col.enabled = true;
        if (_sphereCol != null) _sphereCol.enabled = true;
    }

    public void DisableHitbox()
    {
        // 判定OFF
        if (_col != null) _col.enabled = false;
        if (_sphereCol != null) _sphereCol.enabled = false;
    }

    private void OnDrawGizmos()
    {
        // まずBoxColliderがあるか探す
        BoxCollider boxCol = GetComponent<BoxCollider>();
        if (boxCol != null)
        {
            bool isActive = boxCol.enabled;

            // OFFなら描画しない
            if (!isActive) return;

            Gizmos.color = Color.red;
            Gizmos.matrix = Matrix4x4.TRS(
                transform.position,
                transform.rotation,
                transform.lossyScale
            );

            // 描画
            Gizmos.DrawWireCube(boxCol.center, boxCol.size);
            return;
        }

        // SphereColliderがあるか探す
        SphereCollider sphereCol = GetComponent<SphereCollider>();
        if (sphereCol != null)
        {
            bool isActive = sphereCol.enabled;

            // OFFなら描画しない
            if (!isActive) return;

            Gizmos.color = Color.red;
            Gizmos.matrix = Matrix4x4.TRS(
                transform.position,
                transform.rotation,
                transform.lossyScale
            );

            Gizmos.DrawWireSphere(sphereCol.center, sphereCol.radius);
            return;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 敵自身や敵同士への誤爆を防止
        if (other.gameObject == this.transform.root.gameObject ||
            other.transform.IsChildOf(this.transform.root))
        {
            return;
        }

        // プレイヤーに当たった場合
        if (other.CompareTag("Player") || other.CompareTag("PlayerModel"))
        {
            // プレイヤーのステータススクリプトを取得
            PlayerStatus player = other.GetComponentInParent<PlayerStatus>();

            if (player != null)
            {
                // 同じ攻撃ですでに命中していたら処理しない
                if (!hitPlayers.Add(player))
                {
                    return;
                }

                // 無敵状態ならダメージを与えずログだけ出す
                if (player.isInvincible)
                {
                    Debug.Log("【攻撃防御】プレイヤーは無敵状態のため攻撃を防いだ！");
                    return;
                }

                // ダメージ処理
                player.TakeDamage(attackDamage);

                Debug.Log($"【被弾】プレイヤーに {attackDamage} ダメージ！");
            }
        }
    }
}
