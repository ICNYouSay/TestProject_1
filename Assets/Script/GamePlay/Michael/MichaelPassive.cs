
using UnityEngine;

// マイケル専用パッシブ「新米ボクサーの火事場の底力」
public class MichaelPassive : MonoBehaviour
{
    // 攻撃者のキャラクターを確認
    private PlayerStatus playerStatus;

    private void Awake()
    {
        playerStatus = GetComponent<PlayerStatus>();
    }

    // ダメージ計算用の倍率
    public float GetDamageMultiplier(BossStatus bossStatus)
    {
        // PlayerStatusが取得できない場合
        if (playerStatus == null)
            playerStatus = GetComponent<PlayerStatus>();

        if (playerStatus == null || playerStatus.CharacterData == null)
            return 1.0f;

        // マイケル以外には適用しない
        if (playerStatus.CharacterData.characterName != "マイケル")
            return 1.0f;

        if (bossStatus == null || bossStatus.MaxHP <= 0)
            return 1.0f;

        // ボスの残りHP割合を計算
        float hpRate =
            bossStatus.CurrentHP / bossStatus.MaxHP;

        // HP割合に応じて攻撃倍率を変更
        if (hpRate <= 0.25f)
        {
            return 1.3f;
        }
        else if (hpRate <= 0.50f)
        {
            return 1.2f;
        }
        else if (hpRate <= 0.75f)
        {
            return 1.1f;
        }

        return 1.0f;
    }
}
