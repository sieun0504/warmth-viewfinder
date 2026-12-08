using System.Collections;
using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    public class Stage2Validator : MonoBehaviour
    {
        public bool IsValidationComplete { get; private set; } = false;
        public bool IsAllChecksPassed { get; private set; } = false;
        public string DiagnosticReport { get; private set; } = string.Empty;

        private PlayerController _player;
        private CameraViewfinder _viewfinder;
        private CameraDeskStand _deskStand;

        private void Start()
        {
            StartCoroutine(RunStage2ValidationLoop());
        }

        private IEnumerator RunStage2ValidationLoop()
        {
            Debug.Log("[Stage2Validator] === 2단계 대장간 책상 & 카메라 뷰파인더 피드백 루프 검증 시작 ===");
            yield return new WaitForSeconds(0.3f);

            // 1. 컴포넌트 바인딩 확인
            _player = FindFirstObjectByType<PlayerController>();
            _viewfinder = FindFirstObjectByType<CameraViewfinder>();
            _deskStand = FindFirstObjectByType<CameraDeskStand>(FindObjectsInactive.Include);

            bool p1 = _player != null && _viewfinder != null;
            yield return new WaitForSeconds(0.1f);

            // 2. 대장간 책상 & 카메라 거치대 존재 확인
            bool p2 = _deskStand != null;
            yield return new WaitForSeconds(0.1f);

            // 3. 시작 시 빈손(미소지) 상태 & 책상 위 거치 상태 검증
            bool p3 = (_deskStand != null && _deskStand.IsCameraOnDesk) && (_viewfinder != null && !_viewfinder.HasCamera);
            yield return new WaitForSeconds(0.1f);

            // 4. 미소지 상태에서 우클릭 조준 차단 (사일런트) 검증
            GameEvents.RaisePlayerStateChanged(PlayerStateType.Aiming);
            yield return new WaitForSeconds(0.15f);
            bool p4 = (_viewfinder != null && _viewfinder.TargetFov == 60f);

            // 5. 책상 상호작용: 카메라 집어 들기 검증
            if (_deskStand != null)
            {
                _deskStand.Interact();
            }
            yield return new WaitForSeconds(0.15f);
            bool p5 = (_viewfinder != null && _viewfinder.HasCamera) && (_deskStand != null && !_deskStand.IsCameraOnDesk);

            // 6. 소지 상태에서 우클릭 조준 FOV 35° 줌인 검증
            GameEvents.RaisePlayerStateChanged(PlayerStateType.Aiming);
            yield return new WaitForSeconds(0.4f);
            bool p6 = (_viewfinder != null && _viewfinder.TargetFov == 35f && _viewfinder.CurrentFov < 55f);

            // 7. 탐색 모드(60°) 복귀 검증
            GameEvents.RaisePlayerStateChanged(PlayerStateType.Exploring);
            yield return new WaitForSeconds(0.2f);
            bool p7 = (_viewfinder != null && _viewfinder.TargetFov == 60f);

            // 8. 책상 상호작용: 카메라를 다시 책상 위에 내려놓고 빈손 복귀 검증
            if (_deskStand != null)
            {
                _deskStand.Interact();
            }
            yield return new WaitForSeconds(0.2f);
            bool p8 = (_viewfinder != null && !_viewfinder.HasCamera) && (_deskStand != null && _deskStand.IsCameraOnDesk);

            // 9. 머티리얼 셰이더 무결성 검증 (책상 및 카메라)
            bool p9 = CheckMaterials();

            IsAllChecksPassed = p1 && p2 && p3 && p4 && p5 && p6 && p7 && p8 && p9;
            IsValidationComplete = true;

            DiagnosticReport = $"[2단계 대장간 책상 & 카메라 피드백 검증 결과]\n" +
                               $"- 1. 플레이어 & CameraViewfinder 바인딩: {(p1 ? "PASS" : "FAIL")}\n" +
                               $"- 2. 대장간 책상(Prop_Workbench) 배치: {(p2 ? "PASS" : "FAIL")}\n" +
                               $"- 3. 시작 시 빈손 & 책상 위 카메라 거치 상태: {(p3 ? "PASS" : "FAIL")}\n" +
                               $"- 4. 미소지 상태 우클릭 조준 차단 (사일런트): {(p4 ? "PASS" : "FAIL")}\n" +
                               $"- 5. [E] 책상에서 카메라 집어 들기: {(p5 ? "PASS" : "FAIL")}\n" +
                               $"- 6. 카메라 소지 후 우클릭 FOV 35° 줌인: {(p6 ? "PASS" : "FAIL")}\n" +
                               $"- 7. 우클릭 조준 해제 탐색 모드 복귀: {(p7 ? "PASS" : "FAIL")}\n" +
                               $"- 8. [E] 책상에 카메라 가지런히 내려놓기: {(p8 ? "PASS" : "FAIL")}\n" +
                               $"- 9. 책상/카메라 머티리얼 셰이더 무결성: {(p9 ? "PASS" : "FAIL")}\n" +
                               $"===> 최종 판정: {(IsAllChecksPassed ? "2단계 전체 통과 (ALL GREEN)" : "검증 실패 (FAIL)")}";

            if (IsAllChecksPassed)
            {
                Debug.Log($"<color=green>[Stage2Validator SUCCESS]</color>\n{DiagnosticReport}");
            }
            else
            {
                Debug.LogError($"<color=red>[Stage2Validator FAILURE]</color>\n{DiagnosticReport}");
            }
        }

        private bool CheckMaterials()
        {
            Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            foreach (var r in renderers)
            {
                if (r.gameObject.name.Contains("Camera") || r.gameObject.name.Contains("Workbench") || r.gameObject.name.Contains("Tabletop"))
                {
                    Material m = r.sharedMaterial;
                    if (m == null || m.shader == null || m.shader.name.Contains("InternalErrorShader"))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private void OnGUI()
        {
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(15, 15, 420, 310), GUI.skin.box);
            GUILayout.Label("<b>[할아버지의 대장간 — 2단계 뷰파인더 프로토타입]</b>");
            GUILayout.Space(4);

            if (_player != null && _viewfinder != null)
            {
                GUILayout.Label($"• 카메라 상태: {(_viewfinder.HasCamera ? "<color=#88ff88><b>손에 소지 중 (Equipped)</b></color>" : "<color=#ffcc66>책상 위에 놓여 있음 (On Desk)</color>")}");
                GUILayout.Label($"• 조작 모드: <b>{_player.CurrentState}</b>");
                GUILayout.Label($"• 카메라 FOV: <b>{_viewfinder.CurrentFov:F1}°</b> (목표: {_viewfinder.TargetFov:F0}°)");
                GUILayout.Label($"• 이동 속도: {_player.Velocity.magnitude:F2} m/s");
                GUILayout.Label($"• 상호작용 안내: {(string.IsNullOrEmpty(_viewfinder.ActiveInteractionPrompt) ? "<color=#888888>없음 (화면 깨끗함)</color>" : $"<color=yellow>{_viewfinder.ActiveInteractionPrompt}</color>")}");
            }

            GUILayout.Space(6);
            GUI.color = IsAllChecksPassed ? Color.green : Color.yellow;
            GUILayout.Label(IsValidationComplete
                ? (IsAllChecksPassed ? "✔ 2단계 피드백 루프 검증 완료: 정상 구동 중" : "✖ 피드백 검증 실패")
                : "⏳ 2단계 런타임 피드백 검증 진행 중...");

            GUI.color = Color.white;
            GUILayout.Space(6);
            GUILayout.Label("<color=#cccccc><size=11>조작법:\n" +
                            "1. 전방의 책상으로 다가가 <b>[E]</b>를 눌러 카메라를 듭니다.\n" +
                            "2. 카메라를 든 후 <b>[우클릭]</b>을 누르면 뷰파인더(35° FOV) 모드로 줌인.\n" +
                            "3. 들고 다닐 때는 화면에 문구가 뜨지 않으며, 책상으로 돌아와 <b>[E]</b>를 누르면 책상 위에 카메라를 가지런히 내려놓습니다.\n" +
                            "4. WASD 이동 | Shift 달리기 | Space 점프 | C 앉기</size></color>");
            GUILayout.EndArea();
        }
    }
}
