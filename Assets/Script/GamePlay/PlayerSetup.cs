
using Fusion;
using UnityEngine;
using UnityEngine.UI;

public class PlayerSetup : NetworkBehaviour
{
    [SerializeField] private CharacterData[] allCharacterData;
    [SerializeField] private AbilityList abilityList;
    [SerializeField] private Transform modelContainer;

    [Header("プレイヤーコントローラー")]
    [SerializeField]
    private PlayerController playerController;

    // どのキャラを選んだかを同期する変数
    [Networked] public int SelectedCharacterID { get; set; }

    public Button[] EquippedAbilities;

    // プレイヤーステータス
    [SerializeField]
    private PlayerStatus playerStatus;

    public override void Spawned()
    {
        // 自分が操作するプレイヤーならGameDataから選んだ番号を入れる
        if (Object.HasInputAuthority)
        {
            SelectedCharacterID = GameData.SelectedCharacterIndex;

            for (int i = 0; i < GameData.EquippedAbilities.Length; i++)
            {
                int abilityIndex = GameData.EquippedAbilities[i];

                if (abilityIndex >= 0 && abilityIndex < abilityList.abilities.Length)
                {
                    GameObject.FindGameObjectWithTag("AbilityList")
                        .GetComponent<EquipAbilityManager>()
                        .SetEquipAbility(
                            i,
                            abilityList.abilities[abilityIndex].abilityIcon
                        );
                }
            }
        }

        // PlayerControllerを取得
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        // NetworkMecanimAnimatorを取得
        NetworkMecanimAnimator networkAnimator =
            GetComponent<NetworkMecanimAnimator>();

        // 部屋に入った瞬間（またはIDが決まった瞬間）に見た目を生成
        CharacterData data = allCharacterData[SelectedCharacterID];

        // プレイヤーステータスを設定
        playerStatus.Initialize(data);

        // 見た目モデルを生成
        GameObject model = Instantiate(data.modelPrefab, modelContainer);

        // 生成したモデルからAnimatorを取得
        Animator modelAnimator = model.GetComponentInChildren<Animator>(true);

        if (modelAnimator == null)
        {
            Debug.LogError("[PlayerSetup] 生成したモデルにAnimatorがありません！");
        }
        else
        {
            Debug.Log("[PlayerSetup] Animator取得成功！ " + modelAnimator.name);

            // NetworkMecanimAnimatorにAnimatorを設定
            if (networkAnimator != null)
            {
                networkAnimator.Animator = modelAnimator;
                Debug.Log("[PlayerSetup] NetworkMecanimAnimatorにAnimatorを設定しました！");
            }
            else
            {
                Debug.LogError("[PlayerSetup] NetworkMecanimAnimatorが見つかりません！");
            }
        }

        // PlayerControllerの初期化
        if (playerController != null)
        {
            playerController.InitializeCharacter(
                SelectedCharacterID,
                modelAnimator
            );
        }
        else
        {
            Debug.LogError("[PlayerSetup] PlayerControllerが見つかりません！");
        }

        // ステータス（コスト制限など）もこのデータから反映する
        playerController.modelRotationOffset = data.rotateoffset;

        Debug.Log($"CameraManager = {CameraManager.Instance}");
        Debug.Log($"PlayerController = {playerController}");
        Debug.Log($"HasInputAuthority = {Object.HasInputAuthority}");

        // 自分が操作するプレイヤーだけカメラを設定
        if (Object.HasInputAuthority)
        {
            Debug.Log("自分のカメラを設定");
            CameraManager.Instance.SetTarget(playerController.transform);
        }

        playerController.transform.position =
            new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f));

        GameData.UIActive = true;
    }
}
