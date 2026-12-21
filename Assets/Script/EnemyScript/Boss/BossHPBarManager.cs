using UnityEngine;
using UnityEngine.UI;

public class BossHPBarManager : MonoBehaviour
{
    public BossEnemy targetBoss; // ここにボス（BoosRoot）をセットする
    public Image hpBarFill;      // 画面上のHPバーの画像

    private BossStatus bossStatus;

    void Start()
    {
        // もしインスペクターでボスが入っていなければ、自動で探す
        if (targetBoss == null)
        {
            targetBoss = FindFirstObjectByType<BossEnemy>();
        }

        if (targetBoss != null)
        {
            bossStatus = targetBoss.GetComponent<BossStatus>();
        }
    }

    void Update()
    {
        // もしボスがまだ見つかっていなければ、毎フレーム探す
        if (bossStatus == null && targetBoss != null)
        {
            bossStatus = targetBoss.GetComponent<BossStatus>();
        }

        if (targetBoss == null || hpBarFill == null || bossStatus == null)
            return;

        // NetworkObjectがまだSpawnされていない
        if (bossStatus.Object == null)
            return;

        if (!bossStatus.Object.IsValid)
            return;

        // HPバーの更新
        if (bossStatus.MaxHP <= 0)
            return;

        // HPバーの割合を計算して更新
        float ratio = bossStatus.CurrentHP / bossStatus.MaxHP;
        hpBarFill.fillAmount = Mathf.Clamp01(ratio);
    }
}