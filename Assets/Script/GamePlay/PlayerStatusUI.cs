
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Fusion;

public class PlayerStatusUI : MonoBehaviour
{
    [Header("HP表示")]
    [SerializeField] private Image hpBar;
    [SerializeField] private TMP_Text hpText;

    [Header("パワー表示")]
    [SerializeField] private TMP_Text powerText;

    private PlayerStatus localPlayerStatus;

    private void Update()
    {
        // 自分のプレイヤーを取得
        if (localPlayerStatus == null)
        {
            FindLocalPlayer();
        }

        if (localPlayerStatus == null)
        {
            return;
        }

        // HPの現在値と最大値を取得
        float currentHP = localPlayerStatus.currentHP;
        float maxHP = localPlayerStatus.maxHP;

        // HPの数値を更新
        if (hpText != null)
        {
            hpText.text =
                $"{Mathf.CeilToInt(currentHP)}/{Mathf.CeilToInt(maxHP)}";

            Debug.Log(
                $"【HP UI確認】現在HP={currentHP} / 最大HP={maxHP} / 表示={hpText.text}"
            );
        }

        // HPバーの長さを更新
        if (hpBar != null && maxHP > 0)
        {
            hpBar.fillAmount = Mathf.Clamp01(currentHP / maxHP);
        }

        // パワーの数値を更新
        if (powerText != null)
        {
            powerText.text =
                Mathf.FloorToInt(localPlayerStatus.Power).ToString();
        }
    }

    // 自分のプレイヤーを探す
    private void FindLocalPlayer()
    {
        PlayerStatus[] players =
            FindObjectsByType<PlayerStatus>(FindObjectsSortMode.None);

        foreach (PlayerStatus player in players)
        {
            if (player == null || player.Object == null)
            {
                continue;
            }

            // 自分がStateAuthorityを持つプレイヤーを取得
            if (player.Object.HasStateAuthority)
            {
                localPlayerStatus = player;

                Debug.Log("【UI】自分のPlayerStatusを取得しました！");
                break;
            }
        }
    }
}
