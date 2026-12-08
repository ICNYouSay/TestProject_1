
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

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
    private ICharacterLogic _currentLogic; // 現在のキャラロジック

    private bool normalAttackInput = false;
    private bool uniqueSkillAInput = false;
    private bool uniqueSkillBInput = false;

    private PlayerSetup playerSetup;

    private Gamepad gamepad;

    // 行動速度バフ用変数
    private Coroutine actionSpeedCoroutine; // 行動速度バフの時間管理
    private float originalMoveSpeed;         // 元の移動速度
    private float originalAnimatorSpeed = 1.0f; // 元のアニメーション速度

    // 攻撃判定の速度バフ用変数
    private SkillHitbox[] skillHitboxes; // プレイヤーの攻撃判定を管理

    void Start()
    {
    }

    public override void Spawned()
    {
        playerSetup = GetComponent<PlayerSetup>();
        controller = GetComponent<CharacterController>();

        // 子だけでなく、自分自身や親からAnimatorを探す
        anim = GetComponentInChildren<Animator>();
        if (anim == null) anim = GetComponent<Animator>();
        if (anim == null) anim = GetComponentInParent<Animator>();
        if (anim == null) anim = transform.root.GetComponentInChildren<Animator>();

        _ncc = GetComponent<NetworkCharacterController>();

        // 元の速度を保存
        originalMoveSpeed = moveSpeed;
        originalAnimatorSpeed = anim != null ? anim.speed : 1.0f;

        // 攻撃判定を取得
        skillHitboxes = GetComponentsInChildren<SkillHitbox>(true);

        // キャラIDに応じてロジッククラスを生成してセットする
        switch (playerSetup.SelectedCharacterID)
        {
            case 0:
                _currentLogic = new CailLogic();
                _currentLogic.Initialize(GetComponentInChildren<Cail_Animation>());
                break;
            case 1:
                _currentLogic = new MichaelLogic();
                _currentLogic.Initialize(GetComponentInChildren<Michael_Animation>());
                break;
            case 2:
                _currentLogic = new StraLogic();
                _currentLogic.Initialize(GetComponentInChildren<Stra_Animation>());
                break;
            case 3:
                _currentLogic = new RapcaLogic();
                _currentLogic.Initialize(GetComponentInChildren<Rapca_Animation>());
                break;
        }
    }

    // 行動速度バフ処理
    public void ApplyActionSpeedBuff(float duration, float multiplier)
    {
        // すでにバフ中なら、前の時間処理を停止
        if (actionSpeedCoroutine != null)
        {
            StopCoroutine(actionSpeedCoroutine);
        }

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

        Debug.Log("【行動速度バフ】速度アップ！ " + multiplier + "倍 / " + duration + "秒");

        // 効果時間の管理を開始
        actionSpeedCoroutine = StartCoroutine(ActionSpeedBuffCoroutine(duration));
    }

    // 行動速度アップバフの効果時間管理
    private IEnumerator ActionSpeedBuffCoroutine(float duration)
    {
        yield return new WaitForSeconds(duration);

        // 元の速度に戻す
        moveSpeed = originalMoveSpeed;

        if (anim != null)
        {
            anim.speed = originalAnimatorSpeed;
        }

        // 攻撃判定の時間を元に戻す
        if (skillHitboxes != null)
        {
            foreach (SkillHitbox hitbox in skillHitboxes)
            {
                if (hitbox != null)
                {
                    hitbox.SetActionSpeedMultiplier(1.0f);
                }
            }
        }

        actionSpeedCoroutine = null;

        Debug.Log("【行動速度バフ】効果終了");
    }

    private void Update()
    {
        // 現在接続されているGamepadを取得
        gamepad = Gamepad.current;

        if (gamepad != null)
        {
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


        if (uniqueSkillAInput)
        {
            _currentLogic?.UniqueSkillA(_ncc);
            uniqueSkillAInput = false; // 入力フラグをリセット
        }

        if (uniqueSkillBInput)
        {
            _currentLogic?.UniqueSkillB(_ncc);
            uniqueSkillBInput = false; // 入力フラグをリセット
        }

        if (normalAttackInput)
        {
            _currentLogic?.NormalAttack(_ncc);
            normalAttackInput = false; // 入力フラグをリセット
        }

        if (anim != null && anim.GetBool("CanWalk") == true)
        {
            PlayerWalk();
        }
        else if (anim == null)
        {
            // Animatorがないキャラならそのまま歩かせる
            PlayerWalk();
        }

        //もしY座標が一定値以下になったら、キャラクターをリスポーンさせる
        if (transform.position.y <= -10)
        {
            transform.position = new Vector3(0, 5, 0);
        }

    }
}
