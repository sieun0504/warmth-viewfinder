using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    public class Stage5Validator : MonoBehaviour
    {
        public bool IsValidationComplete { get; private set; } = false;
        public bool IsAllChecksPassed { get; private set; } = false;
        public string DiagnosticReport { get; private set; } = string.Empty;

        // 컴포넌트 참조
        private PlayerController _player;
        private CameraViewfinder _viewfinder;
        private PostProcessingController _ppController;
        private PermanentLightingSystem _lightingSystem;
        private readonly List<WarmthSpotTarget> _spots = new List<WarmthSpotTarget>();

        // 시스템 검증 플래그
        private bool _p1CoreBindingOk = false;
        private bool _p2ThreeSpotsPlacedOk = false;
        private bool _p3LightingSystemReadyOk = false;

        // 패시브 실시간 관측 데이터 (플레이어 조작 간섭 없음)
        private bool _observedAimLightToggle = false;
        private int _fixedSpotCount = 0;

        private void OnEnable()
        {
            GameEvents.OnSpotLightFixed += HandleSpotLightFixed;
        }

        private void OnDisable()
        {
            GameEvents.OnSpotLightFixed -= HandleSpotLightFixed;
        }

        private void HandleSpotLightFixed(int spotId)
        {
            _fixedSpotCount++;
        }

        private void Start()
        {
            StartCoroutine(RunInitialValidation());
        }

        private IEnumerator RunInitialValidation()
        {
            yield return new WaitForSeconds(0.25f);

            _player = FindFirstObjectByType<PlayerController>();
            _viewfinder = FindFirstObjectByType<CameraViewfinder>();
            _ppController = FindFirstObjectByType<PostProcessingController>();
            _lightingSystem = FindFirstObjectByType<PermanentLightingSystem>();

            _p1CoreBindingOk = (_player != null && _viewfinder != null && _ppController != null);

            // 3대 스팟 검색
            _spots.Clear();
            _spots.AddRange(FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None));

            _p2ThreeSpotsPlacedOk = (_spots.Count >= 3);
            _p3LightingSystemReadyOk = (_lightingSystem != null);

            IsValidationComplete = true;
            UpdateDiagnosticReport();
            Debug.Log("[Stage5Validator] 5단계 영구 웜톤 라이팅 패시브 진단기 초기화 완료");
        }

        private void Update()
        {
            if (_viewfinder != null && _viewfinder.IsAiming)
            {
                _observedAimLightToggle = true;
            }

            IsAllChecksPassed = _p1CoreBindingOk && _p2ThreeSpotsPlacedOk && _p3LightingSystemReadyOk;

            UpdateDiagnosticReport();
        }

        private void UpdateDiagnosticReport()
        {
            string aimStatus = (_viewfinder != null && _viewfinder.IsAiming && _viewfinder.HasCamera)
                ? "[카메라 든 뷰 (우클릭)] -> 미정착 라이트 즉시 점등 (ON)"
                : "[카메라 내린 뷰 (맨눈)] -> 미정착 라이트 소등 (OFF)";

            string currentAimTarget = (_lightingSystem != null && _lightingSystem.CurrentAimedSpot != null)
                ? _lightingSystem.CurrentAimedSpot.SpotName
                : "(없음 - 조준 대기)";

            int fixedCount = 0;
            string spotStatusText = "";
            for (int i = 0; i < _spots.Count; i++)
            {
                var s = _spots[i];
                if (s.IsLightFixed) fixedCount++;
                string stateStr = s.IsLightFixed ? "영구 정착됨 (FIXED)" : "미정착 (조준 시만 점등)";
                spotStatusText += $"  • {s.SpotName}: [{stateStr}]\n";
            }

            bool allFixed = (_spots.Count > 0 && fixedCount >= _spots.Count);

            DiagnosticReport =
                "=== [5단계: 영구 웜톤 라이팅 정착 진단 HUD] ===\n" +
                $"- 1. 코어 바인딩 (Player/Viewfinder/DoF): {(_p1CoreBindingOk ? "PASS" : "FAIL")}\n" +
                $"- 2. 대장간 3개 스팟(화로, 모루, 의자) 배치: {(_p2ThreeSpotsPlacedOk ? $"PASS ({_spots.Count}/3)" : $"FAIL ({_spots.Count}/3)")}\n" +
                $"- 3. PermanentLightingSystem 컨트롤러: {(_p3LightingSystemReadyOk ? "PASS" : "FAIL")}\n" +
                "--------------------------------------------------\n" +
                $"[카메라 듦/내림 실시간 반응]: {aimStatus}\n" +
                $"[현재 조준 중인 스팟]: {currentAimTarget}\n" +
                $"[스팟별 영구 라이팅 정착 현황]: ({fixedCount}/{_spots.Count}개 정착 완료)\n{spotStatusText}" +
                "--------------------------------------------------\n" +
                (allFixed
                    ? "★ 축하합니다! 대장간의 모든 온기 빛이 영구적으로 회복되었습니다!"
                    : "조작 안내: 우클릭으로 조준하여 렌즈 속 빛을 확인하고, [좌클릭 셔터]를 눌러 영구 정착시키세요.");
        }

        private void OnGUI()
        {
            // 좌상단 진단 패널
            GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.92f);
            GUI.Box(new Rect(10, 10, 540, 275), GUIContent.none);

            GUI.color = Color.white;
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Normal
            };

            GUIStyle titleStyle = new GUIStyle(style)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1.0f, 0.75f, 0.3f) }
            };

            GUI.Label(new Rect(20, 15, 520, 22), "대장간과 온기의 뷰파인더 — 5단계 영구 웜톤 라이팅 검증기", titleStyle);

            style.normal.textColor = IsAllChecksPassed ? new Color(0.4f, 1.0f, 0.4f) : new Color(1.0f, 0.85f, 0.4f);
            GUI.Label(new Rect(20, 38, 520, 230), DiagnosticReport, style);
        }
    }
}
