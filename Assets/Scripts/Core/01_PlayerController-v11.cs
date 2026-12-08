using UnityEngine;
using UnityEngine.InputSystem;

namespace WarmthViewfinder.Core
{
    /// <summary>
    /// 3인칭 자유 카메라 탐색 ↔ 1인칭 뷰파인더 조준 하이브리드 플레이어 컨트롤러 (v11)
    /// - 평소(Exploring): 마우스로 카메라만 자유 회전하며, WASD 입력 방향으로 캐릭터가 몸을 돌려 이동
    /// - 앉기/점프: Mixamo_Player Animator 파라미터(Walk, Run, Crouch, IsGrounded, Jump) 실시간 동기화
    /// - 카메라 조준(Aiming, 우클릭): 1인칭 눈 위치로 전환되며 캐릭터 메쉬 숨김
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class PlayerController : MonoBehaviour
    {
        // =========================================================================
        // [튜닝 가이드] 아래 인스펙터 수치만 조절해도 이동감, 회전, 3인칭 거리, 모션 반응이 바뀝니다.
        // =========================================================================

        [Header("1. 이동 및 물리 튜닝")]
        [Tooltip("평소(Exploring) 걷기 속도(m/s). 높일수록 기본 걸음이 빨라집니다.")]
        [Range(1.0f, 10.0f)]
        [SerializeField] private float walkSpeed = 3.5f;

        [Tooltip("Left Shift를 누르고 달릴 때 속도(m/s). 높일수록 달리기 속도가 빨라집니다.")]
        [Range(2.0f, 15.0f)]
        [SerializeField] private float sprintSpeed = 6.0f;

        [Tooltip("우클릭으로 카메라 조준(1인칭) 중일 때 이동 속도(m/s). 낮출수록 조준 시 차분하게 걷습니다.")]
        [Range(0.5f, 5.0f)]
        [SerializeField] private float aimWalkSpeed = 1.8f;

        [Tooltip("C 또는 Left Ctrl로 앉아서 이동할 때 속도(m/s).")]
        [Range(0.5f, 5.0f)]
        [SerializeField] private float crouchSpeed = 2.0f;

        [Tooltip("Space 점프 높이(m). 0으로 두면 점프가 비활성화됩니다.")]
        [Range(0.0f, 4.0f)]
        [SerializeField] private float jumpHeight = 1.2f;

        [Tooltip("중력 가속도(m/s^2). 음수 값이 작아질수록(예: -25) 빠르게 떨어집니다.")]
        [SerializeField] private float gravity = -19.62f;

        [Header("2. 시점 회전 및 키(높이) 튜닝")]
        [Tooltip("마우스 화면 회전 감도. 높일수록 마우스를 조금만 움직여도 카메라가 크게 회전합니다.")]
        [Range(0.02f, 1.0f)]
        [SerializeField] private float mouseSensitivity = 0.15f;

        [Tooltip("고개를 아래/위로 숙일 수 있는 최소 각도(도).")]
        [Range(-85f, -10f)]
        [SerializeField] private float pitchMin = -65f;

        [Tooltip("고개를 위로 들 수 있는 최대 각도(도).")]
        [Range(10f, 85f)]
        [SerializeField] private float pitchMax = 75f;

        [Tooltip("서 있을 때 플레이어 충돌체 키(m). 캐릭터 실제 키와 비슷하게 맞추면 자연스럽습니다.")]
        [Range(1.2f, 2.4f)]
        [SerializeField] private float standingHeight = 1.8f;

        [Tooltip("앉아 있을 때 플레이어 충돌체 키(m).")]
        [Range(0.7f, 1.5f)]
        [SerializeField] private float crouchingHeight = 1.1f;

        [Tooltip("서기↔앉기 키 높이 변화 속도. 클수록 빠르게 앉고 일어납니다.")]
        [Range(1.0f, 20.0f)]
        [SerializeField] private float heightTransitionSpeed = 8f;

        [Tooltip("키 대비 카메라 피벗(눈/어깨 기준점) 높이 비율. 0.88이면 키 1.8m 기준 약 1.58m입니다.")]
        [Range(0.6f, 1.0f)]
        [SerializeField] private float eyeHeightRatio = 0.88f;

        [Header("3. 3인칭 탐색 ↔ 1인칭 조준 시점 전환 튜닝")]
        [Tooltip("체크하면 평소 탐색(Exploring) 상태에서 3인칭 시점으로 캐릭터를 보여줍니다.")]
        [SerializeField] private bool enableThirdPersonExploring = true;

        [Tooltip("3인칭 카메라 위치(눈 피벗 기준 로컬 좌표). X: 좌우 어깨 치우침(양수=오른쪽), Y: 위아래 높이, Z: 뒤쪽 거리(음수일수록 멀어짐).")]
        [SerializeField] private Vector3 thirdPersonCameraOffset = new Vector3(0.42f, 0.18f, -2.1f);

        [Tooltip("1인칭 카메라 조준(Aiming) 시 눈 피벗 기준 오프셋. 기본 (0,0,0)이 정확한 눈 위치입니다.")]
        [SerializeField] private Vector3 firstPersonCameraOffset = Vector3.zero;

        [Tooltip("3인칭 ↔ 1인칭 시점 전환 속도. 값이 클수록 우클릭 시 1인칭으로 빠르게 들어갑니다.")]
        [Range(2.0f, 30.0f)]
        [SerializeField] private float cameraTransitionSpeed = 10.0f;

        [Tooltip("3인칭 카메라가 벽에 파묻히지 않게 감지하는 구(Sphere) 반경(m).")]
        [Range(0.05f, 0.5f)]
        [SerializeField] private float cameraCollisionRadius = 0.18f;

        [Tooltip("벽에 닿았을 때 카메라를 벽면에서 띄워두는 안전 여백(m).")]
        [Range(0.02f, 0.5f)]
        [SerializeField] private float cameraWallPadding = 0.15f;

        [Tooltip("벽에 바짝 붙었을 때 카메라가 캐릭터 안으로 들어가지 않도록 유지하는 최소 거리(m).")]
        [Range(0.1f, 1.5f)]
        [SerializeField] private float minThirdPersonDistance = 0.35f;

        [Tooltip("3인칭 카메라 벽 충돌 검사에 포함할 레이어 마스크.")]
        [SerializeField] private LayerMask cameraCollisionLayers = ~0;

        [Header("4. 캐릭터(Mixamo) 회전 및 애니메이션 튜닝")]
        [Tooltip("씬에 배치된 Mixamo_Player 오브젝트를 연결합니다. 비워두면 이름으로 자동 탐색합니다.")]
        [SerializeField] private GameObject characterVisualRoot;

        [Tooltip("characterVisualRoot가 비어 있을 때 씬에서 자동으로 찾을 캐릭터 오브젝트 이름.")]
        [SerializeField] private string autoFindCharacterName = "Mixamo_Player";

        [Tooltip("플레이어 발바닥 기준 캐릭터 모델 위치 보정값(m). 캐릭터가 떠 있거나 파묻히면 Y를 조절하세요.")]
        [SerializeField] private Vector3 characterLocalOffset = Vector3.zero;

        [Tooltip("캐릭터 정면 방향 회전 보정값(도). 캐릭터가 엉뚱한 방향을 보면 Y값을 조절하세요.")]
        [SerializeField] private Vector3 characterLocalEuler = Vector3.zero;

        [Tooltip("3인칭에서 WASD로 이동할 때 캐릭터가 이동 방향으로 몸을 돌리는 회전 속도. 높일수록 재빠르게 방향을 바꿉니다.")]
        [Range(2.0f, 25.0f)]
        [SerializeField] private float characterTurnSpeed = 12.0f;

        [Tooltip("체크하면 1인칭 카메라 조준(Aiming) 시 캐릭터 몸체를 숨겨 화면 가림을 방지합니다.")]
        [SerializeField] private bool hideCharacterWhileAiming = true;

        [Tooltip("카메라가 눈 피벗에 이 거리(m) 이내로 들어오면 캐릭터 메쉬를 숨깁니다.")]
        [Range(0.1f, 1.5f)]
        [SerializeField] private float firstPersonHideThreshold = 0.55f;

        [Tooltip("Walk/CrouchWalk 애니메이션이 켜지는 최소 이동 입력 크기(0~1).")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float walkInputThreshold = 0.1f;

        [Tooltip("체크하면 C / Left Ctrl 키를 한 번 누를 때마다 앉기 상태가 토글됩니다. (해제 시 누르는 동안만 앉기)")]
        [SerializeField] private bool toggleCrouchMode = false;

        [Tooltip("체크하면 앉아 있는 상태에서도 Space로 점프할 수 있습니다.")]
        [SerializeField] private bool allowJumpWhileCrouching = false;

        [Tooltip("체크하면 1인칭 조준 중에도 Shift 달리기(Run) 애니메이션 파라미터를 켭니다.")]
        [SerializeField] private bool allowRunWhileAiming = false;

        [Tooltip("점프 애니메이션 트리거 중복 발동 방지 최소 간격(초).")]
        [Range(0.1f, 1.0f)]
        [SerializeField] private float jumpAnimTriggerLockTime = 0.25f;

        // 컴포넌트 및 참조
        private CharacterController _characterController;
        private Transform _cameraHolder;
        private Camera _mainCamera;
        private GameObject _visualModelInstance;
        private Animator _characterAnimator;
        private Transform _rightHandBone;
        private Renderer[] _visualRenderers;
        private bool _isVisualHidden = false;

        // 런타임 상태
        public PlayerStateType CurrentState { get; private set; } = PlayerStateType.Exploring;
        public bool IsGrounded => _characterController != null && _characterController.isGrounded;
        public Vector3 Velocity => _characterController != null ? _characterController.velocity : Vector3.zero;
        public Vector2 LastInputMove { get; private set; }
        public float Pitch => _pitch;
        public float Yaw => _yaw;

        // 외부 모듈(02_CameraViewfinder, 06_ScreenCaptureArchiver) 연동용 읽기 프로퍼티
        public Transform CharacterVisualTransform => _visualModelInstance != null ? _visualModelInstance.transform : null;
        public Animator CharacterAnimator => _characterAnimator;
        public Transform CharacterRightHandBone => _rightHandBone;
        public bool IsThirdPersonView => enableThirdPersonExploring && CurrentState == PlayerStateType.Exploring;
        public float CurrentCameraBackDistance => (_mainCamera != null && _cameraHolder != null)
            ? Vector3.Distance(_mainCamera.transform.position, _cameraHolder.position)
            : 0f;

        private Vector3 _verticalVelocity;
        private float _pitch = 0f;
        private float _yaw = 0f;
        private float _characterTargetYaw = 0f;
        private bool _isCrouching = false;
        private float _currentControllerHeight;
        private Vector3 _currentCamLocalOffset;
        private float _lastJumpTriggerTime = -10f;
        private float _lastGroundedTime = -10f;

        private static readonly int AnimWalkHash = Animator.StringToHash("Walk");
        private static readonly int AnimRunHash = Animator.StringToHash("Run");
        private static readonly int AnimCrouchHash = Animator.StringToHash("Crouch");
        private static readonly int AnimGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int AnimJumpHash = Animator.StringToHash("Jump");

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _characterController.stepOffset = 0.3f;
            _characterController.slopeLimit = 45f;
            _currentControllerHeight = standingHeight;
            _characterController.height = _currentControllerHeight;
            _characterController.center = new Vector3(0, _currentControllerHeight * 0.5f, 0);

            SetupCameraHolder();
            LoadOrInstantiateVisualRig();
        }

        private void Start()
        {
            if (!GameEvents.IsIntroBlockingInput)
            {
                LockCursor(true);
            }
            _yaw = transform.eulerAngles.y;
            _characterTargetYaw = _yaw;
            _pitch = _cameraHolder != null ? NormalizeSignedAngle(_cameraHolder.localEulerAngles.x) : 0f;

            // 3인칭 자유 카메라 회전을 위해 루트 회전은 0으로 유지하고 카메라 피벗이 Yaw/Pitch를 담당
            transform.rotation = Quaternion.identity;
            if (_visualModelInstance != null)
            {
                _visualModelInstance.transform.rotation = Quaternion.Euler(0f, _characterTargetYaw, 0f) * Quaternion.Euler(characterLocalEuler);
            }

            ApplyRotation();
            UpdateCameraViewPerspective(instant: true);
            UpdateCharacterVisibility();
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerStateChanged += HandlePlayerStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerStateChanged -= HandlePlayerStateChanged;
        }

        private void Update()
        {
            HandleInput();
            ApplyRotation();
            ApplyMovement();
            ApplyHeightSmoothing();
            UpdateCharacterAnimation();
        }

        private void LateUpdate()
        {
            UpdateCameraViewPerspective(instant: false);
            UpdateCharacterVisibility();
        }

        // =========================================================================
        // 카메라 피벗 설정
        // =========================================================================
        private void SetupCameraHolder()
        {
            Transform existingHolder = transform.Find("CameraHolder");
            if (existingHolder != null)
            {
                _cameraHolder = existingHolder;
            }
            else
            {
                GameObject holderObj = new GameObject("CameraHolder");
                holderObj.transform.SetParent(transform);
                holderObj.transform.localPosition = new Vector3(0, standingHeight * eyeHeightRatio, 0);
                holderObj.transform.localRotation = Quaternion.identity;
                _cameraHolder = holderObj.transform;
            }

            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                GameObject camObj = new GameObject("MainCamera");
                _mainCamera = camObj.AddComponent<Camera>();
                camObj.tag = "MainCamera";
                camObj.AddComponent<AudioListener>();
            }

            _mainCamera.transform.SetParent(_cameraHolder);
            _currentCamLocalOffset = IsThirdPersonView ? thirdPersonCameraOffset : firstPersonCameraOffset;
            _mainCamera.transform.localPosition = _currentCamLocalOffset;
            _mainCamera.transform.localRotation = Quaternion.identity;

            if (_mainCamera.GetComponent<CameraViewfinder>() == null)
            {
                _mainCamera.gameObject.AddComponent<CameraViewfinder>();
            }
        }

