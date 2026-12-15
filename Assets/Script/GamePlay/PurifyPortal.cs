
using Effekseer;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Fusion;

public class PortalSystem : MonoBehaviour
{
    [Header("スポーン設定")]
    public GameObject enemyPrefab;    // 召喚する敵のプレハブ
    public int waveCount = 5;         // 一度に召喚する数
    public Transform spawnPoint;      // 出現させる中心位置
    public float respawnTime = 10.0f; // 浄化後に敵が再召喚されるまでの待機時間

    [Header("ポータルの切り替え")]
    public GameObject purplePortalObj; // 浄化前の紫ポータル（最初ON）
    public GameObject bluePortalObj;   // 浄化後の水色ポータル（最初OFF）

    [Header("フェード設定")]
    public float fadeTime = 0.5f;      // フェード時間

    // ポータル浄化報酬
    [Header("浄化報酬")]
    [SerializeField] private float purificationPower = 1500f;

    private List<GameObject> activeEnemies = new List<GameObject>(); // 現在出現中の敵リスト
    private bool isPurified = false;   // 今浄化されている状態かどうかのフラグ

    [Header("浄化プレハブ")]
    [SerializeField]
    private EffekseerEmitter PurificationPrefab;

    [Header("敵出現エフェクトプレハブ")]
    [SerializeField]
    private EffekseerEmitter EnemySpawnPrefab;

    [Header("エフェクト設定")]
    public float effectPlayTime = 0f;   // フェード開始から何秒後に再生するか

    // 紫ポータルのRenderer
    private Renderer[] purpleRenderer;

    // 青ポータルのRenderer
    private Renderer[] blueRenderer;

    //敵出現エフェクト初回防止用
    private int SpwanCount = 0;
    private int nowSpwan = 5;

    private NetworkRunner runner;
    private Coroutine spawnCoroutine;

    //=========================
    // 初期化
    //=========================
    void Start()
    {
        //-------------------------
        // ポータルを表示
        //-------------------------
        purplePortalObj.SetActive(true);
        bluePortalObj.SetActive(true);

        //-------------------------
        // Renderer取得
        //-------------------------
        purpleRenderer =
            purplePortalObj.GetComponentsInChildren<Renderer>();

        blueRenderer =
            bluePortalObj.GetComponentsInChildren<Renderer>();

        //-------------------------
        // 最初は紫だけ表示
        //-------------------------
        SetAlpha(purpleRenderer, 1.0f);
        SetAlpha(blueRenderer, 0.0f);

        //------------------------
        // 最後に非表示
        //------------------------
        bluePortalObj.SetActive(false);

        //-------------------------
        // ゲーム開始時に敵を召喚
        //-------------------------
        SpawnWave();
    }

    //=========================
    // 更新
    //=========================
    void Update()
    {
        // Runnerがまだ取得できていない場合は取得する
        if (runner == null || !runner.IsRunning)
        {
            runner = FindObjectOfType<NetworkRunner>();
            return;
        }

        // Shared ModeではMaster Clientだけが敵を管理する
        if (!runner.IsSharedModeMasterClient)
        {
            return;
        }

        // 敵の召喚中は全滅判定を行わない
        if (spawnCoroutine != null)
        {
            return;
        }

        //-------------------------
        // 浄化中なら敵の監視は不要
        //-------------------------
        if (isPurified)
        {
            return;
        }

        //-------------------------
        // リストの掃除
        //-------------------------
        activeEnemies.RemoveAll(enemy =>
        {
            if (enemy == null) return true;

            // 敵がEnemyBaseを持っていてすでに死んでいるならリストから外す
            EnemyBase eb = enemy.GetComponent<EnemyBase>();
            if (eb != null && eb.IsDead())
            {
                return true;
            }

            return false;
        });

        //-------------------------
        // 敵が全滅したら浄化
        //-------------------------
        if (activeEnemies.Count == 0)
        {
            PurifyPortal();
        }
    }

    //=========================
    // 敵を円形に召喚するメソッド
    //=========================
    void SpawnWave()
    {
        if (spawnCoroutine != null)
        {
            return;
        }

        spawnCoroutine = StartCoroutine(SpawnWaveCoroutine());
    }

