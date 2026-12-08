
using UnityEngine;

// ボスのアニメーションイベントを受け取るクラス
public class BossAnimationEventReceiver : MonoBehaviour
{
    private BossEnemy boss;

    private void Awake()
    {
        boss = GetComponentInParent<BossEnemy>();
    }

    // StandPose開始時
    public void StandPoseInvincibleStart()
    {
        if (boss != null)
        {
            boss.StartStandPoseInvincibility();
        }
    }

    // StandPose終了時
    public void StandPoseInvincibleEnd()
    {
        if (boss != null)
        {
            boss.EndStandPoseInvincibility();
        }
    }
}
