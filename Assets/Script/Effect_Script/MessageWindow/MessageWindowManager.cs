using System.Collections;
using TMPro;
using UnityEngine;

public class MessageWindowManager : MonoBehaviour
{
    //シングルトン
    public static MessageWindowManager Instance;

    [Header("プレイヤーウィンドウ")]
    [SerializeField] private GameObject playerWindow;
    [SerializeField] private TextMeshProUGUI playerText;

    [Header("ボスウィンドウ")]
    [SerializeField] private GameObject bossWindow;
    [SerializeField] private TextMeshProUGUI bossText;

    private Coroutine playerRoutine;// プレイヤーメッセージ表示用のコルーチン
    private Coroutine bossRoutine;// ボスメッセージ表示用のコルーチン

    // ウィンドウの表示状態を管理するフラグ
    private bool isPlayerShowing = false;
    private bool isBossShowing = false;

    private void Awake()
    {
        // シングルトンの設定
        Instance = this;

        // 初期状態ではウィンドウを非表示にする
        playerWindow.SetActive(false);
        bossWindow.SetActive(false);
    }

    /// プレイヤーメッセージ表示
    public void ShowPlayerMessage(string message, float time = 2f)
    {
        // 表示中なら何もしない
        if (isPlayerShowing)
            return;

        // 既に表示中のコルーチンがあれば停止する
        if (playerRoutine != null)
            StopCoroutine(playerRoutine);

        // 新しいコルーチンを開始する
        playerRoutine = StartCoroutine(PlayerRoutine(message, time));
    }

    /// ボスメッセージ表示
    public void ShowBossMessage(string message, float time = 3f)
    {
        // 表示中なら何もしない
        if (isBossShowing)
            return;

        // 既に表示中のコルーチンがあれば停止する
        if (bossRoutine != null)
            StopCoroutine(bossRoutine);

        // 新しいコルーチンを開始する
        bossRoutine = StartCoroutine(BossRoutine(message, time));
    }

    /// プレイヤーメッセージ表示用のコルーチン
    private IEnumerator PlayerRoutine(string message, float time)
    {
        // メッセージを設定してウィンドウを表示
        isPlayerShowing = true;

        // メッセージを設定してウィンドウを表示
        playerText.text = message;
        playerWindow.SetActive(true);

        // 一定時間待機
        yield return new WaitForSeconds(time);

        // ウィンドウを非表示にしてコルーチンを終了
        playerWindow.SetActive(false);

        // ウィンドウの表示状態を更新
        isPlayerShowing = false;
        playerRoutine = null;
    }

    /// ボスメッセージ表示用のコルーチン
    private IEnumerator BossRoutine(string message, float time)
    {
        // メッセージを設定してウィンドウを表示
        isBossShowing = true;

        // メッセージを設定してウィンドウを表示
        bossText.text = message;
        bossWindow.SetActive(true);

        // 一定時間待機
        yield return new WaitForSeconds(time);

        // ウィンドウを非表示にしてコルーチンを終了
        bossWindow.SetActive(false);

        // ウィンドウの表示状態を更新
        isBossShowing = false;
        bossRoutine = null;
    }
}