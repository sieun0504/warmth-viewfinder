using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    public class PostProcessingController : MonoBehaviour
    {
        [Header("초점 범위 및 감도")]
        [SerializeField] private float minFocusDistance = 0.5f;
        [SerializeField] private float maxFocusDistance = 12.0f;
        [SerializeField] private float defaultFocusDistance = 3.0f;
        [Tooltip("마우스 휠 1틱당 초점 거리 이동량 (m). 1.25m 설정 시 부드럽고 섬세한 초점 조절 가능")]
        [Range(0.2f, 10.0f)]
        [SerializeField] private float scrollSensitivity = 1.25f;
        [SerializeField] private float focusSmoothingSpeed = 16.0f;
        private int _scrollDebugCounter = 0;

        [Header("정초점 판정 & 블룸 연출")]
        [SerializeField] private float focusTolerance = 0.35f;
        [SerializeField] private float normalBloomIntensity = 0.25f;
        [SerializeField] private float inFocusBloomIntensity = 1.4f;
        [SerializeField] private float bloomTransitionSpeed = 5.0f;

        [Header("카메라 모드 초점 안내 문구")]
        [Tooltip("체크하면 카메라 모드(조준 중) 화면 하단에 마우스 휠 초점 조절 안내 바를 표시합니다.")]
        [SerializeField] private bool showFocusWheelHint = true;

        [Tooltip("카메라 모드에서 하단에 표시되는 초점·촬영 조작 안내 문구.")]
        [SerializeField] private string focusWheelHintText =
            "[마우스 휠] 초점 조절   ·   [좌클릭] 사진 촬영   ·   [우클릭] 카메라 내리기";

        // 컴포넌트 참조
        private Camera _mainCamera;
        private CameraViewfinder _viewfinder;
        private Volume _volume;
        private DepthOfField _depthOfField;
        private Bloom _bloom;

        // 런타임 상태
        public float TargetFocusDistance { get; private set; } = 3.0f;
        public float CurrentFocusDistance { get; private set; } = 3.0f;
        public float ActualTargetDistance { get; private set; } = 0.0f;
        public bool IsInFocus { get; private set; } = false;
        public float FocusAccuracy { get; private set; } = 0.0f; // 0.0 ~ 1.0 (선명도 백분율)
        public float CurrentBloomIntensity { get; private set; } = 0.25f;

        private float _targetBloomIntensity;

        private void Awake()
        {
            // 휠 감도 보정: 2.0f 이상이거나 0.2f 미만이면 1.25f(1/2 튜닝값)로 자동 적용
            if (scrollSensitivity > 2.0f || scrollSensitivity < 0.2f)
            {
                scrollSensitivity = 1.25f;
            }

            _mainCamera = Camera.main;
            if (_mainCamera != null)
            {
                _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
            }

            SetupVolumeAndOverrides();
        }

        private void OnValidate()
        {
            if (scrollSensitivity > 2.0f || scrollSensitivity < 0.2f)
            {
                scrollSensitivity = 1.25f;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerStateChanged += HandlePlayerStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerStateChanged -= HandlePlayerStateChanged;
        }

        private void Start()
        {
            TargetFocusDistance = defaultFocusDistance;
            CurrentFocusDistance = defaultFocusDistance;
            _targetBloomIntensity = normalBloomIntensity;
            CurrentBloomIntensity = normalBloomIntensity;
            ApplyToOverrides(false);
        }

        private void Update()
        {
            if (_viewfinder == null && _mainCamera != null)
            {
                _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
            }

            bool isAimingWithCamera = !GameEvents.IsIntroBlockingInput && (_viewfinder != null && _viewfinder.IsAiming && _viewfinder.HasCamera);

            if (isAimingWithCamera)
            {
                HandleScrollFocusInput();
                MeasureActualTargetDistance();
                EvaluateFocusAccuracy();
            }
            else
            {
                // 탐색 모드에서는 정초점 상태 해제 및 기본값 유지
                IsInFocus = false;
                FocusAccuracy = 0f;
                _targetBloomIntensity = normalBloomIntensity;
            }

            SmoothValues(isAimingWithCamera);
            ApplyToOverrides(isAimingWithCamera);
        }

        // =========================================================================
        // 볼륨 및 HDRP 오버라이드 자동 초기화
        // =========================================================================
        private void SetupVolumeAndOverrides()
        {
            // 씬 내 Volume 검색 또는 생성
            _volume = FindFirstObjectByType<Volume>();
            if (_volume == null)
            {
                GameObject volObj = new GameObject("_PostProcessVolume");
                _volume = volObj.AddComponent<Volume>();
                _volume.isGlobal = true;
                _volume.priority = 10;
            }

            if (_volume.profile == null)
            {
                _volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _volume.profile.name = "Runtime_Warmth_Profile";
            }

            // Depth Of Field 보장
            if (!_volume.profile.TryGet(out _depthOfField))
            {
                _depthOfField = _volume.profile.Add<DepthOfField>();
            }
            _depthOfField.focusMode.overrideState = true;
            _depthOfField.focusMode.value = DepthOfFieldMode.Manual;
            _depthOfField.focusDistance.overrideState = true;
            _depthOfField.nearFocusStart.overrideState = true;
            _depthOfField.nearFocusEnd.overrideState = true;
            _depthOfField.farFocusStart.overrideState = true;
            _depthOfField.farFocusEnd.overrideState = true;

            // DoF 품질 오버라이드 활성화 (블러가 보이려면 필수)
            _depthOfField.quality.overrideState = true;
            _depthOfField.quality.value = (int)ScalableSettingLevelParameter.Level.Medium;

            // Bloom 보장
            if (!_volume.profile.TryGet(out _bloom))
            {
                _bloom = _volume.profile.Add<Bloom>();
            }
            _bloom.intensity.overrideState = true;
            _bloom.scatter.overrideState = true;
            _bloom.scatter.value = 0.72f;

            Debug.Log("[PostProcessingController] HDRP DepthOfField 및 Bloom 오버라이드 연결 완료");
        }

        // =========================================================================
        // 마우스 휠 스크롤을 통한 초점 조절
        // =========================================================================
        private void HandleScrollFocusInput()
        {
            float scrollDelta = 0f;
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                scrollDelta = mouse.scroll.ReadValue().y;
            }


            if (Mathf.Abs(scrollDelta) > 0.01f)
            {
                // Windows에서 raw scroll = ±120 per notch, 정규화된 경우 ±1~3
                // raw 값(절대값 > 10)이면 정규화해서 사용
                float normalizedDelta = (Mathf.Abs(scrollDelta) > 10f)
                    ? scrollDelta / 120f
                    : scrollDelta;

                float oldDist = TargetFocusDistance;
                TargetFocusDistance += normalizedDelta * scrollSensitivity;
                TargetFocusDistance = Mathf.Clamp(TargetFocusDistance, minFocusDistance, maxFocusDistance);

                // 디버그 (처음 10회만 출력)
                if (_scrollDebugCounter < 10)
                {
                    _scrollDebugCounter++;
                    Debug.Log($"[PostProcessing] ScrollDelta={scrollDelta:F2}, Normalized={normalizedDelta:F3}, Focus: {oldDist:F2} -> {TargetFocusDistance:F2}");
                }
            }
        }

        // =========================================================================
        // 실제 피사체 거리 측정 (Raycast)
        // =========================================================================
        private void MeasureActualTargetDistance()
        {
            if (_mainCamera == null) return;

            Ray ray = new Ray(_mainCamera.transform.position, _mainCamera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 30f))
            {
                ActualTargetDistance = hit.distance;
            }
            else
            {
                ActualTargetDistance = maxFocusDistance;
            }
        }

        // =========================================================================
        // 초점 정확도 및 정초점(In-Focus) 판정
        // =========================================================================
        private void EvaluateFocusAccuracy()
        {
            float diff = Mathf.Abs(CurrentFocusDistance - ActualTargetDistance);

            // 오차 범위(focusTolerance) 기준 선명도 백분율 계산 (0.0 ~ 1.0)
            float maxCheckRange = 2.0f;
            FocusAccuracy = Mathf.Clamp01(1.0f - (diff / maxCheckRange));

            // 정초점 도달 여부
            IsInFocus = (diff <= focusTolerance);

            // 정초점일 때 빛 번짐(Bloom) 상승 연출
            _targetBloomIntensity = IsInFocus ? inFocusBloomIntensity : normalBloomIntensity;
        }

        // =========================================================================
        // 값 부드럽게 보간
        // =========================================================================
        private void SmoothValues(bool isAiming)
        {
            CurrentFocusDistance = Mathf.Lerp(CurrentFocusDistance, TargetFocusDistance, Time.deltaTime * focusSmoothingSpeed);
            CurrentBloomIntensity = Mathf.Lerp(CurrentBloomIntensity, _targetBloomIntensity, Time.deltaTime * bloomTransitionSpeed);
        }

        // =========================================================================
        // HDRP 볼륨 오버라이드에 실시간 반영
        // =========================================================================
        private void ApplyToOverrides(bool isAiming)
        {
            if (_depthOfField != null)
            {
                if (isAiming)
                {
                    _depthOfField.focusMode.value = DepthOfFieldMode.Manual;
                    _depthOfField.focusDistance.value = CurrentFocusDistance;

                    // 렌즈 전후 심도 설정 (더 넓은 대역으로 블러 강화)
                    _depthOfField.nearFocusStart.value = Mathf.Max(0.05f, CurrentFocusDistance - 1.5f);
                    _depthOfField.nearFocusEnd.value = Mathf.Max(0.1f, CurrentFocusDistance - 0.15f);
                    _depthOfField.farFocusStart.value = CurrentFocusDistance + 0.15f;
                    _depthOfField.farFocusEnd.value = CurrentFocusDistance + 2.5f;
                }
                else
                {
                    // 탐색 모드: DoF 완전 비활성화 (화면 선명)
                    _depthOfField.focusMode.value = DepthOfFieldMode.Off;
                }
            }

            if (_bloom != null)
            {
                _bloom.intensity.value = CurrentBloomIntensity;
            }
        }

        private void HandlePlayerStateChanged(PlayerStateType newState)
        {
            if (newState == PlayerStateType.Exploring)
            {
                IsInFocus = false;
                _targetBloomIntensity = normalBloomIntensity;
            }
        }

        // =========================================================================
        // 조준 모드 시 렌즈 초점 다이얼 인디케이터 표시
        // =========================================================================
        private void OnGUI()
        {
            if (ScreenCaptureArchiver.IsCapturingFrame
                || ScreenCaptureArchiver.IsAnyPhotoInspecting
                || PermanentLightingSystem.IsEndingOverlayActive)
            {
                return;
            }

            bool isAimingWithCamera = !GameEvents.IsIntroBlockingInput && (_viewfinder != null && _viewfinder.IsAiming && _viewfinder.HasCamera);
            if (!isAimingWithCamera) return;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            // 1. 중앙 하단 렌즈 거리 및 선명도 게이지
            GUIStyle textStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };

            if (IsInFocus)
            {
                textStyle.normal.textColor = new Color(1.0f, 0.92f, 0.4f, 0.95f);
                GUI.Label(new Rect(cx - 170, cy + 60, 340, 30), $"✦ 정초점 체결: {CurrentFocusDistance:F1}m (선명도 100%) ✦", textStyle);
            }
            else
            {
                textStyle.normal.textColor = new Color(0.92f, 0.90f, 0.86f, 0.88f);
                GUI.Label(new Rect(cx - 170, cy + 60, 340, 30), $"초점 링: {CurrentFocusDistance:F1}m (피사체: {ActualTargetDistance:F1}m)", textStyle);
            }

            // 2. 카메라 모드 최하단 마우스 휠 초점 조절 안내 바
            if (showFocusWheelHint && !string.IsNullOrEmpty(focusWheelHintText))
            {
                Color prev = GUI.color;
                float barW = Mathf.Min(Screen.width - 60f, 540f);
                float barH = 36f;
                Rect barRect = new Rect((Screen.width - barW) * 0.5f, Screen.height - 54f, barW, barH);

                GUI.color = new Color(0.08f, 0.06f, 0.04f, 0.84f);
                GUI.DrawTexture(barRect, Texture2D.whiteTexture);

                GUI.color = new Color(1.0f, 0.84f, 0.45f, 0.80f);
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width, 1.5f), Texture2D.whiteTexture);

                GUIStyle tipStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14,
                    fontStyle = FontStyle.Bold
                };
                tipStyle.normal.textColor = new Color(1.0f, 0.93f, 0.74f, 0.96f);

                GUI.color = Color.white;
                GUI.Label(barRect, focusWheelHintText, tipStyle);
                GUI.color = prev;
            }
        }

        // 테스트 검증용 시뮬레이션
        public void SimulateScroll(float delta)
        {
            TargetFocusDistance = Mathf.Clamp(TargetFocusDistance + delta, minFocusDistance, maxFocusDistance);
        }
    }
}
