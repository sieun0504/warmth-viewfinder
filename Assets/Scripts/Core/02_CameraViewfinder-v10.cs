using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WarmthViewfinder.Core
{
    /// <summary>
    /// 카메라 뷰파인더 및 손에 든 카메라 모델 관리 (v10)
    /// - 3인칭(Exploring): Mixamo 캐릭터 오른손에 카메라 모델을 쥐여주고, 카메라~캐릭터 거리만큼 상호작용 사거리를 보정
    /// - 1인칭 조준(Aiming): 눈앞 뷰파인더 위치로 카메라 모델을 당겨오고 FOV 35도로 줌인
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraViewfinder : MonoBehaviour
    {
        // =========================================================================
        // [튜닝 가이드] 아래 인스펙터 수치만 조절해도 줌인 속도, 손 카메라 위치, 줍기 거리가 바뀝니다.
        // =========================================================================

        [Header("1. 시야각(FOV) 및 줌 전환 튜닝")]
        [Tooltip("평소 탐색 상태의 카메라 시야각(도). 숫자가 클수록 넓게 보입니다.")]
        [Range(40f, 90f)]
        [SerializeField] private float exploringFov = 60f;

        [Tooltip("우클릭 카메라 조준 시 줌인되는 시야각(도). 숫자가 작을수록 망원처럼 확대됩니다.")]
        [Range(15f, 55f)]
        [SerializeField] private float aimingFov = 35f;

        [Tooltip("탐색 FOV ↔ 조준 FOV 전환 속도. 클수록 빠르게 확대/축소됩니다.")]
        [Range(1f, 25f)]
        [SerializeField] private float fovTransitionSpeed = 9f;

        [Header("2. [E]키 상호작용 거리 튜닝")]
        [Tooltip("플레이어 눈(기준점)에서 책상/사진 등을 [E]키로 집거나 볼 수 있는 최대 거리(m). 3인칭일 때는 카메라 뒤로 물러난 거리만큼 자동 합산됩니다.")]
        [Range(1.0f, 8.0f)]
        [SerializeField] private float interactionRange = 3.0f;

        [Tooltip("상호작용 레이캐스트에서 감지할 레이어.")]
        [SerializeField] private LayerMask interactionLayers = ~0;

        [Header("3. 3인칭 캐릭터 손 카메라 위치 튜닝")]
        [Tooltip("체크하면 3인칭 탐색 중일 때 Mixamo 캐릭터 오른손에 카메라를 쥐여줍니다.")]
        [SerializeField] private bool attachToCharacterHandInThirdPerson = true;

        [Tooltip("3인칭 시 캐릭터 오른손(RightHand) 기준 카메라 로컬 위치(m). 손에서 어긋나면 조절하세요.")]
        [SerializeField] private Vector3 handCameraLocalPos = new Vector3(0.05f, 0.08f, 0.03f);

        [Tooltip("3인칭 시 캐릭터 오른손 기준 카메라 회전 각도(도).")]
        [SerializeField] private Vector3 handCameraLocalEuler = new Vector3(15f, 90f, 0f);

        [Tooltip("3인칭 시 캐릭터 손에 들린 카메라 크기 비율.")]
        [SerializeField] private Vector3 handCameraScale = new Vector3(0.20f, 0.16f, 0.18f);

        [Header("4. 1인칭 조준 시 눈앞 카메라 위치 튜닝")]
        [Tooltip("1인칭 탐색(또는 손 본이 없을 때) 카메라 앞 대기 위치(로컬 좌표).")]
        [SerializeField] private Vector3 heldIdleLocalPos = new Vector3(0.24f, -0.22f, 0.45f);

        [Tooltip("우클릭 조준(Aiming) 시 눈앞으로 당겨지는 카메라 위치(로컬 좌표).")]
        [SerializeField] private Vector3 heldAimLocalPos = new Vector3(0.0f, -0.05f, 0.28f);

        [Tooltip("1인칭 시 눈앞에 들리는 카메라 크기 비율.")]
        [SerializeField] private Vector3 aimCameraScale = new Vector3(0.18f, 0.14f, 0.16f);

        [Header("5. 카메라 조작 안내 문구 튜닝")]
        [Tooltip("체크하면 카메라를 들었을 때 우클릭 카메라 모드 안내 문구를 화면에 표시합니다.")]
        [SerializeField] private bool showCameraControlHints = true;

        [Tooltip("카메라를 처음 들었을 때 상단 배너에 표시되는 안내 문구.")]
        [SerializeField] private string cameraPickupNoticeText =
            "카메라를 들었습니다 — [마우스 우클릭]으로 카메라 모드에 들어갈 수 있습니다";

        [Tooltip("상단 카메라 습득 안내 배너가 표시되는 시간(초). 우클릭하면 즉시 사라집니다.")]
        [Range(1f, 15f)]
        [SerializeField] private float cameraPickupNoticeDuration = 6.0f;

        [Tooltip("카메라를 들고 탐색 중일 때 화면 하단에 표시되는 조작 안내 문구.")]
        [SerializeField] private string cameraIdleBottomHint = "[마우스 우클릭] 카메라 모드 들어가기";

        // 컴포넌트 참조
        private Camera _mainCamera;
        private Transform _cameraHolder;
        private PlayerController _playerController;
        private GameObject _heldCameraModel;

        // 런타임 상태
        public bool HasCamera { get; private set; } = false;
        public float CurrentFov { get; private set; } = 60f;
        public float TargetFov { get; private set; } = 60f;
        public bool IsAiming { get; private set; } = false;
        public string ActiveInteractionPrompt { get; private set; } = string.Empty;

        private Vector3 _heldCurrentPos;
        private bool _wasInThirdPersonHand = false;
        private float _pickupNoticeTimer = 0f;

        private void Awake()
        {
            _mainCamera = GetComponent<Camera>();
            if (_mainCamera == null) _mainCamera = Camera.main;

            if (_mainCamera != null)
            {
                _cameraHolder = _mainCamera.transform.parent;
                CurrentFov = _mainCamera.fieldOfView;
                TargetFov = exploringFov;
            }

            _playerController = GetComponentInParent<PlayerController>();
            if (_playerController == null) _playerController = FindFirstObjectByType<PlayerController>();
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerStateChanged += HandlePlayerStateChanged;
            GameEvents.OnCameraEquipped += HandleCameraEquipped;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerStateChanged -= HandlePlayerStateChanged;
            GameEvents.OnCameraEquipped -= HandleCameraEquipped;
        }

        private void Start()
        {
            _heldCurrentPos = heldIdleLocalPos;
            if (_playerController == null) _playerController = FindFirstObjectByType<PlayerController>();
        }

        private void Update()
        {
            if (_pickupNoticeTimer > 0f)
            {
                _pickupNoticeTimer = Mathf.Max(0f, _pickupNoticeTimer - Time.deltaTime);
            }

            if (GameEvents.IsIntroBlockingOrJustEnded() || ScreenCaptureArchiver.IsAnyPhotoInspecting || ScreenCaptureArchiver.WasClosedThisFrame())
            {
                ActiveInteractionPrompt = string.Empty;
                return;
            }

            CheckInteractionRaycast();
            HandleInteractionInput();
            SmoothCameraFov();
            UpdateHeldCameraTransform();
        }

        // =========================================================================
        // 상호작용 레이캐스트 검출 (3인칭 카메라 거리 보정 + 자기 캐릭터 무시)
        // =========================================================================
        private bool TryRaycastInteractable(out IInteractable interactable)
        {
            interactable = null;
            if (_mainCamera == null) return false;

            float extraThirdPersonDist = _playerController != null ? _playerController.CurrentCameraBackDistance : 0f;
            float effectiveRange = interactionRange + extraThirdPersonDist;

            Ray ray = new Ray(_mainCamera.transform.position, _mainCamera.transform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, effectiveRange, interactionLayers, QueryTriggerInteraction.Collide);
            if (hits == null || hits.Length == 0) return false;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            Transform playerRoot = _playerController != null ? _playerController.transform.root : transform.root;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                // 플레이어 본체 및 캐릭터 자식 콜라이더 무시
                if (col.transform.root == playerRoot) continue;

                // 가장 가까운 비-플레이어 물체를 기준으로 상호작용 검사 (벽 너머 투과 방지)
                interactable = col.GetComponentInParent<IInteractable>();
                return interactable != null;
            }

            return false;
        }

        private void CheckInteractionRaycast()
        {
            ActiveInteractionPrompt = string.Empty;
            if (TryRaycastInteractable(out IInteractable interactable))
            {
                ActiveInteractionPrompt = interactable.GetInteractionPrompt();
            }
        }

        private void HandleInteractionInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                if (TryRaycastInteractable(out IInteractable interactable))
                {
                    interactable.Interact();
                }
            }
        }

        public void PutDownCamera()
        {
            if (!HasCamera) return;

            Vector3 basePos = _playerController != null ? _playerController.transform.position : transform.position;
            Vector3 fwd = _playerController != null ? _playerController.transform.forward : transform.forward;
            if (_mainCamera != null)
            {
                Vector3 camPlanar = Vector3.ProjectOnPlane(_mainCamera.transform.forward, Vector3.up);
                if (camPlanar.sqrMagnitude > 0.01f) fwd = camPlanar.normalized;
            }

            Vector3 dropPos = basePos + fwd * 1.2f;
            if (Physics.Raycast(dropPos + Vector3.up * 1.5f, Vector3.down, out RaycastHit groundHit, 5f))
            {
                dropPos = groundHit.point + Vector3.up * 0.1f;
            }
            else
            {
                dropPos.y = 0.2f;
            }

            GameEvents.RaiseCameraEquipped(false);

            CameraPickupItem pickupItem = FindFirstObjectByType<CameraPickupItem>(FindObjectsInactive.Include);
            if (pickupItem != null)
            {
                pickupItem.DropAt(dropPos);
            }
            else
            {
                GameObject prefab = Resources.Load<GameObject>("SwappablePrefabs/Prop_CameraBox");
                if (prefab != null)
                {
                    GameObject instance = Instantiate(prefab, dropPos, Quaternion.identity);
                    instance.name = "Prop_CameraBox_World";
                }
            }
        }

        // =========================================================================
        // FOV 및 손/눈앞 카메라 위치 스무딩
        // =========================================================================
        private void SmoothCameraFov()
        {
            if (_mainCamera == null) return;

            CurrentFov = Mathf.Lerp(_mainCamera.fieldOfView, TargetFov, Time.deltaTime * fovTransitionSpeed);
            _mainCamera.fieldOfView = CurrentFov;
        }

        private void UpdateHeldCameraTransform()
        {
            if (_heldCameraModel == null || !HasCamera) return;

            Transform rightHand = (_playerController != null && attachToCharacterHandInThirdPerson)
                ? _playerController.CharacterRightHandBone
                : null;

            bool useThirdPersonHand = (_playerController != null && _playerController.IsThirdPersonView && rightHand != null);

            if (useThirdPersonHand)
            {
                if (!_wasInThirdPersonHand || _heldCameraModel.transform.parent != rightHand)
                {
                    _heldCameraModel.transform.SetParent(rightHand, worldPositionStays: false);
                    _wasInThirdPersonHand = true;
                }

                _heldCameraModel.transform.localPosition = handCameraLocalPos;
                _heldCameraModel.transform.localRotation = Quaternion.Euler(handCameraLocalEuler);
                _heldCameraModel.transform.localScale = handCameraScale;
                return;
            }

            Transform camParent = _mainCamera != null ? _mainCamera.transform : transform;
            if (_wasInThirdPersonHand || _heldCameraModel.transform.parent != camParent)
            {
                _heldCameraModel.transform.SetParent(camParent, worldPositionStays: false);
                _heldCurrentPos = heldIdleLocalPos;
                _wasInThirdPersonHand = false;
            }

            Vector3 targetPos = IsAiming ? heldAimLocalPos : heldIdleLocalPos;
            _heldCurrentPos = Vector3.Lerp(_heldCurrentPos, targetPos, Time.deltaTime * fovTransitionSpeed);
            _heldCameraModel.transform.localPosition = _heldCurrentPos;
            _heldCameraModel.transform.localScale = aimCameraScale;

            Quaternion targetRot = IsAiming ? Quaternion.identity : Quaternion.Euler(8, -12, 4);
            _heldCameraModel.transform.localRotation = Quaternion.Slerp(_heldCameraModel.transform.localRotation, targetRot, Time.deltaTime * fovTransitionSpeed);
        }

        // =========================================================================
        // 이벤트 핸들러
        // =========================================================================
        private void HandlePlayerStateChanged(PlayerStateType newState)
        {
            if (!HasCamera && newState == PlayerStateType.Aiming)
            {
                TargetFov = exploringFov;
                IsAiming = false;
                return;
            }

            IsAiming = (newState == PlayerStateType.Aiming);
            TargetFov = IsAiming ? aimingFov : exploringFov;
            if (IsAiming)
            {
                _pickupNoticeTimer = 0f;
            }
        }

        private void HandleCameraEquipped(bool equipped)
        {
            HasCamera = equipped;
            if (equipped)
            {
                AttachHeldCameraModel();
                if (_heldCameraModel != null) _heldCameraModel.SetActive(true);
                UpdateHeldCameraTransform();
                _pickupNoticeTimer = showCameraControlHints ? cameraPickupNoticeDuration : 0f;
                Debug.Log("[CameraViewfinder] 카메라를 집어 들었습니다.");
            }
            else
            {
                _pickupNoticeTimer = 0f;
                if (_heldCameraModel != null) _heldCameraModel.SetActive(false);
                if (IsAiming)
                {
                    IsAiming = false;
                    TargetFov = exploringFov;
                    GameEvents.RaisePlayerStateChanged(PlayerStateType.Exploring);
                }
                Debug.Log("[CameraViewfinder] 카메라를 내려놓았습니다.");
            }
        }

        private void AttachHeldCameraModel()
        {
            if (_heldCameraModel != null) return;
            Transform parent = _mainCamera != null ? _mainCamera.transform : transform;

            GameObject prefab = Resources.Load<GameObject>("SwappablePrefabs/Prop_CameraBox");
            if (prefab != null)
            {
                _heldCameraModel = Instantiate(prefab, parent);
                _heldCameraModel.name = "Held_Camera_Visual";
            }
            else
            {
                _heldCameraModel = CreateProceduralCameraBox(parent);
            }

            Collider[] cols = _heldCameraModel.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);

            _heldCameraModel.transform.localPosition = heldIdleLocalPos;
            _heldCameraModel.transform.localRotation = Quaternion.Euler(8, -12, 4);
            _heldCameraModel.transform.localScale = aimCameraScale;
            _wasInThirdPersonHand = false;
        }

        private GameObject CreateProceduralCameraBox(Transform parent)
        {
            GameObject cameraObj = new GameObject("Held_Camera_Visual");
            cameraObj.transform.SetParent(parent);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(cameraObj.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(1f, 0.8f, 0.9f);

            Renderer bodyRend = body.GetComponent<Renderer>();
            if (bodyRend != null)
            {
                bodyRend.material = MaterialShaderHelper.CreateSafeMaterial(
                    "Mat_Camera_Body_Safe",
                    new Color(0.18f, 0.16f, 0.15f, 1.0f),
                    smoothness: 0.4f
                );
            }

            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lens.name = "Lens";
            lens.transform.SetParent(cameraObj.transform);
            lens.transform.localPosition = new Vector3(0, 0, 0.5f);
            lens.transform.localRotation = Quaternion.Euler(90, 0, 0);
            lens.transform.localScale = new Vector3(0.5f, 0.2f, 0.5f);

            Renderer lensRend = lens.GetComponent<Renderer>();
            if (lensRend != null)
            {
                lensRend.material = MaterialShaderHelper.CreateSafeMaterial(
                    "Mat_Camera_Lens_Safe",
                    new Color(0.6f, 0.5f, 0.28f, 1.0f),
                    smoothness: 0.85f,
                    metallic: 0.8f
                );
            }

            return cameraObj;
        }

        // =========================================================================
        // 화면 HUD (상호작용 프롬프트 및 뷰파인더 십자선 가이드)
        // =========================================================================
        private void OnGUI()
        {
            if (GameEvents.IsIntroBlockingInput
                || ScreenCaptureArchiver.IsCapturingFrame
                || ScreenCaptureArchiver.IsAnyPhotoInspecting
                || PermanentLightingSystem.IsEndingOverlayActive)
            {
                return;
            }

            if (!string.IsNullOrEmpty(ActiveInteractionPrompt))
            {
                GUIStyle promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 18,
                    fontStyle = FontStyle.Bold
                };
                promptStyle.normal.textColor = new Color(1.0f, 0.95f, 0.75f, 0.95f);

                float cx = Screen.width * 0.5f;
                float cy = Screen.height * 0.5f + 40f;
                GUI.Label(new Rect(cx - 200, cy, 400, 40), ActiveInteractionPrompt, promptStyle);
            }

            if (HasCamera && !IsAiming && showCameraControlHints)
            {
                DrawCameraEquippedHints();
            }

            if (IsAiming && HasCamera)
            {
                DrawViewfinderCrosshair();
            }
        }

        private void DrawCameraEquippedHints()
        {
            Color prev = GUI.color;

            // 1. 카메라를 막 들었을 때 상단 안내 배너
            if (_pickupNoticeTimer > 0f && !string.IsNullOrEmpty(cameraPickupNoticeText))
            {
                float alpha = Mathf.Clamp01(_pickupNoticeTimer * 1.4f);
                float bannerW = Mathf.Min(Screen.width - 80f, 640f);
                float bannerH = 48f;
                Rect bannerRect = new Rect((Screen.width - bannerW) * 0.5f, 32f, bannerW, bannerH);

                GUI.color = new Color(0.12f, 0.08f, 0.05f, 0.88f * alpha);
                GUI.DrawTexture(bannerRect, Texture2D.whiteTexture);

                GUI.color = new Color(1.0f, 0.84f, 0.42f, 0.90f * alpha);
                GUI.DrawTexture(new Rect(bannerRect.x, bannerRect.y, bannerRect.width, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(bannerRect.x, bannerRect.yMax - 2f, bannerRect.width, 2f), Texture2D.whiteTexture);

                GUIStyle noticeStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
                noticeStyle.normal.textColor = new Color(1.0f, 0.93f, 0.72f, alpha);

                GUI.color = Color.white;
                GUI.Label(bannerRect, cameraPickupNoticeText, noticeStyle);
            }

            // 2. 카메라 소지 비조준 중 하단 중앙 조작 안내 바
            if (!string.IsNullOrEmpty(cameraIdleBottomHint))
            {
                float barW = 310f;
                float barH = 34f;
                Rect barRect = new Rect((Screen.width - barW) * 0.5f, Screen.height - 54f, barW, barH);

                GUI.color = new Color(0.08f, 0.06f, 0.04f, 0.78f);
                GUI.DrawTexture(barRect, Texture2D.whiteTexture);

                GUI.color = new Color(1.0f, 0.84f, 0.45f, 0.65f);
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width, 1.5f), Texture2D.whiteTexture);

                GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
                hintStyle.normal.textColor = new Color(1.0f, 0.92f, 0.72f, 0.95f);

                GUI.color = Color.white;
                GUI.Label(barRect, cameraIdleBottomHint, hintStyle);
            }

            GUI.color = prev;
        }

        private void DrawViewfinderCrosshair()
        {
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float size = 28f;
            Color guideColor = new Color(1f, 1f, 1f, 0.65f);

            GUI.color = guideColor;
            GUI.DrawTexture(new Rect(cx - 2, cy - 2, 4, 4), Texture2D.whiteTexture);

            GUI.DrawTexture(new Rect(cx - size, cy - size, 8, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - size, cy - size, 2, 8), Texture2D.whiteTexture);

            GUI.DrawTexture(new Rect(cx + size - 8, cy - size, 8, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + size - 2, cy - size, 2, 8), Texture2D.whiteTexture);

            GUI.DrawTexture(new Rect(cx - size, cy + size - 2, 8, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - size, cy + size - 8, 2, 8), Texture2D.whiteTexture);

            GUI.DrawTexture(new Rect(cx + size - 8, cy + size - 2, 8, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + size - 2, cy + size - 8, 2, 8), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public void SimulatePickup()
        {
            HandleCameraEquipped(true);
        }
    }
}
