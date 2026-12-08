using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public class Stage7Validator : MonoBehaviour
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
            Debug.Log("[Stage7Validator] 7단계 폴라로이드 연속 촬영 다중 스택 및 공간 아카이빙 진단기 초기화 완료");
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
            int handCount = _archiver != null ? _archiver.PhotosInHandCount : 0;
            bool holding = _archiver != null && _archiver.HasPhotoInHand;
            bool canPin = _archiver != null && _archiver.CanPinToWall;
            bool inspecting = _archiver != null && _archiver.IsInspectingPhoto;

            string holdingStatus = holding && _archiver.CurrentHoldingPhoto != null
                ? $"소지 중: {handCount}장 (최근 상단 사진: #{_archiver.CurrentHoldingPhoto.PhotoIndex} '{_archiver.CurrentHoldingPhoto.TargetSpotName}')"
                : "(손에 사진 없음 — 우클릭 조준 + 좌클릭으로 연속 촬영 가능)";

            string pinPromptStatus = canPin
                ? $"[벽면 감지됨] -> [E]키를 눌러 최근 사진(#{(_archiver.CurrentHoldingPhoto != null ? _archiver.CurrentHoldingPhoto.PhotoIndex : 0)})부터 1장 부착 가능!"
                : (holding ? $"벽면으로 다가가세요 (남은 {handCount}장 순차 부착 가능)" : "대기 중");

            string inspectStatus = "일반 뷰";
            if (inspecting)
            {
                if (_archiver.IsFountainPenMode)
                    inspectStatus = "✒️ 만년필 손글씨/스케치 모드 진행 중";
                else
                    inspectStatus = "액자 감상 중 ([B] 만년필 필기, [Delete] 사진 삭제)";
            }

            DiagnosticReport =
                "=== [7단계: 폴라로이드 연속 촬영 & 만년필 서명/삭제 아카이빙 HUD] ===\n" +
                $"- 1. 1~5단계 코어 파이프라인 통합 바인딩: {(_p1CoreBindingOk ? "PASS" : "FAIL")}\n" +
                $"- 2. ScreenCaptureArchiver LIFO 다중 스택 & 만년필 엔진: {(_p2ArchiverReadyOk ? "PASS" : "FAIL")}\n" +
                $"- 3. 대장간 기억의 벽(ArchiveWall) & 사방 외벽: {(_p3ArchiveWallPlacedOk ? "PASS" : "FAIL")}\n" +
                "--------------------------------------------------\n" +
                $"[촬영된 폴라로이드 사진 총수]: {captured}장\n" +
                $"[손에 든 사진 스택 (LIFO)]: {holdingStatus}\n" +
                $"[대장간 벽에 부착/전시된 사진]: {pinned}장\n" +
                $"[벽면 부착 인터랙션 상태]: {pinPromptStatus}\n" +
                $"[사진 감상 모드 상태]: {inspectStatus}\n" +
                "--------------------------------------------------\n" +
                "조작 안내: 벽면 사진을 보고 [E] 감상 -> [B] 만년필로 날짜/제목/그림 직접 적기 -> [Delete] 사진 삭제";
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) return;

            // 사진 캡처 중에는 HUD 숨김 (순수 프레임 캡처)
            if (ScreenCaptureArchiver.IsCapturingFrame) return;

            // 좌상단 진단 패널
            GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.92f);
            GUI.Box(new Rect(10, 10, 560, 280), GUIContent.none);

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
                normal = { textColor = new Color(1.0f, 0.85f, 0.4f) }
            };

            GUI.Label(new Rect(20, 16, 540, 22), "할아버지의 대장간과 온기의 뷰파인더 — 7단계 연속 촬영 & LIFO 아카이빙", titleStyle);

            GUIStyle textStyle = new GUIStyle(style)
            {
                normal = { textColor = new Color(0.9f, 0.9f, 0.9f) },
                wordWrap = true
            };

            GUI.Label(new Rect(20, 42, 540, 240), DiagnosticReport, textStyle);
        }
    }
}