    IEnumerator SpawnWaveCoroutine()
    {
        // Runnerが見つかり、起動するまで待機
        while (true)
        {
            if (runner == null)
            {
                runner = FindObjectOfType<NetworkRunner>();
            }

            if (runner != null && runner.IsRunning)
            {
                break;
            }

            yield return null;
        }

        // Master Client以外は敵を生成しない
        if (!runner.IsSharedModeMasterClient)
        {
            spawnCoroutine = null;
            yield break;
        }

        //-------------------------
        // プレイヤーが生成されるまで待機
        //-------------------------
        while (GameObject.FindGameObjectsWithTag("Player").Length == 0)
        {
            yield return null;

            // 待機中にRunnerが停止した場合は終了
            if (runner == null || !runner.IsRunning)
            {
                spawnCoroutine = null;
                yield break;
            }

            // Master Clientでなくなった場合は終了
            if (!runner.IsSharedModeMasterClient)
            {
                spawnCoroutine = null;
                yield break;
            }
        }

        Debug.Log("[PortalSystem] プレイヤー生成確認！ゴブリンのスポーンを開始します。");

        if (spawnPoint == null)
        {
            Debug.LogError("SpawnPointが設定されてないよ！");
            spawnCoroutine = null;
            yield break;
        }

        if (enemyPrefab == null)
        {
            Debug.LogError("EnemyPrefabが設定されてないよ！");
            spawnCoroutine = null;
            yield break;
        }

        // Fusion用NetworkObjectを取得
        NetworkObject networkPrefab =
            enemyPrefab.GetComponent<NetworkObject>();

        if (networkPrefab == null)
        {
            Debug.LogError("EnemyPrefabにNetworkObjectがありません！");
            spawnCoroutine = null;
            yield break;
        }

        // 円形に敵を召喚
        for (int i = 0; i < waveCount; i++)
        {
            float angle = i * (360f / waveCount);

            Vector3 offset = new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad),
                0,
                Mathf.Sin(angle * Mathf.Deg2Rad)
            ) * 6f;

            Vector3 position = spawnPoint.position + offset;

            Debug.Log($"[PortalSystem] Runner名：{runner.gameObject.name}");
            Debug.Log($"[PortalSystem] IsRunning：{runner.IsRunning}");
            Debug.Log($"[PortalSystem] IsSharedModeMasterClient：{runner.IsSharedModeMasterClient}");
            Debug.Log($"[PortalSystem] LocalPlayer：{runner.LocalPlayer}");

            // Fusionでネットワークスポーン
            NetworkObject spawnedObject = runner.Spawn(
                networkPrefab,
                position,
                spawnPoint.rotation
            );

            if (spawnedObject == null)
            {
                Debug.LogError("ゴブリンのネットワークスポーンに失敗！");
                continue;
            }

            GameObject newEnemy = spawnedObject.gameObject;

            Debug.Log($"ゴブリンをネットワークスポーン！ {i + 1}/{waveCount}");

            // 敵出現エフェクト
            if (EnemySpawnPrefab != null)
            {
                EffekseerEmitter effect = Instantiate(
                    EnemySpawnPrefab,
                    newEnemy.transform.position,
                    newEnemy.transform.rotation
                );

                if (SpwanCount >= nowSpwan)
                {
                    effect.Play();
                }
                else
                {
                    SpwanCount++;
                }
            }