        // =========================================================================
        // Mixamo 캐릭터 연결 (없을 시 기존 SwappablePrefabs / 캡슐 폴백)
        // =========================================================================
        private void LoadOrInstantiateVisualRig()
        {
            GameObject targetCharacter = characterVisualRoot;
            if (targetCharacter == null && !string.IsNullOrEmpty(autoFindCharacterName))
            {
                targetCharacter = GameObject.Find(autoFindCharacterName);
            }

            if (targetCharacter != null)
            {
                BindSceneCharacterRig(targetCharacter);
                return;
            }

            Transform existingVisual = transform.Find("PlayerVisual");
            if (existingVisual != null)
            {
                _visualModelInstance = existingVisual.gameObject;
                CacheCharacterComponents(_visualModelInstance);
                return;
            }

            GameObject prefab = Resources.Load<GameObject>("SwappablePrefabs/Player_Rig");
            if (prefab != null)
            {
                _visualModelInstance = Instantiate(prefab, transform);
                _visualModelInstance.name = "PlayerVisual";
                _visualModelInstance.transform.localPosition = characterLocalOffset;
                _visualModelInstance.transform.localRotation = Quaternion.Euler(characterLocalEuler);
                CacheCharacterComponents(_visualModelInstance);
                Debug.Log("[PlayerController] SwappablePrefabs/Player_Rig 로드 성공");
                return;
            }

            GameObject fallbackCapsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fallbackCapsule.name = "PlayerVisual";
            fallbackCapsule.transform.SetParent(transform);
            fallbackCapsule.transform.localPosition = new Vector3(0, standingHeight * 0.5f, 0);
            fallbackCapsule.transform.localScale = new Vector3(0.6f, standingHeight * 0.5f, 0.6f);

            Collider col = fallbackCapsule.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer rend = fallbackCapsule.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = MaterialShaderHelper.CreateSafeMaterial(
                    "Mat_Player_Fallback",
                    new Color(0.2f, 0.45f, 0.7f, 1.0f),
                    smoothness: 0.4f
                );
            }

