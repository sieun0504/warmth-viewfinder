using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    public class Stage4Validator : MonoBehaviour
    {
        public bool IsValidationComplete { get; private set; } = false;
        public bool IsAllChecksPassed { get; private set; } = false;
        public string DiagnosticReport { get; private set; } = string.Empty;

        // 컴포넌트 참조
        private PlayerController _player;
        private CameraViewfinder _viewfinder;
        private PostProcessingController _ppController;
        private WarmthHazeSystem _hazeSystem;
        private readonly List<WarmthSpotTarget> _spots = new List<WarmthSpotTarget>();

        // 진단 상태 플래그
        private bool _p1CoreBindingOk = false;
        private bool _p2ThreeSpotsPlacedOk = false;
        private bool _p3ParticlesAndCollidersOk = false;
        private bool _p4HazeSystemReadyOk = false;

        // 패시브 실시간 관측 데이터 (플레이어 조작 간섭 없음)
        private bool _observedAimHiding = false;
        private bool _observedDistanceDisappear = false;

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
            _hazeSystem = FindFirstObjectByType<WarmthHazeSystem>();

            _p1CoreBindingOk = (_player != null && _viewfinder != null && _ppController != null);

            // 3대 스팟 검색
            _spots.Clear();
            _spots.AddRange(FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None));

            _p2ThreeSpotsPlacedOk = (_spots.Count >= 3);

            // 파티클 & 콜라이더 검증
            bool allComponentsOk = true;
            foreach (var spot in _spots)
            {
                if (spot.HazeParticle == null || spot.GetComponent<Collider>() == null)
                {
                    allComponentsOk = false;
                    break;
                }
            }
            _p3ParticlesAndCollidersOk = (_p2ThreeSpotsPlacedOk && allComponentsOk);
            _p4HazeSystemReadyOk = (_hazeSystem != null);

            IsValidationComplete = true;
            UpdateDiagnosticReport();
            Debug.Log("[Stage4Validator] 4단계 신기루 아지랑이 시스템 패시브 진단기 초기화 완료");
        }

        private void Update()
        {
            if (_hazeSystem != null && _hazeSystem.IsAimingWithCamera)
            {
                _observedAimHiding = true;
            }

            for (int i = 0; i < _spots.Count; i++)
            {
                if (_spots[i].IsTooClose)
                {
                    _observedDistanceDisappear = true;
                }
            }

            IsAllChecksPassed = _p1CoreBindingOk && _p2ThreeSpotsPlacedOk && 
                                _p3ParticlesAndCollidersOk && _p4HazeSystemReadyOk;

            UpdateDiagnosticReport();
        }

        private void UpdateDiagnosticReport()
        {
            string aimModeStatus = (_hazeSystem != null && _hazeSystem.IsAimingWithCamera)
                ? "[우클릭 뷰파인더 뷰] -> 아지랑이 숨김 (카메라 렌즈 안 미노출)"
                : "[일반 맨눈 뷰] -> 아지랑이 표시 (거리 반응 모드)";

            string spotsInfo = "";
            for (int i = 0; i < _spots.Count; i++)
            {
                var s = _spots[i];
                string stateStr;
                if (s.IsHiddenByViewfinder) stateStr = "뷰파인더 숨김";
                else if (s.IsTooClose) stateStr = "근접 소멸(신기루)";
                else stateStr = "피어오름(ON)";

                spotsInfo += $"  • {s.SpotName}: {s.DistanceToPlayer:F1}m [{stateStr}]\n";
            }

            DiagnosticReport =
                "=== [4단계: 온기 아지랑이 시스템 진단 HUD] ===\n" +
                $"- 1. 코어 바인딩 (Player/Viewfinder/DoF): {(_p1CoreBindingOk ? "PASS" : "FAIL")}\n" +
                $"- 2. 대장간 3개 스팟(화로, 모루, 의자) 배치: {(_p2ThreeSpotsPlacedOk ? $"PASS ({_spots.Count}/3)" : $"FAIL ({_spots.Count}/3)")}\n" +
                $"- 3. 파티클 시스템 & 피사체 콜라이더: {(_p3ParticlesAndCollidersOk ? "PASS" : "FAIL")}\n" +
                $"- 4. 거리 신기루 & 뷰파인더 숨김 컨트롤러: {(_p4HazeSystemReadyOk ? "PASS" : "FAIL")}\n" +
                "--------------------------------------------------\n" +
                $"[현재 시야 상태]: {aimModeStatus}\n" +
                $"[스팟별 실시간 거리 및 아지랑이 상태]:\n{spotsInfo}" +
                "--------------------------------------------------\n" +
                $"[경험 검증]: 근접 소멸 관측={(_observedDistanceDisappear ? "확인됨" : "접근 대기")}, " +
                $"카메라 뷰 숨김 관측={(_observedAimHiding ? "확인됨" : "조준 대기")}";
        }

        private void OnGUI()
        {
            // 좌상단 진단 패널
            GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.90f);
            GUI.Box(new Rect(10, 10, 530, 260), GUIContent.none);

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

            GUI.Label(new Rect(20, 15, 510, 22), "대장간과 온기의 뷰파인더 — 4단계 온기 아지랑이 검증기", titleStyle);

            style.normal.textColor = IsAllChecksPassed ? new Color(0.4f, 1.0f, 0.4f) : new Color(1.0f, 0.85f, 0.4f);
            GUI.Label(new Rect(20, 38, 510, 218), DiagnosticReport, style);
        }
    }
}
