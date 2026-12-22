
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : NetworkBehaviour
{
    [Header("移動設定")]
    public float moveSpeed = 5.0f;
    public float turnSpeed = 10.0f;

    [Header("モデルの向き補正")]
    public float modelRotationOffset = 0f;

    private CharacterController controller;
    private Animator anim;

    private NetworkCharacterController _ncc;
    private ICharacterLogic _currentLogic;

    private bool normalAttackInput = false;
    private bool uniqueSkillAInput = false;
    private bool uniqueSkillBInput = false;

    private PlayerSetup playerSetup;

    private Gamepad gamepad;

    // 行動速度バフ用変数
    private float originalMoveSpeed;
    private float originalAnimatorSpeed = 1.0f;

    // 攻撃判定の速度バフ用変数
    private SkillHitbox[] skillHitboxes;

    private bool AbilityMenuOpen = false;

    private bool isCharacterInitialized = false;

    // 通常攻撃アニメーション同期用
    [Networked]
    public int NormalAttackSequence { get; set; }

    private int lastNormalAttackSequence = 0;

    // カイルのスキルアニメーション同期用
    // 0: 通常状態
    // 1: グングニル準備
    // 2: グングニルジャンプ
    // 3: ワイバーン準備
    // 4: ワイバーンジャンプ
    [Networked]
    public int CailSkillAnimationState { get; set; }

    private int lastCailSkillAnimationState = -1;

    private Cail_Animation cailAnimation;

    // マイケルのスキルアニメーション同期用
    // 0: 通常状態
    // 1: G.O.ストレート
    // 2: K.O.スターパンチ
    [Networked]
    public int MichaelSkillAnimationState { get; set; }

    private int lastMichaelSkillAnimationState = -1;

    private Michael_Animation michaelAnimation;

    // ストラの通常攻撃アニメーション同期用
    [Networked]
    public int StraNormalAttackSequence { get; set; }

    [Networked]
    public int StraNormalAttackComboStep { get; set; }

    private int lastStraNormalAttackSequence = 0;
    private Stra_Animation straAnimation;

    // ストラのスキルアニメーション同期用
    // 1: JudgmentRay
    // 2: GenerateNine
    [Networked]
    public int StraSkillAnimationSequence { get; set; }

    [Networked]
    public int StraSkillAnimationState { get; set; }

    private int lastStraSkillAnimationSequence = 0;

    // ラピカの通常攻撃アニメーション同期用
    [Networked]
    public int RapcaNormalAttackSequence { get; set; }

    [Networked]
    public int RapcaNormalAttackComboStep { get; set; }

    private int lastRapcaNormalAttackSequence = 0;
    private Rapca_Animation rapcaAnimation;

    // ラピカのスキルアニメーション同期用
    // 1: TimeMagic
    // 2: Hope
    [Networked]
    public int RapcaSkillAnimationSequence { get; set; }

    [Networked]
    public int RapcaSkillAnimationState { get; set; }

    private int lastRapcaSkillAnimationSequence = 0;

    // 自分のプレイヤーかどうか
    public bool IsLocalPlayer
    {
        get
        {
            return Object != null && Object.HasInputAuthority;
        }
    }

    void Start()
    {
    }

    public override void Spawned()
    {
        playerSetup = GetComponent<PlayerSetup>();
        controller = GetComponent<CharacterController>();

        _ncc = GetComponent<NetworkCharacterController>();

        // 元の速度を保存
        originalMoveSpeed = moveSpeed;

        // 初期の攻撃回数を記録
        lastNormalAttackSequence = NormalAttackSequence;
        lastStraNormalAttackSequence = StraNormalAttackSequence;
        lastStraSkillAnimationSequence = StraSkillAnimationSequence;
        lastRapcaNormalAttackSequence = RapcaNormalAttackSequence;
        lastRapcaSkillAnimationSequence = RapcaSkillAnimationSequence;
    }

    // PlayerSetupからモデル生成後に呼び出される初期化処理
    public void InitializeCharacter(int characterID, Animator modelAnimator)
    {
        if (isCharacterInitialized)
            return;

        anim = modelAnimator;

        if (anim == null)
        {
            Debug.LogError("[PlayerController] Animatorが取得できません！");
            return;
        }

        // 元のアニメーション速度を保存
        originalAnimatorSpeed = anim.speed;

        // 攻撃判定を取得
        skillHitboxes = GetComponentsInChildren<SkillHitbox>(true);

        // キャラIDに応じてロジッククラスを生成してセットする
        switch (characterID)
        {
            case 0:
                cailAnimation = GetComponentInChildren<Cail_Animation>();

                _currentLogic = new CailLogic();
                _currentLogic.Initialize(cailAnimation);

                lastCailSkillAnimationState = -1;
                break;

            case 1:
                michaelAnimation = GetComponentInChildren<Michael_Animation>();

                _currentLogic = new MichaelLogic();
                _currentLogic.Initialize(michaelAnimation);

                lastMichaelSkillAnimationState = -1;
                break;

            case 2:
                straAnimation = GetComponentInChildren<Stra_Animation>();

                _currentLogic = new StraLogic();
                _currentLogic.Initialize(straAnimation);

                lastStraNormalAttackSequence = StraNormalAttackSequence;
                lastStraSkillAnimationSequence = StraSkillAnimationSequence;
                break;

            case 3:
                rapcaAnimation = GetComponentInChildren<Rapca_Animation>();

                _currentLogic = new RapcaLogic();
                _currentLogic.Initialize(rapcaAnimation);

                lastRapcaNormalAttackSequence = RapcaNormalAttackSequence;
                lastRapcaSkillAnimationSequence = RapcaSkillAnimationSequence;
                break;

            default:
                Debug.LogError("[PlayerController] 不正なキャラクターIDです！ ID：" + characterID);
                return;
        }

        isCharacterInitialized = true;

        Debug.Log("[PlayerController] キャラクター初期化完了！ ID：" + characterID);
    }

    // ネットワーク同期された行動速度倍率を反映
    public void SetActionSpeedMultiplier(float multiplier)
    {
        // 移動速度を変更
        moveSpeed = originalMoveSpeed * multiplier;

        // アニメーション速度を変更
        if (anim != null)
        {
            anim.speed = originalAnimatorSpeed * multiplier;
        }

        // 攻撃判定の時間も行動速度に合わせる
        if (skillHitboxes != null)
        {
            foreach (SkillHitbox hitbox in skillHitboxes)
            {
                if (hitbox != null)
                {
                    hitbox.SetActionSpeedMultiplier(multiplier);
                }
            }
        }

        Debug.Log("【行動速度バフ】速度変更！ " + multiplier + "倍");
    }

    private void Update()
    {
        // 現在接続されているGamepadを取得
        gamepad = Gamepad.current;

        if (gamepad != null)
        {
            if (gamepad.leftShoulder.wasPressedThisFrame)
            {
                AbilityMenuOpen = true;
                GameObject.Find("AbilityChoiceUI").GetComponent<AbilityUseManager>().OpenAbilityUseMenu();
            }
            else if (gamepad.leftShoulder.wasReleasedThisFrame)
            {
                AbilityMenuOpen = false;
                GameObject.Find("AbilityChoiceUI").GetComponent<AbilityUseManager>().CloseAbilityUseMenu();
            }

            if (AbilityMenuOpen)
            {
                GameObject.Find("AbilityChoiceUI").GetComponent<AbilityUseManager>().UpdateCursor(gamepad.rightStick.ReadValue());
            }
            else
            {
                GameObject.Find("MeinCamera").GetComponent<CameraController>().UpdateForGamePad(gamepad.rightStick.ReadValue());
            }

            if (gamepad.buttonSouth.wasPressedThisFrame)
            {
                uniqueSkillAInput = true;
            }
            else if (gamepad.buttonEast.wasPressedThisFrame)
            {
                uniqueSkillBInput = true;
            }
            else if (gamepad.buttonWest.wasPressedThisFrame)
            {
                normalAttackInput = true;
            }
        }
        else
        {
            if (Input.GetKeyDown(KeyCode.Z))
            {
                AbilityMenuOpen = true;
                GameObject.Find("AbilityChoiceUI").GetComponent<AbilityUseManager>().OpenAbilityUseMenu();
            }
            else if (Input.GetKeyUp(KeyCode.Z))
            {
                AbilityMenuOpen = false;
                GameObject.Find("AbilityChoiceUI").GetComponent<AbilityUseManager>().CloseAbilityUseMenu();
            }

            if (AbilityMenuOpen)
            {
                GameObject.Find("AbilityChoiceUI").GetComponent<AbilityUseManager>().UpdateCursor(new Vector2(0, 0));
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                uniqueSkillAInput = true;
            }
            else if (Input.GetKeyDown(KeyCode.Q))
            {
                uniqueSkillBInput = true;
            }

            if (Input.GetMouseButtonDown(0))
            {
                normalAttackInput = true;
            }
        }
    }

    // ネットワーク同期されたアニメーションを各画面で再生
    public override void Render()
    {
        if (!isCharacterInitialized || anim == null)
            return;

        // 通常攻撃の同期
        if (lastNormalAttackSequence != NormalAttackSequence)
        {
            lastNormalAttackSequence = NormalAttackSequence;

            if (!Object.HasInputAuthority)
            {
                anim.ResetTrigger("Attack");
                anim.SetTrigger("Attack");

                Debug.Log("[PlayerController] 他プレイヤーの通常攻撃を再生！");
            }
        }

        // カイルのスキルアニメーション同期
        if (cailAnimation != null &&
            lastCailSkillAnimationState != CailSkillAnimationState)
        {
            lastCailSkillAnimationState = CailSkillAnimationState;

            if (!Object.HasInputAuthority)
            {
                cailAnimation.ApplyNetworkSkillState(CailSkillAnimationState);

                Debug.Log("[PlayerController] 他プレイヤーのカイルスキルを再生！ State=" + CailSkillAnimationState);
            }
        }

        // マイケルのスキルアニメーション同期
        if (michaelAnimation != null &&
            lastMichaelSkillAnimationState != MichaelSkillAnimationState)
        {
            lastMichaelSkillAnimationState = MichaelSkillAnimationState;

            if (!Object.HasInputAuthority)
            {
                michaelAnimation.ApplyNetworkSkillState(MichaelSkillAnimationState);

                Debug.Log("[PlayerController] 他プレイヤーのマイケルスキルを再生！ State=" + MichaelSkillAnimationState);
            }
        }

        // ストラの通常攻撃アニメーション同期
        if (straAnimation != null &&
            lastStraNormalAttackSequence != StraNormalAttackSequence)
        {
            lastStraNormalAttackSequence = StraNormalAttackSequence;

            if (!Object.HasInputAuthority)
            {
                straAnimation.ApplyNetworkNormalAttack(StraNormalAttackComboStep);

                Debug.Log("[PlayerController] 他プレイヤーのストラ通常攻撃を再生！ ComboStep=" + StraNormalAttackComboStep);
            }
        }

        // ストラのスキルアニメーション同期
        if (straAnimation != null &&
            lastStraSkillAnimationSequence != StraSkillAnimationSequence)
        {
            lastStraSkillAnimationSequence = StraSkillAnimationSequence;

            if (!Object.HasInputAuthority)
            {
                straAnimation.ApplyNetworkSkillState(StraSkillAnimationState);

                Debug.Log("[PlayerController] 他プレイヤーのストラスキルを再生！ State=" + StraSkillAnimationState);
            }
        }

        // ラピカの通常攻撃アニメーション同期
        if (rapcaAnimation != null &&
            lastRapcaNormalAttackSequence != RapcaNormalAttackSequence)
        {
            lastRapcaNormalAttackSequence = RapcaNormalAttackSequence;

            if (!Object.HasInputAuthority)
            {
                rapcaAnimation.ApplyNetworkNormalAttack(RapcaNormalAttackComboStep);

                Debug.Log("[PlayerController] 他プレイヤーのラピカ通常攻撃を再生！ ComboStep=" + RapcaNormalAttackComboStep);
            }
        }

        // ラピカのスキルアニメーション同期
        if (rapcaAnimation != null &&
            lastRapcaSkillAnimationSequence != RapcaSkillAnimationSequence)
        {
            lastRapcaSkillAnimationSequence = RapcaSkillAnimationSequence;

            if (!Object.HasInputAuthority)
            {
                rapcaAnimation.ApplyNetworkSkillState(RapcaSkillAnimationState);

                Debug.Log("[PlayerController] 他プレイヤーのラピカスキルを再生！ State=" + RapcaSkillAnimationState);
            }
        }
    }

    // カイルのスキルアニメーション状態をネットワークに通知
    public void NotifyCailSkillAnimation(int state)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            Debug.LogWarning("[PlayerController] StateAuthorityがないためスキル通知できません");
            return;
        }

        CailSkillAnimationState = state;

        Debug.Log("[PlayerController] カイルスキル同期 State=" + state);
    }

    // マイケルのスキルアニメーション状態をネットワークに通知
    public void NotifyMichaelSkillAnimation(int state)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            Debug.LogWarning("[PlayerController] StateAuthorityがないためマイケルスキル通知できません");
            return;
        }

        MichaelSkillAnimationState = state;

        Debug.Log("[PlayerController] マイケルスキル同期 State=" + state);
    }

    // ストラの通常攻撃アニメーションをネットワークに通知
    public void NotifyStraNormalAttackAnimation(int comboStep)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            Debug.LogWarning("[PlayerController] StateAuthorityがないためストラ通常攻撃を通知できません");
            return;
        }

        StraNormalAttackComboStep = comboStep;
        StraNormalAttackSequence++;

        Debug.Log("[PlayerController] ストラ通常攻撃同期！ ComboStep=" + comboStep);
    }

    // ストラのスキルアニメーションをネットワークに通知
    public void NotifyStraSkillAnimation(int state)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            Debug.LogWarning("[PlayerController] StateAuthorityがないためストラスキルを通知できません");
            return;
        }

        StraSkillAnimationState = state;
        StraSkillAnimationSequence++;

        Debug.Log("[PlayerController] ストラスキル同期 State=" + state);
    }

    // ラピカの通常攻撃アニメーションをネットワークに通知
    public void NotifyRapcaNormalAttackAnimation(int comboStep)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            Debug.LogWarning("[PlayerController] StateAuthorityがないためラピカ通常攻撃を通知できません");
            return;
        }

        RapcaNormalAttackComboStep = comboStep;
        RapcaNormalAttackSequence++;

        Debug.Log("[PlayerController] ラピカ通常攻撃同期！ ComboStep=" + comboStep);
    }

    // ラピカのスキルアニメーションをネットワークに通知
    public void NotifyRapcaSkillAnimation(int state)
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            Debug.LogWarning("[PlayerController] StateAuthorityがないためラピカスキルを通知できません");
            return;
        }

        RapcaSkillAnimationState = state;
        RapcaSkillAnimationSequence++;

        Debug.Log("[PlayerController] ラピカスキル同期 State=" + state);
    }

    public void PlayerWalk()
    {
        float moveX = 0.0f;
        float moveZ = 0.0f;
        Vector2 stickInput = Vector2.zero;

        if (gamepad == null)
        {
            // WASD入力
            moveX = Input.GetAxis("Horizontal");
            moveZ = Input.GetAxis("Vertical");
        }
        else
        {
            // 左スティックの入力値を取得
            stickInput = gamepad.leftStick.ReadValue();
        }

        // カメラ基準の方向計算
        Vector3 cameraForward = Camera.main.transform.forward;
        Vector3 cameraRight = Camera.main.transform.right;
        cameraForward.y = 0;
        cameraRight.y = 0;

        Vector3 inputDir = Vector3.zero;

        if (gamepad == null)
        {
            inputDir = (cameraForward.normalized * moveZ + cameraRight.normalized * moveX).normalized;
        }
        else
        {
            inputDir = (cameraForward.normalized * stickInput.y + cameraRight.normalized * stickInput.x).normalized;
        }

        Vector3 moveVelocity = Vector3.zero;

        if (inputDir.magnitude > 0.1f)
        {
            // 回転処理
            Quaternion targetRotation = Quaternion.LookRotation(inputDir);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Runner.DeltaTime);

            // 移動速度をセット
            moveVelocity = inputDir * moveSpeed;

            if (anim != null) anim.SetBool("isWalking", true);
        }
        else
        {
            if (anim != null) anim.SetBool("isWalking", false);
        }

        _currentLogic?.Move(_ncc, moveVelocity * Runner.DeltaTime);
    }

    public override void FixedUpdateNetwork()
    {
        // 入力権限がない場合は処理しない
        if (!Object.HasInputAuthority) return;

        Debug.Log($"[AnimationAuthority] Input={Object.HasInputAuthority}, " +
                  $"State={Object.HasStateAuthority}");

        // モデルの初期化が完了していない場合は処理しない
        if (!isCharacterInitialized) return;

        // 特殊スキルA
        if (uniqueSkillAInput)
        {
            uniqueSkillAInput = false;
            _currentLogic?.UniqueSkillA(_ncc);
        }
        // 特殊スキルB
        else if (uniqueSkillBInput)
        {
            uniqueSkillBInput = false;
            _currentLogic?.UniqueSkillB(_ncc);
        }

        // 通常攻撃
        if (normalAttackInput)
        {
            normalAttackInput = false;
            _currentLogic?.NormalAttack(_ncc);
        }

        // 通常移動（AnimatorのCanWalkパラメータがある場合のみ制御）
        if (anim != null)
        {
            if (anim.GetBool("CanWalk"))
            {
                PlayerWalk();
            }
            else
            {
                anim.SetBool("isWalking", false);
                _currentLogic?.Move(_ncc, Vector3.zero);
            }
        }
        else
        {
            PlayerWalk();
        }

        // もしY座標が一定値以下になったらキャラクターをリスポーンさせる
        if (transform.position.y <= -10)
        {
            transform.position = new Vector3(0, 5, 0);
        }
    }

    // 通常攻撃が成立したとき、ネットワーク上の攻撃回数を更新
    public void NotifyNormalAttackAnimation()
    {
        if (Object == null || !Object.HasStateAuthority)
        {
            Debug.LogWarning("[PlayerController] StateAuthorityがないため攻撃通知できません");
            return;
        }

        NormalAttackSequence++;

        Debug.Log($"[PlayerController] 通常攻撃通知！ Sequence={NormalAttackSequence}");
    }
}
