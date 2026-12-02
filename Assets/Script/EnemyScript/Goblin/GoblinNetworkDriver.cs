
using UnityEngine;
using Fusion;

[RequireComponent(typeof(NetworkObject))]
public class GoblinNetworkDriver : NetworkBehaviour
{
    private GoblinEnemy goblin;

    private bool awakeLogged;
    private bool tickLogged;
    private bool authorityLogged;

    private void Awake()
    {
        goblin = GetComponent<GoblinEnemy>();

        Debug.Log(
            $"[GoblinDriver] Awake! " +
            $"GoblinEnemy={(goblin != null ? "あり" : "なし")}"
        );

        awakeLogged = true;
    }

    public override void FixedUpdateNetwork()
    {
        if (!tickLogged)
        {
            Debug.Log(
                $"[GoblinDriver] FixedUpdateNetwork実行！ " +
                $"StateAuthority={Object.HasStateAuthority}"
            );

            tickLogged = true;
        }

        if (!Object.HasStateAuthority)
            return;

        if (!authorityLogged)
        {
            Debug.Log("[GoblinDriver] StateAuthority確認！");
            authorityLogged = true;
        }

        if (goblin == null)
            goblin = GetComponent<GoblinEnemy>();

        if (goblin == null)
        {
            Debug.LogError("[GoblinDriver] GoblinEnemyが見つかりません！");
            return;
        }

        goblin.NetworkTick(Runner.DeltaTime);
    }
}
