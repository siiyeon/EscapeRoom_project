using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("이동 속도 설정")]
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 6.0f;

    [Header("달리기 게이지 (숨참)")]
    public float sprintSeconds = 1.5f;        // 이 시간(초)만 달리면 게이지가 가득 차서 숨이 찬다 (약 9m)
    public float recoverSeconds = 5f;         // 가득 찬 게이지가 비는 데 걸리는 시간 (달리지 않을 때)
    [Range(0f, 1f)] public float recoverBelow = 0f;    // 숨이 찬 뒤에는 게이지가 여기까지(0 = 완전히 빌 때까지) 내려와야 다시 달릴 수 있다 (그 전엔 걷기만)
    public float exhaustedSpeedScale = 0.8f;  // 숨이 찼을 때 걷는 속도 배율 (헉헉대며 느려짐)

    /// <summary>달리기 게이지 0~1 (1 = 숨이 턱까지 참). 화면 아래 게이지가 이 값을 보여준다.</summary>
    public static float Exertion { get; private set; }
    /// <summary>게이지를 다 써서 잠시 달릴 수 없는 상태</summary>
    public static bool Exhausted { get; private set; }
    public float crouchSpeed = 2.0f;
    public float gravity = -20f;         // 체감상 덜 붕 뜨도록 중력 가속도를 현실감 있게 조정

    [Header("점프 설정")]
    public float jumpHeight = 1.5f;
    public float groundCheckDistance = 0.2f; // 바닥 감지 여유 거리
    public LayerMask groundMask = ~0;        // 기본값: 모든 레이어 감지

    [Header("웅크리기 높이 설정")]
    public float standingHeight = 2.0f;
    public float crouchHeight = 1.0f;
    public float standingCamY = 0.6f;
    public float crouchCamY = 0.0f;
    public float crouchTransitionSpeed = 10f;

    [Header("시점 회전 설정")]
    public Transform cameraTransform;
    public float mouseSensitivity = 0.1f;
    public float maxLookUpAngle = 80.0f;
    public float maxLookDownAngle = -80.0f;

    private CharacterController controller;
    private Vector3 verticalVelocity;
    private float cameraPitch = 0f;
    private bool isCrouching = false;
    private bool isGrounded = false;
    private AudioSource footsteps;

    // 연출(예: 셔터가 떨어진 뒤 고개 돌리기)에서 시점을 직접 정할 때 사용
    public float Yaw => transform.eulerAngles.y;
    public float Pitch => cameraPitch;

    /// <summary>몸 방향(yaw)과 고개 각도(pitch, 아래가 +)를 바로 설정한다. 다시 조작할 때 시점이 튀지 않게 저장도 함께.</summary>
    public void SetLook(float yaw, float pitch)
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        cameraPitch = Mathf.Clamp(pitch, maxLookDownAngle, maxLookUpAngle);
        if (cameraTransform != null) cameraTransform.localEulerAngles = new Vector3(cameraPitch, 0f, 0f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStamina() { Exertion = 0f; Exhausted = false; }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        controller.height = standingHeight;
        controller.center = Vector3.zero;

        AudioClip footstepClip = Resources.Load<AudioClip>("Audio/PlayerFootsteps");
        if (footstepClip != null)
        {
            footsteps = gameObject.AddComponent<AudioSource>();
            footsteps.playOnAwake = false;
            footsteps.clip = footstepClip;
            footsteps.loop = true;
            footsteps.volume = 0.5f;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        CheckGrounded();
        HandleCrouch();
        LookAround();
        Move();
    }

    // 캡슐 아래쪽 반구 중심에서 아래로 SphereCast 해서 바닥 감지
    // (SphereCast는 시작 시점에 겹쳐 있는 자기 자신의 콜라이더를 무시하므로 자기 몸에 걸리지 않음)
    void CheckGrounded()
    {
        float castRadius = controller.radius * 0.95f;
        Vector3 bottomSphereCenter = transform.TransformPoint(controller.center)
                                     + Vector3.down * (controller.height / 2f - controller.radius);
        float castDistance = controller.skinWidth + groundCheckDistance + (controller.radius - castRadius);

        isGrounded = controller.isGrounded ||
                     Physics.SphereCast(bottomSphereCenter, castRadius, Vector3.down, out _, castDistance, groundMask, QueryTriggerInteraction.Ignore);

        // 바닥에 안정적으로 붙어있을 때 아래 방향 누적 가속도 초기화
        if (isGrounded && verticalVelocity.y < 0)
        {
            verticalVelocity.y = -2f;
        }
    }

    void HandleCrouch()
    {
        if (Keyboard.current == null) return;

        isCrouching = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed;

        float targetHeight = isCrouching ? crouchHeight : standingHeight;
        float targetCamY = isCrouching ? crouchCamY : standingCamY;

        controller.height = Mathf.Lerp(controller.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);
        // 피벗은 서 있을 때 캡슐 중앙 → 높이가 줄어도 발바닥 위치가 고정되도록 중심을 내림
        controller.center = new Vector3(0, (controller.height - standingHeight) / 2f, 0);

        if (cameraTransform != null)
        {
            Vector3 camPos = cameraTransform.localPosition;
            camPos.y = Mathf.Lerp(camPos.y, targetCamY, Time.deltaTime * crouchTransitionSpeed);
            cameraTransform.localPosition = camPos;
        }
    }

    void LookAround()
    {
        if (Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseDelta.x);

        cameraPitch -= mouseDelta.y;
        cameraPitch = Mathf.Clamp(cameraPitch, maxLookDownAngle, maxLookUpAngle);

        if (cameraTransform != null)
        {
            cameraTransform.localEulerAngles = new Vector3(cameraPitch, 0f, 0f);
        }
    }

    void Move()
    {
        if (Keyboard.current == null)
        {
            StopFootsteps();
            return;
        }

        // WASD 수평 이동
        float x = 0f;
        float z = 0f;

        if (Keyboard.current.wKey.isPressed) z += 1f;
        if (Keyboard.current.sKey.isPressed) z -= 1f;
        if (Keyboard.current.aKey.isPressed) x -= 1f;
        if (Keyboard.current.dKey.isPressed) x += 1f;

        float currentSpeed = walkSpeed;
        bool sprinting = false;
        if (isCrouching)
        {
            currentSpeed = crouchSpeed;
        }
        else if (Keyboard.current.leftShiftKey.isPressed && z > 0 && !Exhausted)
        {
            currentSpeed = sprintSpeed;
            sprinting = true;
        }
        else if (Exhausted)
        {
            currentSpeed = walkSpeed * exhaustedSpeedScale;
        }
        UpdateExertion(sprinting && isGrounded);

        Vector3 move = (transform.right * x + transform.forward * z).normalized;
        Vector3 positionBeforeMove = transform.position;
        controller.Move(move * currentSpeed * Time.deltaTime);
        Vector3 displacement = transform.position - positionBeforeMove;
        displacement.y = 0f;

        // 점프: 바닥에 있고 웅크리지 않았을 때 발동
        if (Keyboard.current.spaceKey.wasPressedThisFrame && isGrounded && !isCrouching)
        {
            verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        // 중력 계산 및 수직 이동 적용
        verticalVelocity.y += gravity * Time.deltaTime;
        CollisionFlags verticalCollision = controller.Move(verticalVelocity * Time.deltaTime);

        bool walkingOnGround = (verticalCollision & CollisionFlags.Below) != 0 && verticalVelocity.y <= 0f;
        UpdateFootsteps(walkingOnGround && move.sqrMagnitude > 0f && displacement.sqrMagnitude > 0.00000001f, currentSpeed);
    }

    // 달리면 게이지가 차고, 가득 차면 숨이 차서 게이지가 0이 될 때까지 걷기만 가능하다
    void UpdateExertion(bool sprinting)
    {
        if (sprinting) Exertion = Mathf.Min(1f, Exertion + Time.deltaTime / Mathf.Max(0.1f, sprintSeconds));
        else Exertion = Mathf.Max(0f, Exertion - Time.deltaTime / Mathf.Max(0.1f, recoverSeconds));

        if (!Exhausted && Exertion >= 1f)
        {
            Exhausted = true;
            GameHUD.Say("하아… 하아… 숨차…", 2.4f);
        }
        else if (Exhausted && Exertion <= recoverBelow)
        {
            Exhausted = false;
        }
    }

    void UpdateFootsteps(bool isMovingOnGround, float movementSpeed)
    {
        if (footsteps == null) return;
        if (!isMovingOnGround)
        {
            StopFootsteps();
            return;
        }

        footsteps.pitch = walkSpeed > 0f ? movementSpeed / walkSpeed : 1f;
        footsteps.volume = isCrouching ? 0.25f : 0.5f;
        if (!footsteps.isPlaying) footsteps.Play();
    }

    void OnDisable()
    {
        StopFootsteps();
    }

    void StopFootsteps()
    {
        if (footsteps != null && footsteps.isPlaying) footsteps.Stop();
    }
}
