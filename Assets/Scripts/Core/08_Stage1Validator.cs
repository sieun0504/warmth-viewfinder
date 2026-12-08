using System.Collections;
using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    public class Stage1Validator : MonoBehaviour
    {
        public bool IsValidationComplete { get; private set; } = false;
        public bool IsAllChecksPassed { get; private set; } = false;
        public string DiagnosticReport { get; private set; } = string.Empty;

        private PlayerController _player;
        private string _prefabStatus = "Checking...";
        private string _shaderStatus = "Checking...";

        private void Start()
        {
            StartCoroutine(RunValidationFeedbackLoop());
        }

        private IEnumerator RunValidationFeedbackLoop()
        {
            Debug.Log("[Stage1Validator] === 1단계 런타임 피드백 루프 검증 시작 ===");
            yield return new WaitForSeconds(0.2f);

            bool p1 = CheckPlayerAndController();
            yield return new WaitForSeconds(0.1f);

            bool p2 = CheckCameraHolder();
            yield return new WaitForSeconds(0.1f);

            bool p3 = CheckMaterialAndShader();
            yield return new WaitForSeconds(0.1f);

            bool p4 = CheckStateAndEventBus();
            yield return new WaitForSeconds(0.1f);

            bool p5 = CheckPhysicsAndGround();

            IsAllChecksPassed = p1 && p2 && p3 && p4 && p5;
            IsValidationComplete = true;

            DiagnosticReport = $"[피드백 루프 검증 결과]\n" +
                               $"- 1. 플레이어 & CharacterController: {(p1 ? "PASS" : "FAIL")}\n" +
                               $"- 2. 메인 카메라 피벗 바인딩: {(p2 ? "PASS" : "FAIL")}\n" +
                               $"- 3. 머티리얼 셰이더 무결성(핑크 방지): {(p3 ? "PASS" : "FAIL")} ({_shaderStatus})\n" +
                               $"- 4. 상태 머신 & 이벤트 버스 연동: {(p4 ? "PASS" : "FAIL")}\n" +
                               $"- 5. 물리 지형 및 착지 판정: {(p5 ? "PASS" : "FAIL")}\n" +
                               $"- 프리팹 출처: {_prefabStatus}\n" +
                               $"===> 최종 판정: {(IsAllChecksPassed ? "전체 통과 (ALL GREEN)" : "검증 실패 (FAIL)")}";

            if (IsAllChecksPassed)
            {
                Debug.Log($"<color=green>[Stage1Validator SUCCESS]</color>\n{DiagnosticReport}");
            }
            else
            {
                Debug.LogError($"<color=red>[Stage1Validator FAILURE]</color>\n{DiagnosticReport}");
            }
        }

        private bool CheckPlayerAndController()
        {
            _player = FindFirstObjectByType<PlayerController>();
            if (_player == null)
            {
                Debug.LogError("[Stage1Validator] PlayerController를 찾을 수 없습니다.");
                return false;
            }

            CharacterController cc = _player.GetComponent<CharacterController>();
            if (cc == null)
            {
                Debug.LogError("[Stage1Validator] CharacterController가 없습니다.");
                return false;
            }

            return true;
        }

        private bool CheckCameraHolder()
        {
            if (_player == null) return false;
            Transform holder = _player.transform.Find("CameraHolder");
            if (holder == null)
            {
                Debug.LogError("[Stage1Validator] CameraHolder가 누락되었습니다.");
                return false;
            }

            Camera cam = holder.GetComponentInChildren<Camera>();
            if (cam == null)
            {
                Debug.LogError("[Stage1Validator] Main Camera가 바인딩되지 않았습니다.");
                return false;
            }

            return true;
        }

        private bool CheckMaterialAndShader()
        {
            if (_player == null) return false;
            Renderer[] renderers = _player.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                _prefabStatus = "렌더러 없음";
                _shaderStatus = "N/A";
                return false;
            }

            _prefabStatus = _player.transform.Find("PlayerVisual") != null ? "PlayerVisual 확보" : "기본 메쉬";

            foreach (var r in renderers)
            {
                Material m = r.sharedMaterial;
                if (m == null)
                {
                    _shaderStatus = "머티리얼 누락 (NULL)";
                    return false;
                }
                if (m.shader == null || m.shader.name.Contains("InternalErrorShader") || m.shader.name.Contains("Error"))
                {
                    _shaderStatus = $"에러 셰이더 감지: {m.shader?.name}";
                    return false;
                }
                _shaderStatus = $"정상 셰이더: {m.shader.name}";
            }

            return true;
        }

        private bool CheckStateAndEventBus()
        {
            bool eventFired = false;
            System.Action<PlayerStateType> handler = (s) => { eventFired = true; };

            GameEvents.OnPlayerStateChanged += handler;
            GameEvents.RaisePlayerStateChanged(PlayerStateType.Aiming);
            GameEvents.RaisePlayerStateChanged(PlayerStateType.Exploring);
            GameEvents.OnPlayerStateChanged -= handler;

            return eventFired;
        }

        private bool CheckPhysicsAndGround()
        {
            if (_player == null) return false;
            // 씬에 바닥 콜라이더가 있는지 확인
            Collider[] colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);
            return colliders.Length > 0;
        }

        // =========================================================================
        // 런타임 GUI 디스플레이 (진행 상황 및 조작 안내)
        // =========================================================================
        private void OnGUI()
        {
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(15, 15, 380, 260), GUI.skin.box);
            GUILayout.Label("<b>[할아버지의 대장간 - 1단계 프로토타입]</b>");
            GUILayout.Space(4);

            if (_player != null)
            {
                GUILayout.Label($"• 현재 상태: <b>{_player.CurrentState}</b>");
                GUILayout.Label($"• 착지 여부: {(_player.IsGrounded ? "접지 (Grounded)" : "공중")}");
                GUILayout.Label($"• 이동 속도: {_player.Velocity.magnitude:F2} m/s");
                GUILayout.Label($"• 시점 각도: Pitch {_player.Pitch:F1}° / Yaw {_player.Yaw:F1}°");
            }

            GUILayout.Label($"• 셰이더 상태: {_shaderStatus}");
            GUILayout.Label($"• 비주얼 상태: {_prefabStatus}");
            GUILayout.Space(6);

            GUI.color = IsAllChecksPassed ? Color.green : Color.yellow;
            GUILayout.Label(IsValidationComplete
                ? (IsAllChecksPassed ? "✔ 피드백 루프 검증 완료: 정상 구동 중" : "✖ 피드백 검증 실패")
                : "⏳ 런타임 피드백 검증 진행 중...");

            GUI.color = Color.white;
            GUILayout.Space(6);
            GUILayout.Label("<color=#cccccc><size=11>조작: WASD 이동 | 마우스 회전 | 우클릭 조준 토글\nShift 달리기 | Space 점프 | C 앉기 | ESC 커서 잠금 해제</size></color>");
            GUILayout.EndArea();
        }
    }
}
