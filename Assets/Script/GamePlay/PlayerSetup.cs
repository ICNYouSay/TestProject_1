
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

    // キャラクター選択が完了したかを同期する
    [Networked] public NetworkBool IsCharacterSelected { get; set; }

    public Button[] EquippedAbilities;

    // プレイヤーステータス
    [SerializeField]
    private PlayerStatus playerStatus;

    // キャラクター初期化済みかどうか
    private bool isCharacterInitialized = false;

    public override void Spawned()
    {
        // 自分が操作するプレイヤーならGameDataから選んだ番号を入れる
        if (Object.HasInputAuthority)
        {
            int selectedID = GameData.SelectedCharacterIndex;

            if (allCharacterData == null ||
                selectedID < 0 ||
                selectedID >= allCharacterData.Length)
            {
                Debug.LogError("[PlayerSetup] 選択されたキャラクターIDが不正です！");
                return;
            }

            SelectedCharacterID = selectedID;

            // キャラクターIDの設定後に選択完了を通知
            IsCharacterSelected = true;

            // アビリティアイコンの設定
            if (GameData.EquippedAbilities != null &&
                abilityList != null &&
                abilityList.abilities != null)
            {
                EquipAbilityManager equipManager = null;

                GameObject abilityObject =
                    GameObject.FindGameObjectWithTag("AbilityList");

                if (abilityObject != null)
                {
                    equipManager =
                        abilityObject.GetComponent<EquipAbilityManager>();
                }

                if (equipManager != null)
                {
                    for (int i = 0; i < GameData.EquippedAbilities.Length; i++)
                    {
                        int abilityIndex = GameData.EquippedAbilities[i];

                        if (abilityIndex >= 0 &&
                            abilityIndex < abilityList.abilities.Length)
                        {
                            equipManager.SetEquipAbility(
                                i,
                                abilityList.abilities[abilityIndex].abilityIcon
                            );
                        }
                    }
                }
            }
        }

        // PlayerControllerを取得
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }
    }

    public override void Render()
    {
        // キャラクター選択が完了するまで待つ
        if (!IsCharacterSelected)
        {
            return;
        }

        // すでに初期化済みなら何もしない
        if (isCharacterInitialized)
        {
            return;
        }

        InitializePlayer();
    }

    private void InitializePlayer()
    {
        // キャラクターIDの範囲確認
        if (allCharacterData == null ||
            SelectedCharacterID < 0 ||
            SelectedCharacterID >= allCharacterData.Length)
        {
            Debug.LogError("[PlayerSetup] キャラクターIDが範囲外です！");
            return;
        }

        CharacterData data = allCharacterData[SelectedCharacterID];

        if (data == null)
        {
            Debug.LogError("[PlayerSetup] CharacterDataが設定されていません！");
            return;
        }

        if (data.modelPrefab == null)
        {
            Debug.LogError("[PlayerSetup] modelPrefabが設定されていません！");
            return;
        }

        if (modelContainer == null)
        {
            Debug.LogError("[PlayerSetup] modelContainerが設定されていません！");
            return;
        }

        if (playerController == null)
        {
            Debug.LogError("[PlayerSetup] PlayerControllerが見つかりません！");
            return;
        }

        if (playerStatus == null)
        {
            Debug.LogError("[PlayerSetup] PlayerStatusが設定されていません！");
            return;
        }

        // NetworkMecanimAnimatorを取得
        NetworkMecanimAnimator networkAnimator =
            GetComponent<NetworkMecanimAnimator>();

        // プレイヤーステータスを設定
        playerStatus.Initialize(data);

        // 見た目モデルを生成
        GameObject model = Instantiate(data.modelPrefab, modelContainer);

        // 生成したモデルからAnimatorを取得
        Animator modelAnimator =
            model.GetComponentInChildren<Animator>(true);

        if (modelAnimator == null)
        {
            Debug.LogError("[PlayerSetup] 生成したモデルにAnimatorがありません！");
            return;
        }

        // NetworkMecanimAnimatorにAnimatorを設定
        if (networkAnimator != null)
        {
            networkAnimator.Animator = modelAnimator;
        }
        else
        {
            Debug.LogError("[PlayerSetup] NetworkMecanimAnimatorが見つかりません！");
        }

        // PlayerControllerの初期化
        playerController.InitializeCharacter(
            SelectedCharacterID,
            modelAnimator
        );

        // キャラクターの回転補正
        playerController.modelRotationOffset = data.rotateoffset;

        // 自分が操作するプレイヤーだけカメラを設定
        if (Object.HasInputAuthority)
        {
            if (CameraManager.Instance != null)
            {
                CameraManager.Instance.SetTarget(
                    playerController.transform
                );
            }
            else
            {
                Debug.LogError("[PlayerSetup] CameraManager.Instanceがありません！");
            }
        }

        // 初期位置を設定
        playerController.transform.position =
            new Vector3(
                Random.Range(-1f, 1f),
                0,
                Random.Range(-1f, 1f)
            );

        GameData.UIActive = true;

        isCharacterInitialized = true;

        Debug.Log(
            "[PlayerSetup] キャラクター初期化完了: " + data.name
        );
    }
}
