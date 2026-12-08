using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    public class Stage3Validator : MonoBehaviour
    {
        public bool IsValidationComplete { get; private set; } = false;
        public bool IsAllChecksPassed { get; private set; } = false;
        public string DiagnosticReport { get; private set; } = string.Empty;

        private PlayerController _player;
        private CameraViewfinder _viewfinder;
        private PostProcessingController _ppController;
        private CameraDeskStand _deskStand;
        private Volume _volume;

        // 초기 시스템 정적 검증 상태
        private bool _p1BindingOk = false;
        private bool _p2VolumeOk = false;
        private bool _p3InitialRestingOk = false;

        // 플레이어 행동 패시브 모니터링 상태 (강제 조작 없음)
        private bool _observedPickup = false;
        private bool _observedAiming = false;
        private bool _observedWheelScroll = false;
        private bool _observedInFocus = false;
        private float _lastObservedFocus = -1f;

        private void Start()
        {
            StartCoroutine(RunInitialStaticValidation());
        }

        private IEnumerator RunInitialStaticValidation()
        {
            yield return new WaitForSeconds(0.2f);

            // 1. 컴포넌트 바인딩 확인
            _player = FindFirstObjectByType<PlayerController>();
            _viewfinder = FindFirstObjectByType<CameraViewfinder>();
            _ppController = FindFirstObjectByType<PostProcessingController>();
            _deskStand = FindFirstObjectByType<CameraDeskStand>(FindObjectsInactive.Include);
            _volume = FindFirstObjectByType<Volume>();

            _p1BindingOk = (_player != null && _viewfinder != null && _ppController != null);

            // 2. HDRP Volume 및 DepthOfField & Bloom 오버라이드 유효성
            bool hasDof = false;
            bool hasBloom = false;
            if (_volume != null && _volume.profile != null)
            {
                hasDof = _volume.profile.Has<DepthOfField>();
                hasBloom = _volume.profile.Has<Bloom>();
            }
            _p2VolumeOk = (hasDof && hasBloom);

            // 3. 카메라 책상 거치 및 시작 시 빈손 상태 확인 (사용자 조작 전 초기 상태)
            _p3InitialRestingOk = (_deskStand != null && _deskStand.IsCameraOnDesk) && 
                                  (_viewfinder != null && !_viewfinder.HasCamera);

            if (_ppController != null)
            {
                _lastObservedFocus = _ppController.TargetFocusDistance;
            }

            IsValidationComplete = true;
            UpdateDiagnosticReport();
            Debug.Log("[Stage3Validator] 3단계 패시브 모니터링 검증기 초기화 완료 (조작 간섭 없음)");
        }

        private void Update()
        {
            if (_viewfinder == null || _ppController == null) return;

            // 1. 플레이어가 카메라를 실제로 집어 들었는지 감지
            if (_viewfinder.HasCamera)
            {
                _observedPickup = true;
            }

            // 2. 플레이어가 우클릭으로 조준 모드에 들어갔는지 감지
            if (_viewfinder.IsAiming)
            {
                _observedAiming = true;
            }

            // 3. 플레이어가 마우스 휠로 초점 거리를 조절했는지 감지
            if (_lastObservedFocus >= 0f && Mathf.Abs(_ppController.TargetFocusDistance - _lastObservedFocus) > 0.3f)
            {
                _observedWheelScroll = true;
            }

            // 4. 피사체와 초점이 일치해 정초점 블룸이 켜졌는지 감지
            if (_ppController.IsInFocus && _ppController.CurrentBloomIntensity > 0.5f)
            {
                _observedInFocus = true;
            }

            UpdateDiagnosticReport();
        }

        private void UpdateDiagnosticReport()
        {
            IsAllChecksPassed = _p1BindingOk && _p2VolumeOk && _p3InitialRestingOk;

            DiagnosticReport = $"[3단계 포스트 프로세싱 피드백 검증 현황]\n" +
                               $"- 1. 플레이어 & PostProcessingController 바인딩: {(_p1BindingOk ? "PASS" : "FAIL")}\n" +
                               $"- 2. HDRP Volume (DepthOfField, Bloom) 오버라이드: {(_p2VolumeOk ? "PASS" : "FAIL")}\n" +
                               $"- 3. 시작 시 빈손 & 책상 위 카메라 거치 상태: {(_p3InitialRestingOk ? "PASS" : "FAIL")}\n" +
                               $"- 4. [실시간 조작] 카메라 습득: {(_observedPickup ? "감지됨 (OK)" : "대기 중")}\n" +
                               $"- 5. [실시간 조작] 우클릭 뷰파인더 조준: {(_observedAiming ? "감지됨 (OK)" : "대기 중")}\n" +
                               $"- 6. [실시간 조작] 마우스 휠 초점 조절: {(_observedWheelScroll ? "감지됨 (OK)" : "대기 중")}\n" +
                               $"- 7. [실시간 조작] 정초점 일치 & 블룸 광채: {(_observedInFocus ? "달성 완료 (OK)" : "대기 중")}";
        }

        private void OnGUI()
        {
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(15, 15, 430, 310), GUI.skin.box);
            GUILayout.Label("<b>[할아버지의 대장간 — 3단계 초점 & 블룸 프로토타입]</b>");
            GUILayout.Space(4);

            if (_player != null && _viewfinder != null && _ppController != null)
            {
                GUILayout.Label($"• 카메라 상태: {(_viewfinder.HasCamera ? "<color=#88ff88><b>손에 소지 중 (Equipped)</b></color>" : "<color=#ffcc66>책상 위에 놓여 있음 (On Desk)</color>")}");
                GUILayout.Label($"• 조작 모드: <b>{_player.CurrentState}</b> (FOV: {_viewfinder.CurrentFov:F1}°)");
                GUILayout.Label($"• 수동 초점 거리: <b>{_ppController.CurrentFocusDistance:F1}m</b> (피사체 거리: {_ppController.ActualTargetDistance:F1}m)");
                GUILayout.Label($"• 정초점 체결: {(_ppController.IsInFocus ? "<color=#ffff55><b>✦ 정초점 일치 (In Focus) ✦</b></color>" : "<color=#aaaaaa>초점 조절 중...</color>")}");
                GUILayout.Label($"• 블룸 광채 강도: {_ppController.CurrentBloomIntensity:F2}");
            }

            GUILayout.Space(6);
            bool isReady = _p1BindingOk && _p2VolumeOk && _p3InitialRestingOk;
            GUI.color = isReady ? Color.green : Color.yellow;
            GUILayout.Label(isReady
                ? "✔ 3단계 시스템 준비 완료 (자유롭게 조작하세요)"
                : "⏳ 3단계 환경 초기화 확인 중...");

            GUI.color = Color.white;
            GUILayout.Space(6);
            GUILayout.Label("<color=#cccccc><size=11>조작법:\n" +
                            "1. 책상으로 다가가 <b>[E]</b>를 눌러 카메라를 집어 듭니다.\n" +
                            "2. <b>[우클릭]</b>을 눌러 뷰파인더 모드로 들어갑니다.\n" +
                            "3. <b>[마우스 휠 스크롤]</b>을 돌려 피사체 거리에 초점을 맞춥니다.\n" +
                            "   → 초점이 맞으면 따스한 빛(Bloom)이 환하게 번집니다.\n" +
                            "4. 책상으로 돌아와 <b>[E]</b>를 누르면 카메라를 책상에 내려놓습니다.</size></color>");
            GUILayout.EndArea();
        }
    }
}
