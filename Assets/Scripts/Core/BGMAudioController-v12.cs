using UnityEngine;

namespace WarmthViewfinder.Core
{
    /// <summary>
    /// 수직적 레이어링(Vertical Layering) 기반 3채널 동기화 BGM 컨트롤러 (v12)
    /// - 기본 상태 (3대 스팟 모두 찍기 전): 2번 노래(bgmAiming = 2.mp3) 재생
    /// - 폴라로이드 사진 확대 감상 시: 3번 노래(bgmInspecting = 3 (2).mp3)로 전환
    /// - 3대 스팟을 모두 촬영해 온기를 되찾은 뒤(엔딩 구간): 1번 노래(bgmExploring = 1.mp3)로 부드럽게 전환
    /// </summary>
    [DisallowMultipleComponent]
    public class BGMAudioController : MonoBehaviour
    {
        public static BGMAudioController Instance { get; private set; }

        public enum BGMState
        {
            Exploring,       // 1.mp3 (3대 스팟 모두 완료 후 따뜻한 엔딩/온기 BGM)
            Aiming,          // 2.mp3 (게임 시작 기본 탐색·조준 BGM)
            InspectingPhoto  // 3 (2).mp3 (벽면 폴라로이드 확대 감상 전용 BGM)
        }

        // =========================================================================
        // [튜닝 가이드] 아래 슬롯 이름은 기존 .meta 기본 연결(1.mp3, 2.mp3, 3 (2).mp3)과 동기화되어 있습니다.
        // =========================================================================

        [Header("1. 오디오 클립 (기존 기본 연결 유지)")]
        [Tooltip("1번 노래(1.mp3) — 3가지 스팟을 모두 찍고 온기가 돌아왔을 때(엔딩) 재생되는 곡입니다.")]
        [SerializeField] private AudioClip bgmExploring;

        [Tooltip("2번 노래(2.mp3) — 게임 시작부터 3가지 스팟을 다 찍기 전까지 기본으로 흐르는 곡입니다.")]
        [SerializeField] private AudioClip bgmAiming;

        [Tooltip("3번 노래(3 (2).mp3) — 벽에 붙인 폴라로이드를 크게 감상할 때만 재생되는 곡입니다.")]
        [SerializeField] private AudioClip bgmInspecting;

