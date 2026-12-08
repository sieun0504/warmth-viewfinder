using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WarmthViewfinder.Core
{
    /// <summary>
    /// 9단계: stage14 인트로 시퀀스 컨트롤러 (타이틀 화면 -> 서사 내레이션 -> 인게임 페이드 인 + 첫 목표 안내)
    /// 코드-퍼스트 OnGUI 기반 오버레이로 별도 UI 프리팹 없이 즉시 동작하며,
    /// 인트로 진행 중에는 플레이어 이동/시점/카메라 조준/셔터/아카이빙 입력을 안전하게 잠급니다.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-500)]
    public class IntroSequenceController : MonoBehaviour
    {
        public static IntroSequenceController Instance { get; private set; }

        public enum IntroPhase
        {
            None,
            TitleScreen,
            Narration,
            FadeInToGameplay
        }

        [Header("1. 인트로 활성화 설정")]
        [Tooltip("체크 해제 시 인트로를 건너뛰고 바로 게임을 시작합니다. (에디터 빠른 테스트용)")]
        [SerializeField] private bool playIntroOnStart = true;

        [Tooltip("ESC 키로 인트로(타이틀/내레이션)를 즉시 건너뛸 수 있는지 여부입니다.")]
        [SerializeField] private bool allowSkipWithEscape = true;

        [Header("2. 타이틀 화면 문구")]
        [SerializeField] private string gameTitle = "할아버지의 대장간과 온기의 뷰파인더";
        [SerializeField] private string gameSubtitle = "식어버린 공방에 남은 기억을 필름에 담아내는 시간";
        [SerializeField] private string startButtonLabel = "시작하기";

        [Header("3. 서사 내레이션 컷 (원하는 만큼 수정/추가 가능)")]
        [TextArea(2, 4)]
        [SerializeField] private string[] narrationLines = new string[]
        {
            "오래 비워두었던 할아버지의 대장간으로 다시 발걸음을 옮겼다.\n불씨 하나 남지 않은 공방엔 묵직한 침묵과 서늘한 공기만이 감돈다.",
            "하지만 작업대 위의 낡은 카메라와 공방 곳곳의 작은 빛무리들은\n마치 그 시절의 온기가 아직 여기에 머물러 있다고 속삭이는 듯하다.",
            "이제 뷰파인더 너머로 그날의 기억들을 찾아 초점을 맞추고,\n대장간에 다시 따뜻한 숨결을 불어넣어 보자."
        };

        [Header("4. 페이드 및 목표 안내 배너 튜닝")]
        [Range(0.2f, 4.0f)]
        [SerializeField] private float textFadeSpeed = 2.0f;

        [Range(0.2f, 3.0f)]
        [SerializeField] private float gameplayFadeInSpeed = 0.85f;

        [Tooltip("인게임 진입 직후 화면 상단에 표시할 첫 안내 문구입니다.")]
        [SerializeField] private string firstObjectiveNotice =
            "작업대 위에 놓인 할아버지의 오래된 카메라를 들어보세요 — [WASD] 이동 / [E] 상호작용";

        [Range(0f, 15f)]
        [SerializeField] private float firstObjectiveDuration = 6.5f;

        public IntroPhase CurrentPhase { get; private set; } = IntroPhase.None;

        private int _narrationIndex = 0;
        private float _overlayAlpha = 1.0f;
        private float _contentAlpha = 0.0f;
        private float _objectiveTimer = 0.0f;
        private int _phaseEnteredFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureIntroControllerInStage14()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.name != "stage14" && activeScene.name != "stage15" && activeScene.name != "stage16") return;

            if (FindAnyObjectByType<IntroSequenceController>() != null) return;

            GameObject introObj = new GameObject("_IntroSequenceController");
            introObj.AddComponent<IntroSequenceController>();
            Debug.Log($"[IntroSequenceController] {activeScene.name} 씬에서 인트로 컨트롤러 자동 생성 완료");
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (playIntroOnStart)
            {
                BeginIntroSequence();
            }
            else
            {
                CurrentPhase = IntroPhase.None;
                GameEvents.SetIntroBlockingInput(false);
            }
        }

        private void Start()
        {
            // PlayerController.Start() 이후에도 인트로 중이면 커서가 잠기지 않도록 확실히 보장
            if (CurrentPhase == IntroPhase.TitleScreen || CurrentPhase == IntroPhase.Narration)
            {
                UnlockCursorForUI();
            }
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                GameEvents.SetIntroBlockingInput(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameEvents.SetIntroBlockingInput(false);
                Instance = null;
            }
        }

        public void BeginIntroSequence()
        {
            CurrentPhase = IntroPhase.TitleScreen;
            _narrationIndex = 0;
            _overlayAlpha = 1.0f;
            _contentAlpha = 0.0f;
            _objectiveTimer = 0.0f;
            _phaseEnteredFrame = Time.frameCount;

            GameEvents.SetIntroBlockingInput(true);
            UnlockCursorForUI();
        }

        private void Update()
        {
            if (_objectiveTimer > 0f)
            {
                _objectiveTimer = Mathf.Max(0f, _objectiveTimer - Time.deltaTime);
            }

            if (CurrentPhase == IntroPhase.None) return;

            if (CurrentPhase == IntroPhase.TitleScreen)
            {
                UnlockCursorForUI();
                _contentAlpha = Mathf.MoveTowards(_contentAlpha, 1.0f, Time.deltaTime * textFadeSpeed);
                HandleTitleInput();
            }
            else if (CurrentPhase == IntroPhase.Narration)
            {
                UnlockCursorForUI();
                _contentAlpha = Mathf.MoveTowards(_contentAlpha, 1.0f, Time.deltaTime * textFadeSpeed);
                HandleNarrationInput();
            }
            else if (CurrentPhase == IntroPhase.FadeInToGameplay)
            {
                _overlayAlpha = Mathf.MoveTowards(_overlayAlpha, 0.0f, Time.deltaTime * gameplayFadeInSpeed);
                if (_overlayAlpha <= 0.001f)
                {
                    FinishFadeIn();
                }
            }
        }

        private void HandleTitleInput()
        {
            if (Time.frameCount == _phaseEnteredFrame) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (allowSkipWithEscape && kb.escapeKey.wasPressedThisFrame)
                {
                    SkipIntroToGameplay();
                    return;
                }

                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                {
                    StartNarrationPhase();
                }
            }
        }

        private void HandleNarrationInput()
        {
            if (Time.frameCount == _phaseEnteredFrame) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (allowSkipWithEscape && kb.escapeKey.wasPressedThisFrame)
                {
                    SkipIntroToGameplay();
                    return;
                }

                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                {
                    AdvanceNarration();
                    return;
                }

                if (kb.leftArrowKey.wasPressedThisFrame && _narrationIndex > 0)
                {
                    _narrationIndex--;
                    _contentAlpha = 0.0f;
                    return;
                }
            }
        }

        private void StartNarrationPhase()
        {
            if (narrationLines == null || narrationLines.Length == 0)
            {
                StartFadeInToGameplay();
                return;
            }

            CurrentPhase = IntroPhase.Narration;
            _narrationIndex = 0;
            _contentAlpha = 0.0f;
            _phaseEnteredFrame = Time.frameCount;
        }

        private void AdvanceNarration()
        {
            if (narrationLines != null && _narrationIndex + 1 < narrationLines.Length)
            {
                _narrationIndex++;
                _contentAlpha = 0.0f;
                _phaseEnteredFrame = Time.frameCount;
            }
            else
            {
                StartFadeInToGameplay();
            }
        }

        private void SkipIntroToGameplay()
        {
            StartFadeInToGameplay();
        }

        private void StartFadeInToGameplay()
        {
            CurrentPhase = IntroPhase.FadeInToGameplay;
            _phaseEnteredFrame = Time.frameCount;
            _objectiveTimer = firstObjectiveDuration;

            // 페이드 인이 시작되는 시점부터 플레이어 조작 및 커서 잠금 활성화
            GameEvents.SetIntroBlockingInput(false);
            LockCursorForGameplay();
            GameEvents.RaiseIntroCompleted();
        }

        private void FinishFadeIn()
        {
            _overlayAlpha = 0.0f;
            CurrentPhase = IntroPhase.None;
            GameEvents.SetIntroBlockingInput(false);
        }

        private void UnlockCursorForUI()
        {
            if (Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
            }
            if (!Cursor.visible)
            {
                Cursor.visible = true;
            }
        }

        private void LockCursorForGameplay()
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null)
            {
                pc.LockCursor(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // =========================================================================
        // OnGUI 오버레이 렌더링 (엔딩/편지 UI와 통일된 다크 세피아 + 웜 골드 톤)
        // =========================================================================
        private void OnGUI()
        {
            if (ScreenCaptureArchiver.IsCapturingFrame) return;

            if (CurrentPhase == IntroPhase.TitleScreen)
            {
                DrawTitleOverlay();
                return;
            }

            if (CurrentPhase == IntroPhase.Narration)
            {
                DrawNarrationOverlay();
                return;
            }

            if (CurrentPhase == IntroPhase.FadeInToGameplay && _overlayAlpha > 0.005f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.04f, 0.03f, 0.02f, _overlayAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prev;
            }

            if (_objectiveTimer > 0f && !string.IsNullOrEmpty(firstObjectiveNotice))
            {
                DrawFirstObjectiveBanner();
            }
        }

        private void DrawTitleOverlay()
        {
            Color prev = GUI.color;
            float a = Mathf.Clamp01(_contentAlpha);

            // 대장간의 여운이 살짝 비치는 깊은 세피아 다크 배경
            GUI.color = new Color(0.05f, 0.035f, 0.025f, 0.90f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            // 상·하단 금빛 장식 라인
            float lineW = Mathf.Min(Screen.width - 120f, 640f);
            GUI.color = new Color(1.0f, 0.84f, 0.45f, 0.55f * a);
            GUI.DrawTexture(new Rect(cx - lineW * 0.5f, cy - 132f, lineW, 1.5f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - lineW * 0.5f, cy + 128f, lineW, 1.5f), Texture2D.whiteTexture);

            GUIStyle tagStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Normal
            };
            tagStyle.normal.textColor = new Color(0.85f, 0.75f, 0.58f, 0.9f * a);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 34,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            titleStyle.normal.textColor = new Color(1.0f, 0.90f, 0.62f, a);

            GUIStyle subStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                wordWrap = true
            };
            subStyle.normal.textColor = new Color(0.94f, 0.89f, 0.80f, 0.92f * a);

            GUIStyle hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13
            };
            hintStyle.normal.textColor = new Color(0.75f, 0.68f, 0.58f, 0.85f * a);

            GUI.color = Color.white;
            GUI.Label(new Rect(cx - 320f, cy - 115f, 640f, 24f), "WARMTH VIEWFINDER", tagStyle);
            GUI.Label(new Rect(cx - 420f, cy - 84f, 840f, 68f), gameTitle, titleStyle);
            GUI.Label(new Rect(cx - 380f, cy - 8f, 760f, 40f), gameSubtitle, subStyle);

            // 시작하기 버튼
            float btnW = 210f;
            float btnH = 44f;
            Rect startBtnRect = new Rect(cx - btnW * 0.5f, cy + 56f, btnW, btnH);

            GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold
            };
            btnStyle.normal.textColor = new Color(1.0f, 0.94f, 0.78f, a);
            btnStyle.hover.textColor = new Color(1.0f, 0.98f, 0.88f, a);

            GUI.color = new Color(0.95f, 0.78f, 0.45f, a);
            if (GUI.Button(startBtnRect, startButtonLabel, btnStyle))
            {
                StartNarrationPhase();
            }

            string hintText = allowSkipWithEscape
                ? "[Enter / Space] 계속하기   ·   [ESC] 바로 시작"
                : "[Enter / Space] 계속하기";
            GUI.color = Color.white;
            GUI.Label(new Rect(cx - 300f, cy + 144f, 600f, 26f), hintText, hintStyle);

            GUI.color = prev;
        }

        private void DrawNarrationOverlay()
        {
            Color prev = GUI.color;
            float a = Mathf.Clamp01(_contentAlpha);

            GUI.color = new Color(0.04f, 0.03f, 0.02f, 0.95f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            int total = narrationLines != null ? narrationLines.Length : 0;
            string currentText = (total > 0 && _narrationIndex < total) ? narrationLines[_narrationIndex] : string.Empty;

            // 중앙 내레이션 카드 테두리
            float cardW = Mathf.Min(Screen.width - 100f, 780f);
            float cardH = 220f;
            Rect cardRect = new Rect(cx - cardW * 0.5f, cy - cardH * 0.5f - 10f, cardW, cardH);

            GUI.color = new Color(0.10f, 0.07f, 0.05f, 0.72f * a);
            GUI.DrawTexture(cardRect, Texture2D.whiteTexture);

            GUI.color = new Color(1.0f, 0.84f, 0.45f, 0.55f * a);
            GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, cardRect.width, 1.5f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cardRect.x, cardRect.yMax - 1.5f, cardRect.width, 1.5f), Texture2D.whiteTexture);

            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 20,
                wordWrap = true
            };
            bodyStyle.normal.textColor = new Color(0.96f, 0.91f, 0.82f, a);

            GUIStyle progressStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13
            };
            progressStyle.normal.textColor = new Color(0.85f, 0.75f, 0.56f, 0.85f * a);

            GUI.color = Color.white;
            GUI.Label(new Rect(cardRect.x + 36f, cardRect.y + 24f, cardRect.width - 72f, cardRect.height - 72f), currentText, bodyStyle);
            GUI.Label(new Rect(cx - 120f, cardRect.yMax - 36f, 240f, 24f), $"{_narrationIndex + 1} / {Mathf.Max(1, total)}", progressStyle);

            // 하단 버튼 영역
            float btnY = cardRect.yMax + 24f;
            float btnW = 160f;
            float btnH = 38f;

            bool isLast = (_narrationIndex + 1 >= total);
            string nextLabel = isLast ? "대장간으로 들어가기" : "다음 (Space)";

            GUI.color = new Color(0.95f, 0.78f, 0.45f, a);
            if (GUI.Button(new Rect(cx - btnW * 0.5f, btnY, btnW, btnH), nextLabel))
            {
                AdvanceNarration();
            }

            if (allowSkipWithEscape)
            {
                GUI.color = new Color(0.85f, 0.80f, 0.72f, 0.85f * a);
                if (GUI.Button(new Rect(cardRect.xMax - 120f, btnY + 2f, 120f, 34f), "건너뛰기 (ESC)"))
                {
                    SkipIntroToGameplay();
                }
            }

            GUI.color = prev;
        }

        private void DrawFirstObjectiveBanner()
        {
            float fadeOut = Mathf.Clamp01(_objectiveTimer * 1.2f);
            float fadeIn = Mathf.Clamp01(1.0f - _overlayAlpha);
            float alpha = Mathf.Min(fadeOut, fadeIn);
            if (alpha <= 0.01f) return;

            float bannerW = Mathf.Min(Screen.width - 80f, 700f);
            float bannerH = 52f;
            Rect bannerRect = new Rect((Screen.width - bannerW) * 0.5f, 32f, bannerW, bannerH);

            Color prev = GUI.color;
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
            noticeStyle.normal.textColor = new Color(1.0f, 0.92f, 0.70f, alpha);

            GUI.color = Color.white;
            GUI.Label(bannerRect, firstObjectiveNotice, noticeStyle);
            GUI.color = prev;
        }
    }
}