            activeEnemies.Add(newEnemy);
        }

        spawnCoroutine = null;
    }

    //=========================
    // ポータルを浄化する処理
    //=========================
    void PurifyPortal()
    {
        //-------------------------
        // 多重実行防止
        //-------------------------
        if (isPurified)
        {
            return;
        }

        //-------------------------
        // 浄化状態にする
        //-------------------------
        isPurified = true;

        Debug.Log("ポータル浄化開始");

        //-----------------
        //青ポータルを表示
        // ----------------
        bluePortalObj.SetActive(true);

        //-------------------------
        // フェード開始
        //-------------------------
        StartCoroutine(FadePortal());
    }

    //=========================
    // ポータルをフェードさせる
    //=========================
    IEnumerator FadePortal()
    {
        //-------------------------
        // フェード開始
        //-------------------------
        float timer = 0.0f;

        //------------------------
        //エフェクトを再生したか
        //------------------------
        bool effectPlayed = false;

        while (timer < fadeTime)
        {
            timer += Time.deltaTime;

            //-------------------------
            // 指定時間でエフェクト再生
            //-------------------------
            if (!effectPlayed &&
                timer >= effectPlayTime)
            {
                effectPlayed = true;

                //-------------------------
                // エフェクト生成位置
                //-------------------------
                Vector3 pos =
                    transform.position -
                    transform.forward +
                    Vector3.up;

                //-------------------------
                // エフェクト生成
                //-------------------------
                if (PurificationPrefab != null)
                {
                    EffekseerEmitter effect =
                        Instantiate(
                            PurificationPrefab,
                            pos,
                            transform.rotation);

                    //-------------------------
                    // エフェクト再生
                    //-------------------------
                    effect.Play();
                }
            }

            // 0～1に正規化
            float alpha = Mathf.Clamp01(timer / fadeTime);

            //-------------------------
            // 紫を徐々に透明にする
            //-------------------------
            SetAlpha(purpleRenderer, 1.0f - alpha);

            //-------------------------
            // 青を徐々に表示する
            //-------------------------
            SetAlpha(blueRenderer, alpha);

            yield return null;
        }

        //-------------------------
        // フェード終了
        //-------------------------
        SetAlpha(purpleRenderer, 0.0f);
        SetAlpha(blueRenderer, 1.0f);

        //-------------------------
        // 紫ポータルを非表示
        //-------------------------
        if (purplePortalObj != null)
        {
            purplePortalObj.SetActive(false);
        }

        // フェード完了後に全プレイヤーへ浄化報酬
        GivePurificationReward();

        //-------------------------
        // 一定時間後に元へ戻す
        //-------------------------
        Invoke(nameof(ResetPortal), respawnTime);
    }

    //=========================
    // 浄化報酬を全プレイヤーに配布
    //=========================
    void GivePurificationReward()
    {
        // Master Client以外は報酬を配布しない
        if (runner == null || !runner.IsRunning ||
            !runner.IsSharedModeMasterClient)
        {
            return;
        }

        // 現在参加しているプレイヤーを取得
        GameObject[] players =
            GameObject.FindGameObjectsWithTag("Player");

        int rewardCount = 0;

        foreach (GameObject player in players)
        {
            if (player == null)
            {
                continue;
            }

            PlayerStatus playerStatus =
                player.GetComponent<PlayerStatus>();

            if (playerStatus == null)
            {
                Debug.LogWarning(
                    $"【浄化報酬】{player.name} にPlayerStatusがありません。"
                );
                continue;
            }

            // 各プレイヤーにパワーを加算
            playerStatus.AddPower(purificationPower);

            rewardCount++;

            Debug.Log(
                $"【浄化報酬】{player.name} に " +
                $"{purificationPower} パワーを付与しました。"
            );
        }

        Debug.Log(
            $"【ポータル浄化報酬】配布完了！ " +
            $"{rewardCount}人に合計 {purificationPower} ポイントずつ付与しました。"
        );
    }

    //=========================
    // Renderer配列のアルファ値を変更
    //=========================
    void SetAlpha(Renderer[] renderers, float alpha)
    {
        if (renderers == null)
        {
            return;
        }

        foreach (Renderer r in renderers)
        {
            if (r == null)
            {
                continue;
            }

            foreach (Material mat in r.materials)
            {
                Color color = mat.color;
                color.a = alpha;
                mat.color = color;
            }
        }
    }

    //=========================
    // ポータルを元に戻して敵を再召喚する処理
    //=========================
    void ResetPortal()
    {
        //-------------------------
        // 浄化状態解除
        //-------------------------
        isPurified = false;

        //-------------------------
        // 紫ポータルを表示
        //-------------------------
        purplePortalObj.SetActive(true);

        //-------------------------
        // 青ポータルを表示
        //-------------------------
        bluePortalObj.SetActive(true);

        //-------------------------
        // アルファ値初期化
        //-------------------------
        SetAlpha(purpleRenderer, 1.0f);
        SetAlpha(blueRenderer, 0.0f);

        //-------------------------
        // 最後に青を非表示
        //-------------------------
        bluePortalObj.SetActive(false);

        //-------------------------
        // 敵を再召喚
        //-------------------------
        SpawnWave();
    }
}