        [Header("2. 볼륨 튜닝 (0.0 = 무음 ~ 1.0 = 최대)")]
        [Tooltip("전체 BGM 마스터 볼륨 배율. 모든 노래 크기에 공통으로 곱해집니다.")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 1.0f;

        [Tooltip("기본 2번 노래(2.mp3) 목표 볼륨.")]
        [Range(0f, 1f)]
        [SerializeField] private float defaultTrack2Volume = 1.0f;

        [Tooltip("3스팟 완료 후 1번 노래(1.mp3) 목표 볼륨.")]
        [Range(0f, 1f)]
        [SerializeField] private float allSpotsTrack1Volume = 1.0f;

        [Tooltip("폴라로이드 감상 시 3번 노래(3 (2).mp3) 목표 볼륨.")]
        [Range(0f, 1f)]
        [SerializeField] private float inspectingTrack3Volume = 1.0f;

        [Header("3. 곡 전환(크로스페이드) 속도 튜닝")]
        [Tooltip("곡이 바뀔 때 초당 볼륨 전환 속도. 값이 작을수록(예: 0.8) 여운 있게 천천히 바뀝니다.")]
        [Range(0.2f, 10f)]
        [SerializeField] private float fadeSpeed = 1.4f;

        [Tooltip("시작 시 3개 트랙의 재생 박자를 맞추기 위한 준비 대기 시간(초).")]
        [Range(0.05f, 1.0f)]
        [SerializeField] private float scheduledStartDelay = 0.1f;

        private AudioSource audioSourceTrack1;
        private AudioSource audioSourceTrack2;
        private AudioSource audioSourceTrack3;

        private float targetVolTrack1 = 0f;
        private float targetVolTrack2 = 1f;
        private float targetVolTrack3 = 0f;

        private bool _allSpotsCompleted = false;
        private BGMState _effectiveState = BGMState.Aiming; // 시작 기본은 2번 노래

        public bool IsAllSpotsCompleted => _allSpotsCompleted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void EnsureBGMControllerExists()
        {
            if (Instance == null && Object.FindFirstObjectByType<BGMAudioController>() == null)
            {
                GameObject bgmObj = new GameObject("_BGMAudioController");
                bgmObj.AddComponent<BGMAudioController>();
                Debug.Log("[BGMAudioController-v12] 씬 내 BGM 컨트롤러 자동 생성 완료 (기본: 2번 노래)");
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAudioSources();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnSpotLightFixed += HandleSpotLightFixed;
        }

        private void OnDisable()
        {
            GameEvents.OnSpotLightFixed -= HandleSpotLightFixed;
        }

        private void Start()
        {
            LoadAudioClipsIfMissing();
            CheckInitialAllSpotsState();
            StartSynchronizedPlayback();
        }

        private void InitializeAudioSources()
        {
            audioSourceTrack1 = gameObject.AddComponent<AudioSource>();
            audioSourceTrack2 = gameObject.AddComponent<AudioSource>();
            audioSourceTrack3 = gameObject.AddComponent<AudioSource>();

            ConfigureAudioSource(audioSourceTrack1);
            ConfigureAudioSource(audioSourceTrack2);
            ConfigureAudioSource(audioSourceTrack3);
        }

        private void ConfigureAudioSource(AudioSource source)
        {
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            source.spatialBlend = 0f;
        }

        private void LoadAudioClipsIfMissing()
        {
            if (bgmExploring == null) bgmExploring = Resources.Load<AudioClip>("Sound/1");
            if (bgmExploring == null) bgmExploring = Resources.Load<AudioClip>("1");

            if (bgmAiming == null) bgmAiming = Resources.Load<AudioClip>("Sound/2");
            if (bgmAiming == null) bgmAiming = Resources.Load<AudioClip>("2");

            if (bgmInspecting == null) bgmInspecting = Resources.Load<AudioClip>("Sound/3 (2)");
            if (bgmInspecting == null) bgmInspecting = Resources.Load<AudioClip>("Sound/3");
            if (bgmInspecting == null) bgmInspecting = Resources.Load<AudioClip>("3");

            if (bgmExploring == null) bgmExploring = CreateSilentFallbackClip("Fallback_1");
            if (bgmAiming == null) bgmAiming = CreateSilentFallbackClip("Fallback_2");
            if (bgmInspecting == null) bgmInspecting = CreateSilentFallbackClip("Fallback_3");

            if (audioSourceTrack1 != null) audioSourceTrack1.clip = bgmExploring;
            if (audioSourceTrack2 != null) audioSourceTrack2.clip = bgmAiming;
            if (audioSourceTrack3 != null) audioSourceTrack3.clip = bgmInspecting;
        }

        private AudioClip CreateSilentFallbackClip(string clipName)
        {
            int sampleRate = 44100;
            int lengthSamples = sampleRate * 2;
            float[] samples = new float[lengthSamples];
            AudioClip clip = AudioClip.Create(clipName, lengthSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void CheckInitialAllSpotsState()
        {
            PermanentLightingSystem lighting = FindFirstObjectByType<PermanentLightingSystem>();
            if (lighting != null && lighting.IsAllSpotsFixed)
            {
                _allSpotsCompleted = true;
            }
        }

        private void StartSynchronizedPlayback()
        {
            double dspTime = AudioSettings.dspTime + scheduledStartDelay;

            if (audioSourceTrack1.clip != null) audioSourceTrack1.PlayScheduled(dspTime);
            if (audioSourceTrack2.clip != null) audioSourceTrack2.PlayScheduled(dspTime);
            if (audioSourceTrack3.clip != null) audioSourceTrack3.PlayScheduled(dspTime);

            EvaluateCurrentTargetState();
        }

        private void HandleSpotLightFixed(int spotId)
        {
            PermanentLightingSystem lighting = FindFirstObjectByType<PermanentLightingSystem>();
            if (lighting != null && lighting.IsAllSpotsFixed)
            {
                NotifyAllSpotsCompleted();
            }
        }

        /// <summary>
        /// 3개 스팟을 모두 찍어 온기를 되찾았을 때 호출 → 2번 노래에서 1번 노래로 부드럽게 전환합니다.
        /// </summary>
        public void NotifyAllSpotsCompleted()
        {
            if (_allSpotsCompleted) return;
            _allSpotsCompleted = true;
            Debug.Log("[BGMAudioController-v12] 3가지 스팟 모두 촬영 완료! 1번 노래(엔딩/온기 BGM)로 부드럽게 전환합니다.");
            EvaluateCurrentTargetState();
        }

        private void Update()
        {
            bool isInspecting = ScreenCaptureArchiver.IsAnyPhotoInspecting;
            BGMState desiredState = isInspecting
                ? BGMState.InspectingPhoto
                : (_allSpotsCompleted ? BGMState.Exploring : BGMState.Aiming);

            if (desiredState != _effectiveState)
            {
                _effectiveState = desiredState;
                ApplyStateVolumes(_effectiveState);
            }

            float dt = Time.deltaTime;
            if (audioSourceTrack1 != null)
                audioSourceTrack1.volume = Mathf.MoveTowards(audioSourceTrack1.volume, targetVolTrack1 * masterVolume, fadeSpeed * dt);

            if (audioSourceTrack2 != null)
                audioSourceTrack2.volume = Mathf.MoveTowards(audioSourceTrack2.volume, targetVolTrack2 * masterVolume, fadeSpeed * dt);

            if (audioSourceTrack3 != null)
                audioSourceTrack3.volume = Mathf.MoveTowards(audioSourceTrack3.volume, targetVolTrack3 * masterVolume, fadeSpeed * dt);
        }

        private void EvaluateCurrentTargetState()
        {
            bool isInspecting = ScreenCaptureArchiver.IsAnyPhotoInspecting;
            _effectiveState = isInspecting
                ? BGMState.InspectingPhoto
                : (_allSpotsCompleted ? BGMState.Exploring : BGMState.Aiming);
            ApplyStateVolumes(_effectiveState);
        }

        private void ApplyStateVolumes(BGMState state)
        {
            switch (state)
            {
                case BGMState.Exploring: // 1번 노래 (3스팟 모두 완료 후)
                    targetVolTrack1 = allSpotsTrack1Volume;
                    targetVolTrack2 = 0f;
                    targetVolTrack3 = 0f;
                    break;

                case BGMState.Aiming: // 2번 노래 (기본)
                    targetVolTrack1 = 0f;
                    targetVolTrack2 = defaultTrack2Volume;
                    targetVolTrack3 = 0f;
                    break;

                case BGMState.InspectingPhoto: // 3번 노래 (폴라로이드 확대 감상 전용)
                    targetVolTrack1 = 0f;
                    targetVolTrack2 = 0f;
                    targetVolTrack3 = inspectingTrack3Volume;
                    break;
            }
        }

        public void SetBGMStateManual(BGMState newState)
        {
            _allSpotsCompleted = (newState == BGMState.Exploring);
            _effectiveState = newState;
            ApplyStateVolumes(newState);
        }

        public BGMState GetCurrentState()
        {
            return _effectiveState;
        }
    }
}
