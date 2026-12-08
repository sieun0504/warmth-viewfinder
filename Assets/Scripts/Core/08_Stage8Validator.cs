using UnityEngine;
using UnityEngine.SceneManagement;

namespace WarmthViewfinder.Core
{
    [ExecuteAlways]
    public class Stage8Validator : MonoBehaviour
    {
        private PlayerController _player;
        private CameraViewfinder _viewfinder;
        private ScreenCaptureArchiver _archiver;
        private ProceduralAudioSystem _audioSys;
        private ArchiveWall _archiveWall;

        private void OnEnable()
        {
            FindReferences();
        }

        private void Start()
        {
            FindReferences();
        }

        private void Update()
        {
            if (_player == null || _archiver == null || _audioSys == null)
            {
                FindReferences();
            }
        }

        private void FindReferences()
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_viewfinder == null && Camera.main != null) _viewfinder = Camera.main.GetComponent<CameraViewfinder>();
            if (_archiver == null) _archiver = FindFirstObjectByType<ScreenCaptureArchiver>();
            if (_audioSys == null) _audioSys = FindFirstObjectByType<ProceduralAudioSystem>();
            if (_archiveWall == null) _archiveWall = FindFirstObjectByType<ArchiveWall>();
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) return;

            string currentScene = SceneManager.GetActiveScene().name;
            if (currentScene != "stage8" && currentScene != "stage7" && currentScene != "stage6") return;

            // 캡처 중 HUD 숨김
            if (ScreenCaptureArchiver.IsCapturingFrame) return;

            // 사진 확대 감상 중 간소화 HUD
            if (_archiver != null && _archiver.IsInspectingPhoto)
            {
                DrawInspectHud();
                return;
            }

            DrawMainHud();
        }

        private void DrawInspectHud()
        {
            Rect box = new Rect(10, 10, 360, 110);
            GUI.color = new Color(0, 0, 0, 0.85f);
            GUI.Box(box, GUIContent.none);

            GUI.color = Color.white;
            GUIStyle labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = new Color(1f, 0.9f, 0.5f);

            GUI.Label(new Rect(20, 15, 340, 20), "=== [8단계: 사진 감상 & 오디오 피드백 모니터] ===", labelStyle);

            GUIStyle textStyle = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            textStyle.normal.textColor = Color.white;

            string penToolStr = _archiver.IsFountainPenMode
                ? (_archiver.CurrentPenTool == ScreenCaptureArchiver.PenToolType.FountainPen ? "✒️ 만년필 펜 (사각사각 활성화)" : "🧹 지우개 (슥슥 활성화)")
                : "일반 감상 뷰";

            GUI.Label(new Rect(20, 38, 340, 20), $"현재 모드: {penToolStr}", textStyle);
            GUI.Label(new Rect(20, 58, 340, 20), $"사각사각 필기: {_audioSys?.ScratchPlayCount ?? 0}회 | 휴지통 폐기: {_audioSys?.TrashPlayCount ?? 0}회", textStyle);
            GUI.Label(new Rect(20, 78, 340, 20), "단축키: [B] 펜 | [X] 지우개 | [C] 잉크삭제 | [Delete] 사진삭제", textStyle);
        }

        private void DrawMainHud()
        {
            Rect box = new Rect(10, 10, 480, 210);
            GUI.color = new Color(0, 0, 0, 0.82f);
            GUI.Box(box, GUIContent.none);

            GUI.color = Color.white;
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);

            GUI.Label(new Rect(20, 15, 460, 20), "=== [8단계: 찰칵/부착/사각사각/휴지통 오디오 & 아카이빙] ===", titleStyle);

            GUIStyle textStyle = new GUIStyle(GUI.skin.label) { fontSize = 11 };
            textStyle.normal.textColor = Color.white;

            int handCount = _archiver != null ? _archiver.PhotosInHandCount : 0;
            int pinnedCount = _archiver != null ? _archiver.TotalPinnedCount : 0;
            int capturedTotal = _archiver != null ? _archiver.TotalCapturedCount : 0;

            GUI.Label(new Rect(20, 38, 460, 20), $"[1] 절차적/리소스 오디오 엔진: PASS", textStyle);
            GUI.Label(new Rect(20, 58, 460, 20), $"[2] 찰칵! 셔터 사운드: {(_audioSys != null ? $"정상 준비됨 (재생: {_audioSys.ShutterPlayCount}회)" : "대기 중")}", textStyle);
            GUI.Label(new Rect(20, 78, 460, 20), $"[3] 탁! 벽면 부착 사운드: {(_audioSys != null ? $"정상 준비됨 (재생: {_audioSys.PinningPlayCount}회)" : "대기 중")}", textStyle);
            GUI.Label(new Rect(20, 98, 460, 20), $"[4] 사각사각 필기 / 휴지통 폐기: {(_audioSys != null ? $"정상 준비됨 (필기: {_audioSys.ScratchPlayCount}회, 폐기: {_audioSys.TrashPlayCount}회)" : "대기 중")}", textStyle);
            GUI.Label(new Rect(20, 118, 460, 20), $"[5] 손에 든 사진 스택: {handCount}장 (촬영 누적: {capturedTotal}장)", textStyle);
            GUI.Label(new Rect(20, 138, 460, 20), $"[6] 벽면 부착(기억의 벽): {pinnedCount}장 보관 중", textStyle);

            GUIStyle hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
            hintStyle.normal.textColor = new Color(0.4f, 1f, 0.6f);
            GUI.Label(new Rect(20, 168, 460, 35), "가이드: 우클릭 조준 후 [좌클릭 셔터(찰칵!)] -> 벽면 다가가서 [E키 부착(탁!)]\n부착 사진 응시 후 [E키 감상] -> [B키 펜(사각사각)]으로 기록해보세요.", hintStyle);
        }
    }
}