            _visualModelInstance = fallbackCapsule;
            CacheCharacterComponents(_visualModelInstance);
            Debug.Log("[PlayerController] 폴백 비주얼 생성 완료 (Safe Material 적용)");
        }

        private void BindSceneCharacterRig(GameObject characterObj)
        {
            _visualModelInstance = characterObj;
            _visualModelInstance.transform.SetParent(transform, worldPositionStays: false);
            _visualModelInstance.transform.localPosition = characterLocalOffset;
            _visualModelInstance.transform.localRotation = Quaternion.Euler(characterLocalEuler);

            Collider[] childColliders = _visualModelInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < childColliders.Length; i++)
            {
                childColliders[i].enabled = false;
            }

            CacheCharacterComponents(_visualModelInstance);
            Debug.Log($"[PlayerController] 3인칭/1인칭 캐릭터 '{_visualModelInstance.name}' 바인딩 완료");
        }

        private void CacheCharacterComponents(GameObject rootObj)
        {
            if (rootObj == null) return;

            _visualRenderers = rootObj.GetComponentsInChildren<Renderer>(true);
            _characterAnimator = rootObj.GetComponentInChildren<Animator>();

            if (_characterAnimator != null)
            {
                _characterAnimator.applyRootMotion = false;
                if (_characterAnimator.isHuman)
                {
                    _rightHandBone = _characterAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                }
            }
        }

        // =========================================================================
        // 입력 수신 (New Input System 기반)
        // =========================================================================
        private void HandleInput()
        {
            if (GameEvents.IsIntroBlockingOrJustEnded()
                || ScreenCaptureArchiver.IsAnyPhotoInspecting
                || ScreenCaptureArchiver.WasClosedThisFrame()
                || PermanentLightingSystem.IsEndingOverlayActive
                || PermanentLightingSystem.WasEndingClosedThisFrame())
            {
                LastInputMove = Vector2.zero;
                return;
            }

            Vector2 moveInput = Vector2.zero;
            bool jumpPressed = false;
            bool aimPressed = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed) moveInput.y -= 1f;
                if (kb.aKey.isPressed) moveInput.x -= 1f;
                if (kb.dKey.isPressed) moveInput.x += 1f;

                jumpPressed = kb.spaceKey.wasPressedThisFrame;

                if (toggleCrouchMode)
                {
                    if (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
                    {
                        _isCrouching = !_isCrouching;
                    }
                }
                else
                {
                    _isCrouching = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
                }

                if (kb.escapeKey.wasPressedThisFrame)
                {
                    LockCursor(Cursor.lockState != CursorLockMode.Locked);
                }
            }

            Vector2 lookDelta = Vector2.zero;
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    lookDelta = mouse.delta.ReadValue() * mouseSensitivity;
                }
                else if (mouse.leftButton.wasPressedThisFrame)
                {
                    // 일반 탐색 중 커서가 풀려 있을 때 게임 화면 좌클릭으로 시점 고정 복귀
                    LockCursor(true);
                }

                if (mouse.rightButton.wasPressedThisFrame)
                {
                    if (Cursor.lockState != CursorLockMode.Locked)
                    {
                        LockCursor(true);
                    }

                    CameraViewfinder viewfinder = _mainCamera != null ? _mainCamera.GetComponent<CameraViewfinder>() : null;
                    if (viewfinder == null || viewfinder.HasCamera)
                    {
                        aimPressed = true;
                    }
                }
            }

            if (aimPressed)
            {
                ToggleAimState();
            }

            LastInputMove = moveInput.normalized;

            _yaw += lookDelta.x;
            _pitch -= lookDelta.y;
            _pitch = Mathf.Clamp(_pitch, pitchMin, pitchMax);

            bool canJumpByCrouch = allowJumpWhileCrouching || !_isCrouching;
            if (jumpPressed && IsGrounded && CurrentState == PlayerStateType.Exploring && canJumpByCrouch && jumpHeight > 0f)
            {
                _verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _isCrouching = false;

                if (_characterAnimator != null && (Time.time - _lastJumpTriggerTime) >= jumpAnimTriggerLockTime)
                {
                    _characterAnimator.ResetTrigger(AnimJumpHash);
                    _characterAnimator.SetTrigger(AnimJumpHash);
                    _lastJumpTriggerTime = Time.time;
                }
            }
        }

        private void ToggleAimState()
        {
            PlayerStateType nextState = (CurrentState == PlayerStateType.Exploring)
                ? PlayerStateType.Aiming
                : PlayerStateType.Exploring;

            CurrentState = nextState;
            if (nextState == PlayerStateType.Aiming)
            {
                _characterTargetYaw = _yaw;
            }
            GameEvents.RaisePlayerStateChanged(nextState);
            Debug.Log($"[PlayerController] 조작 모드 변경: {nextState}");
        }

        // =========================================================================
        // 회전 및 시점 제어
        // =========================================================================
        private void ApplyRotation()
        {
            // 루트는 고정하고 카메라 피벗이 수평(_yaw)/수직(_pitch) 자유 회전을 모두 담당
            if (_cameraHolder != null)
            {
                _cameraHolder.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }

            if (_visualModelInstance == null) return;

            if (CurrentState == PlayerStateType.Aiming)
            {
                _characterTargetYaw = _yaw;
            }

            Quaternion desiredCharRot = Quaternion.Euler(0f, _characterTargetYaw, 0f) * Quaternion.Euler(characterLocalEuler);
            _visualModelInstance.transform.rotation = Quaternion.Slerp(
                _visualModelInstance.transform.rotation,
                desiredCharRot,
                Time.deltaTime * characterTurnSpeed
            );
        }

        private void UpdateCameraViewPerspective(bool instant)
        {
            if (_mainCamera == null || _cameraHolder == null) return;

            Vector3 desiredLocalOffset = IsThirdPersonView
                ? ResolveThirdPersonWallCollision(thirdPersonCameraOffset)
                : firstPersonCameraOffset;

            if (instant)
            {
                _currentCamLocalOffset = desiredLocalOffset;
            }
            else
            {
                _currentCamLocalOffset = Vector3.Lerp(
                    _currentCamLocalOffset,
                    desiredLocalOffset,
                    Time.deltaTime * cameraTransitionSpeed
                );
            }

            _mainCamera.transform.localPosition = _currentCamLocalOffset;
            _mainCamera.transform.localRotation = Quaternion.identity;
        }

        private Vector3 ResolveThirdPersonWallCollision(Vector3 targetLocalOffset)
        {
            float targetDistance = targetLocalOffset.magnitude;
            if (targetDistance <= 0.01f) return targetLocalOffset;

            Vector3 pivotWorld = _cameraHolder.position;
            Vector3 desiredWorld = _cameraHolder.TransformPoint(targetLocalOffset);
            Vector3 rayDir = (desiredWorld - pivotWorld).normalized;

            RaycastHit[] hits = Physics.SphereCastAll(
                pivotWorld,
                cameraCollisionRadius,
                rayDir,
                targetDistance,
                cameraCollisionLayers,
                QueryTriggerInteraction.Ignore
            );

            float closestSafeDist = targetDistance;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.transform.root == transform.root) continue;

                float candidate = Mathf.Max(minThirdPersonDistance, hits[i].distance - cameraWallPadding);
                if (candidate < closestSafeDist)
                {
                    closestSafeDist = candidate;
                }
            }

            return targetLocalOffset.normalized * closestSafeDist;
        }

        private void UpdateCharacterVisibility()
        {
            if (_visualRenderers == null || _visualRenderers.Length == 0) return;

            bool shouldHide = false;
            if (hideCharacterWhileAiming && CurrentState == PlayerStateType.Aiming)
            {
                shouldHide = CurrentCameraBackDistance <= firstPersonHideThreshold;
            }
            else if (!enableThirdPersonExploring && hideCharacterWhileAiming)
            {
                shouldHide = true;
            }

            if (_isVisualHidden == shouldHide) return;
            _isVisualHidden = shouldHide;

            for (int i = 0; i < _visualRenderers.Length; i++)
            {
                if (_visualRenderers[i] != null)
                {
                    _visualRenderers[i].enabled = !shouldHide;
                }
            }
        }

        // =========================================================================
        // 이동 및 물리 제어 (카메라 기준 방향 이동 + 캐릭터 자동 회전)
        // =========================================================================
        private void ApplyMovement()
        {
            float targetSpeed = walkSpeed;

            if (CurrentState == PlayerStateType.Aiming)
            {
                targetSpeed = aimWalkSpeed;
            }
            else if (_isCrouching)
            {
                targetSpeed = crouchSpeed;
            }
            else if (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed)
            {
                targetSpeed = sprintSpeed;
            }

            // 카메라의 수평 전방/우측 방향을 기준으로 WASD 이동 방향 계산
            Vector3 camForward = _cameraHolder != null
                ? Vector3.ProjectOnPlane(_cameraHolder.forward, Vector3.up).normalized
                : Vector3.forward;
            Vector3 camRight = _cameraHolder != null
                ? Vector3.ProjectOnPlane(_cameraHolder.right, Vector3.up).normalized
                : Vector3.right;

            Vector3 moveDirection = (camForward * LastInputMove.y + camRight * LastInputMove.x).normalized;

            // 3인칭 탐색 중에는 입력이 들어온 방향으로 캐릭터가 몸을 돌림
            if (IsThirdPersonView && moveDirection.sqrMagnitude > (walkInputThreshold * walkInputThreshold))
            {
                _characterTargetYaw = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
            }

            Vector3 horizontalMove = moveDirection * (targetSpeed * Time.deltaTime);

            if (IsGrounded && _verticalVelocity.y < 0f)
            {
                _verticalVelocity.y = -2f;
            }
            _verticalVelocity.y += gravity * Time.deltaTime;

            Vector3 finalMove = horizontalMove + (_verticalVelocity * Time.deltaTime);
            _characterController.Move(finalMove);

            if (IsGrounded)
            {
                _lastGroundedTime = Time.time;
            }
        }

        // =========================================================================
        // 캐릭터 Animator 파라미터(Walk / Run / Crouch / IsGrounded) 동기화
        // =========================================================================
        private void UpdateCharacterAnimation()
        {
            if (_characterAnimator == null) return;

            bool isMoving = LastInputMove.sqrMagnitude > (walkInputThreshold * walkInputThreshold);
            bool shiftHeld = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            bool isSprinting = isMoving && shiftHeld && !_isCrouching && (CurrentState == PlayerStateType.Exploring || allowRunWhileAiming);

            // 점프 직후 최소 공중 판정 유지 + 착지 경계 떨림 완화
            bool justJumped = (Time.time - _lastJumpTriggerTime) < 0.16f;
            bool groundedForAnim = !justJumped && (IsGrounded || (Time.time - _lastGroundedTime) < 0.1f);

            _characterAnimator.SetBool(AnimGroundedHash, groundedForAnim);
            _characterAnimator.SetBool(AnimCrouchHash, _isCrouching);

            if (!isMoving)
            {
                _characterAnimator.SetBool(AnimWalkHash, false);
                _characterAnimator.SetBool(AnimRunHash, false);
                return;
            }

            if (isSprinting)
            {
                bool isCurrentlyIdle = _characterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Idle");
                _characterAnimator.SetBool(AnimWalkHash, !isCurrentlyIdle);
                _characterAnimator.SetBool(AnimRunHash, true);
            }
            else
            {
                _characterAnimator.SetBool(AnimWalkHash, true);
                _characterAnimator.SetBool(AnimRunHash, false);
            }
        }

        // =========================================================================
        // 앉기 높이 스무딩
        // =========================================================================
        private void ApplyHeightSmoothing()
        {
            float targetHeight = _isCrouching ? crouchingHeight : standingHeight;
            _currentControllerHeight = Mathf.Lerp(_currentControllerHeight, targetHeight, Time.deltaTime * heightTransitionSpeed);

            _characterController.height = _currentControllerHeight;
            _characterController.center = new Vector3(0, _currentControllerHeight * 0.5f, 0);

            if (_cameraHolder != null)
            {
                Vector3 currentCamPos = _cameraHolder.localPosition;
                float targetCamY = _currentControllerHeight * eyeHeightRatio;
                currentCamPos.y = Mathf.Lerp(currentCamPos.y, targetCamY, Time.deltaTime * heightTransitionSpeed);
                _cameraHolder.localPosition = currentCamPos;
            }
        }

        private void HandlePlayerStateChanged(PlayerStateType newState)
        {
            CurrentState = newState;
            if (newState == PlayerStateType.Aiming)
            {
                _characterTargetYaw = _yaw;
            }
        }

        public void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private static float NormalizeSignedAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }

        // 유효성 테스트용 프로그래매틱 입력 시뮬레이션
        public void SimulateInput(Vector2 move, float deltaYaw, float deltaPitch)
        {
            LastInputMove = move.normalized;
            _yaw += deltaYaw;
            _pitch = Mathf.Clamp(_pitch + deltaPitch, pitchMin, pitchMax);
            ApplyRotation();
        }
    }
}
