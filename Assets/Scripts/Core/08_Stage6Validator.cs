using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public class Stage6Validator : MonoBehaviour
    {
        public bool IsValidationComplete { get; private set; } = false;
        public bool IsAllChecksPassed { get; private set; } = false;
        public string DiagnosticReport { get; private set; } = string.Empty;

        // 컴포넌트 참조
        private PlayerController _player;
        private CameraViewfinder _viewfinder;
        private PostProcessingController _ppController;
        private PermanentLightingSystem _lightingSystem;
        private ScreenCaptureArchiver _archiver;
        private ArchiveWall _archiveWall;

        // 시스템 검증 플래그
        private bool _p1CoreBindingOk = false;
        private bool _p2ArchiverReadyOk = false;
        private bool _p3ArchiveWallPlacedOk = false;

        private void OnEnable()
        {
            if (!Application.isPlaying)
            {
                EnsureWallsInEditMode();
            }
        }

        private void EnsureWallsInEditMode()
        {
            ArchiveWall.EnsureWorkshopEnclosureWalls();
            if (FindFirstObjectByType<ArchiveWall>() == null)
            {
                ArchiveWall.CreateMemoryArchiveWall(new Vector3(0, 1.6f, -3.8f), Quaternion.identity);
            }
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                StartCoroutine(RunInitialValidation());
            }
        }

        private IEnumerator RunInitialValidation()
        {
            yield return new WaitForSeconds(0.25f);

            _player = FindFirstObjectByType<PlayerController>();
            _viewfinder = FindFirstObjectByType<CameraViewfinder>();
            _ppController = FindFirstObjectByType<PostProcessingController>();
            _lightingSystem = FindFirstObjectByType<PermanentLightingSystem>();
            _archiver = FindFirstObjectByType<ScreenCaptureArchiver>();
            _archiveWall = FindFirstObjectByType<ArchiveWall>();

            _p1CoreBindingOk = (_player != null && _viewfinder != null && _ppController != null && _lightingSystem != null);
            _p2ArchiverReadyOk = (_archiver != null);
            _p3ArchiveWallPlacedOk = (_archiveWall != null);

            IsValidationComplete = true;
            UpdateDiagnosticReport();
            Debug.Log("[Stage6Validator] 6단계 폴라로이드 사진 촬영 및 공간 아카이빙 진단기 초기화 완료");
        }

        private void Update()
        {
            if (_archiver == null) _archiver = FindFirstObjectByType<ScreenCaptureArchiver>();
            if (_archiveWall == null) _archiveWall = FindFirstObjectByType<ArchiveWall>();

            _p2ArchiverReadyOk = (_archiver != null);
            _p3ArchiveWallPlacedOk = (_archiveWall != null);

            IsAllChecksPassed = _p1CoreBindingOk && _p2ArchiverReadyOk && _p3ArchiveWallPlacedOk;

            UpdateDiagnosticReport();
        }

        private void UpdateDiagnosticReport()
        {
            int captured = _archiver != null ? _archiver.TotalCapturedCount : 0;
            int pinned = _archiver != null ? _archiver.TotalPinnedCount : 0;
            bool holding = _archiver != null && _archiver.HasPhotoInHand;
            bool canPin = _archiver != null && _archiver.CanPinToWall;
            bool inspecting = _archiver != null && _archiver.IsInspectingPhoto;

            string holdingStatus = holding
                ? $"소지 중: [{_archiver.CurrentHoldingPhoto.TargetSpotName} #{_archiver.CurrentHoldingPhoto.PhotoIndex}]"
                : "(빈손 - 셔터로 사진 촬영 가능)";

            string pinPromptStatus = canPin
                ? "[벽면 감지됨] -> [E]키를 눌러 사진 걸기 가능!"
                : (holding ? "벽면으로 다가가세요 (3.5m 이내)" : "대기 중");

            DiagnosticReport =
                "=== [6단계: 폴라로이드 촬영 및 공간 아카이빙 진단 HUD] ===\n" +
                $"- 1. 1~5단계 코어 파이프라인 통합 바인딩: {(_p1CoreBindingOk ? "PASS" : "FAIL")}\n" +
                $"- 2. ScreenCaptureArchiver 캡처/아카이빙 엔진: {(_p2ArchiverReadyOk ? "PASS" : "FAIL")}\n" +
                $"- 3. 대장간 기억의 벽(ArchiveWall) 배치: {(_p3ArchiveWallPlacedOk ? "PASS" : "FAIL")}\n" +
                "--------------------------------------------------\n" +
                $"[촬영된 폴라로이드 사진 총수]: {captured}장\n" +
                $"[대장간 벽에 전시/아카이빙된 사진]: {pinned}장\n" +
                $"[현재 손에 든 사진 상태]: {holdingStatus}\n" +
                $"[벽면 부착 인터랙션 상태]: {pinPromptStatus}\n" +
                $"[사진 감상 모드]: {(inspecting ? "활성화됨 (상세 확대 감상 중)" : "일반 뷰")}\n" +
                "--------------------------------------------------\n" +
                (pinned >= 3
                    ? "★ 멋집니다! 대장간 3대 온기 스팟의 사진이 벽면에 모두 아카이빙되었습니다!"
                    : "조작 안내: 우클릭 조준 후 [좌클릭 셔터]로 촬영하고, 기억의 벽에 다가가 [E]로 사진을 걸어보세요.");
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) return;

            // 사진 캡처 중에는 HUD 숨김 (순수 프레임 캡처)
            if (ScreenCaptureArchiver.IsCapturingFrame) return;

            // 좌상단 진단 패널
            GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.92f);
            GUI.Box(new Rect(10, 10, 550, 280), GUIContent.none);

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

            GUI.Label(new Rect(20, 15, 530, 22), "대장간과 온기의 뷰파인더 — 6단계 폴라로이드 아카이빙 검증기", titleStyle);

            style.normal.textColor = IsAllChecksPassed ? new Color(0.4f, 1.0f, 0.4f) : new Color(1.0f, 0.85f, 0.4f);
            GUI.Label(new Rect(20, 38, 530, 235), DiagnosticReport, style);
        }
    }
}
