using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;

namespace WarmthViewfinder.Core
{
    // =========================================================================
    // 1. 영구 웜톤 라이팅 정착 & 3스팟 완료 시 할아버지의 편지/사진 엔딩 시스템 (v11)
    //    (주의: Unity fileID 11500000 직렬화 매핑을 위해 반드시 파일 최상단 첫 번째 MonoBehaviour로 유지)
    // =========================================================================
    [DisallowMultipleComponent]
    public class PermanentLightingSystem : MonoBehaviour
    {
        public enum EndingOverlayStage
        {
            None,
            ReadingLetter,
            EndingCredits
        }

        // =========================================================================
        // [튜닝 가이드] 조준 거리, 편지 등장 위치, 할아버지가 찍은 사진 이미지, 편지/엔딩 문구를 인스펙터에서 바로 바꿀 수 있습니다.
        // =========================================================================

        [Header("1. 조준 및 셔터 튜닝")]
        [Tooltip("뷰파인더로 온기 스팟을 감지할 수 있는 최대 거리(m).")]
        [Range(5f, 50f)]
        [SerializeField] private float aimRayDistance = 25.0f;

        [Tooltip("조준 판정 여유 반경(m). 숫자가 클수록 스팟을 살짝 빗겨 봐도 인식됩니다.")]
        [Range(0.1f, 2.0f)]
        [SerializeField] private float aimSphereRadius = 0.5f;

        [Tooltip("스팟 감지 레이어 마스크.")]
        [SerializeField] private LayerMask spotLayers = ~0;

        [Tooltip("셔터 촬영 후 웜톤 불빛이 서서히 차오르는 시간(초).")]
        [Range(0.3f, 5.0f)]
        [SerializeField] private float spotFixDuration = 1.5f;

        [Header("2. 3스팟 완료 — 할아버지의 편지 & 사진 배치 튜닝")]
        [Tooltip("체크하면 3가지 스팟을 모두 찍었을 때 작업대 위에 할아버지의 편지와 사진이 등장합니다.")]
        [SerializeField] private bool enableEndingLetterEvent = true;

        [Tooltip("할아버지가 나를 찍어둔 오래된 폴라로이드 사진 이미지(Texture2D). 비워두면 따뜻한 기본 빈티지 사진이 자동 생성됩니다.")]
        [SerializeField] private Texture2D grandpaPhotoTexture;

        [Tooltip("엔딩에서 돌려볼 추억 사진 목록. 비워두면 Resources/Image 폴더의 화로, 모루, 의자 사진을 자동 로드합니다.")]
        [SerializeField] private Texture2D[] grandpaMemoryPhotos;

        [Tooltip("엔딩 사진 전환 버튼 라벨 (사진 순서와 동일).")]
        [SerializeField] private string[] grandpaMemoryLabels = new string[] { "화로", "모루", "의자" };

        [Tooltip("엔딩 사진별 하단 손글씨 캡션 (사진 순서와 동일).")]
        [SerializeField] private string[] grandpaMemoryCaptions = new string[]
        {
            "화로 — 겨울밤, 따뜻한 온기를 나누며 웃던 기억",
            "모루 — 작은 손으로 처음 망치를 쥐어보던 오후의 기억",
            "흔들의자 — 하루의 끝, 할아버지 곁에 기대어 쉬던 기억"
        };

        [Tooltip("엔딩 크레딧 화면에서 사진을 자동으로 넘길 간격(초). 0이면 수동으로만 넘깁니다.")]
        [Range(0f, 15f)]
        [SerializeField] private float endingSlideshowInterval = 0f;

        [Tooltip("작업대(Prop_Workbench) 중심 기준 편지와 사진이 놓일 위치(m). 책상 위에 안 맞으면 X/Y/Z를 조절하세요.")]
        [SerializeField] private Vector3 letterSpawnOffsetOnWorkbench = new Vector3(0.36f, 0.91f, 0.04f);

        [Tooltip("씬에 작업대가 없을 때 편지가 생성될 월드 좌표.")]
        [SerializeField] private Vector3 fallbackLetterWorldPos = new Vector3(0.36f, 0.91f, 2.64f);

        [Tooltip("편지 위를 비추는 따뜻한 황금빛 밝기(HDRP Lumen).")]
        [Range(5000f, 100000f)]
        [SerializeField] private float letterGlowLightIntensity = 35000f;

        [Tooltip("3스팟 완료 직후 화면 상단에 '작업대 위에 편지가 놓여 있습니다' 안내가 떠 있는 시간(초).")]
        [Range(2f, 20f)]
        [SerializeField] private float letterNoticeDuration = 8.0f;

        [Tooltip("책상 상판 위로 편지와 사진이 세워져 떠 있는 기본 높이(m).")]
        [Range(0.05f, 1.0f)]
        [SerializeField] private float letterFloatHeight = 0.30f;

        [Tooltip("공중에 뜬 편지와 사진이 위아래로 부드럽게 움직이는 진폭(m).")]
        [Range(0f, 0.15f)]
        [SerializeField] private float letterBobAmplitude = 0.035f;

        [Tooltip("체크하면 플레이어가 다가오는 방향으로 편지와 사진 앞면이 수평으로 부드럽게 바라봅니다. (해제 시 제자리 천천히 회전)")]
        [SerializeField] private bool letterFacePlayerSmoothly = true;

        [Tooltip("체크하면 떠 있는 편지와 사진 주변에 은은한 황금빛 반짝이 파티클이 피어오릅니다.")]
        [SerializeField] private bool enableLetterSparkleParticles = true;

        [Header("3. 할아버지의 편지 & 엔딩 문구 튜닝")]
        [Tooltip("편지지 맨 위에 표시될 제목.")]
        [SerializeField] private string letterTitle = "사랑하는 내 손주에게";

        [Tooltip("할아버지의 편지 본문 (화로·모루·흔들의자의 추억과 대장간을 아꼈던 이유).")]
        [TextArea(8, 16)]
        [SerializeField] private string letterBody =
            "이 편지를 읽고 있다면, 어느새 식어버린 할아버지의 대장간에\n" +
            "네가 다시 따뜻한 빛을 채워주었다는 뜻이겠구나.\n\n" +
            "겨울밤이면 빨갛게 달아오른 화로 앞에서 군고구마를 나눠 먹으며 웃던 날,\n" +
            "작은 손으로 무거운 망치를 들어 모루를 두드리며 눈을 반짝이던 오후,\n" +
            "그리고 쇠 두드리는 소리가 잦아든 저녁이면 흔들의자에 기대어\n" +
            "나란히 잠들곤 했던 그 모든 시간들...\n\n" +
            "할아버지가 낡은 이 대장간을 끝내 놓지 못하고 아꼈던 건,\n" +
            "쇠를 다루던 일 때문이 아니라 이곳 구석구석에\n" +
            "너와 함께한 가장 빛나던 기억들이 남아 있었기 때문이란다.\n\n" +
            "옆에 둔 사진은 그 시절, 뷰파인더 너머로 웃고 있던 너를\n" +
            "할아버지가 몰래 담아둔 가장 아끼는 한 장이야.\n" +
            "언제든 마음이 추워질 때면, 이 온기를 꺼내 보렴.";

        [Tooltip("할아버지가 찍은 사진 아래에 적힌 손글씨 캡션.")]
        [SerializeField] private string grandpaPhotoCaption = "대장간에서 웃던 너 — 할아버지가";

        [Tooltip("엔딩 화면 메인 제목.")]
        [SerializeField] private string endingTitle = "할아버지의 대장간과 온기의 뷰파인더";

        [Tooltip("엔딩 화면 부제목.")]
        [SerializeField] private string endingSubtitle = "차가웠던 대장간에 다시 피어난 온기는, 우리가 함께 나눈 기억이었습니다.";

        [Tooltip("엔딩 화면 마지막 인사 문구.")]
        [SerializeField] private string endingFooter = "Fin. 따뜻한 시선으로 기억을 담아주셔서 감사합니다.";

        [Header("4. 엔딩 게임 해설 — 스토리 설명 & 기획 의도")]
        [Tooltip("엔딩 해설 카드 맨 위 헤더 제목.")]
        [SerializeField] private string commentaryHeaderTitle = "— 스토리 & 기획 의도 —";

        [Tooltip("스토리 설명 소제목.")]
        [SerializeField] private string storySectionHeading = "1. 스토리 — 할아버지의 대장간에 남은 온기";

        [Tooltip("엔딩 해설 상단에 표시되는 스토리 설명 본문.")]
        [TextArea(4, 10)]
        [SerializeField] private string storyDescriptionBody =
            "오래 비워두었던 할아버지의 대장간을 다시 찾은 주인공은, 불이 꺼져 차갑고 칙칙해 보이는 공방 작업대 위에서 할아버지가 남긴 오래된 카메라를 발견합니다.\n\n" +
            "화로, 모루, 흔들의자에서 희미하게 피어오르는 빛무리를 따라 뷰파인더로 초점을 맞추고 셔터를 누르자, 그곳에 머물러 있던 어릴 적 할아버지와의 추억이 따뜻한 빛으로 되살아납니다.\n\n" +
            "대장간에 모든 온기가 돌아온 순간, 작업대 위에 놓인 할아버지의 편지와 오래된 사진을 마주하며, 할아버지가 끝내 이 낡은 대장간을 아꼈던 진짜 이유가 바로 함께 나누었던 기억이었음을 깨닫게 됩니다.";

        [Tooltip("기획 의도 소제목.")]
        [SerializeField] private string designIntentHeading = "2. 기획 의도 — 평범한 일상 속, '시선의 확장'";

        [Tooltip("엔딩 해설 하단에 표시되는 기획 의도 본문.")]
        [TextArea(6, 14)]
        [SerializeField] private string designIntentBody =
            "우리는 일상 속에서 그냥 지나칠 수 있는 수많은 순간과 장면들 속에 살고 있습니다.\n" +
            "하지만 잠시 멈춰 서서 카메라로 바라보고 담아내는 순간, 아무렇지 않아 보이던 평범한 풍경도 특별하고 아름답게 변할 수 있습니다.\n" +
            "이 게임은 카메라를 통해 세상을 다르게 바라보는 '시선의 확장'을 직접 경험해 보길 바라는 마음으로 만들었습니다.\n\n" +
            "처음 마주한 대장간은 오래 비어 있어 칙칙하고 차갑게만 보입니다.\n" +
            "그러나 카메라 뷰파인더로 화로, 모루, 흔들의자를 비추는 순간 숨어 있던 따뜻한 빛이 피어오르고, 직접 초점을 맞춰 셔터를 누르면 그 빛은 카메라를 내려놓은 뒤에도 공간에 그대로 남습니다.\n" +
            "한 번 애정 어린 시선으로 바라본 일상은, 그 뒤로도 계속 따뜻하고 특별하게 보인다는 의미를 담았습니다.\n\n" +
            "촬영한 폴라로이드를 기억의 벽에 걸고 만년필로 흔적을 남기듯, 오늘 지나칠 뻔한 당신의 일상 속 작은 장면들도 특별하게 머물러 있기를 바랍니다.";

        // 컴포넌트 참조
        private Camera _mainCamera;
        private CameraViewfinder _viewfinder;
        private PlayerController _playerController;

        // 런타임 상태
        public WarmthSpotTarget CurrentAimedSpot { get; private set; }
        public int FixedSpotCount { get; private set; } = 0;
        public int TotalSpotCount => _allSpots.Count;
        public bool IsAllSpotsFixed => (_allSpots.Count > 0 && FixedSpotCount >= _allSpots.Count);
        public bool IsEndingLetterSpawned => _endingArtifactSpawned;
        public static bool IsEndingOverlayActive { get; private set; } = false;
        private static int _lastEndingClosedFrame = -1;

        public static bool WasEndingClosedThisFrame()
        {
            return Time.frameCount == _lastEndingClosedFrame;
        }

        private readonly List<WarmthSpotTarget> _allSpots = new List<WarmthSpotTarget>();
        public IReadOnlyList<WarmthSpotTarget> AllSpots => _allSpots;

        // 셔터 시각 연출 & 엔딩 UI 상태
        private float _shutterFlashAlpha = 0f;
        private bool _endingArtifactSpawned = false;
        private GameObject _endingArtifactObj;
        private Texture2D _resolvedGrandpaPhoto;
        private readonly List<Texture2D> _resolvedMemoryPhotos = new List<Texture2D>();
        private Material _endingPhotoFaceMat;
        private int _endingPhotoIndex = 0;
        private float _endingSlideTimer = 0f;
        private float _letterNoticeTimer = 0f;
        private EndingOverlayStage _endingStage = EndingOverlayStage.None;
        private int _endingOpenedFrame = -1;
        private float _endingFadeAlpha = 0f;
        private int _pendingCursorRelockFrames = 0;
        private Vector2 _endingScrollPos = Vector2.zero;

        private void Awake()
        {
            _mainCamera = Camera.main;
            if (_mainCamera != null)
            {
                _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
                // 이전 버전에서 Main Camera에 실수로 붙었던 BoxCollider가 있으면 자동 정리
                BoxCollider strayCamBox = _mainCamera.GetComponent<BoxCollider>();
                if (strayCamBox != null)
                {
                    Destroy(strayCamBox);
                }
            }
            _playerController = FindFirstObjectByType<PlayerController>();

            IsEndingOverlayActive = false;
            RefreshSpots();
        }

        public void RefreshSpots()
        {
            _allSpots.Clear();
            _allSpots.AddRange(FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None));
            UpdateFixedCount();
        }

        private void OnEnable()
        {
            GameEvents.OnSpotLightFixed += HandleSpotLightFixed;
        }

        private void OnDisable()
        {
            GameEvents.OnSpotLightFixed -= HandleSpotLightFixed;
            IsEndingOverlayActive = false;
        }

        private void HandleSpotLightFixed(int spotId)
        {
            UpdateFixedCount();

            if (IsAllSpotsFixed && !_endingArtifactSpawned && enableEndingLetterEvent)
            {
                TriggerAllSpotsCompletedEvent();
            }
        }

        private void UpdateFixedCount()
        {
            int count = 0;
            for (int i = 0; i < _allSpots.Count; i++)
            {
                if (_allSpots[i] != null && _allSpots[i].IsLightFixed)
                {
                    count++;
                }
            }
            FixedSpotCount = count;
        }

        private void Update()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera != null) _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
            }

            if (_letterNoticeTimer > 0f)
            {
                _letterNoticeTimer = Mathf.Max(0f, _letterNoticeTimer - Time.deltaTime);
            }

            if (GameEvents.IsIntroBlockingOrJustEnded()) return;

            if (_endingStage != EndingOverlayStage.None)
            {
                HandleEndingOverlayInput();
                if (_endingStage == EndingOverlayStage.EndingCredits)
                {
                    _endingFadeAlpha = Mathf.MoveTowards(_endingFadeAlpha, 1f, Time.deltaTime * 0.9f);
                    if (endingSlideshowInterval > 0.01f && _resolvedMemoryPhotos.Count > 1)
                    {
                        _endingSlideTimer += Time.deltaTime;
                        if (_endingSlideTimer >= endingSlideshowInterval)
                        {
                            StepEndingPhoto(1);
                        }
                    }
                }
                return;
            }

            CheckAimingSpot();
            HandleShutterInput();
            UpdateShutterFlash();
        }

        // =========================================================================
        // 3가지 스팟 모두 정착 완료 → 1번 노래 전환 + 작업대에 편지·사진 생성
        // =========================================================================
        private void TriggerAllSpotsCompletedEvent()
        {
            _endingArtifactSpawned = true;
            _letterNoticeTimer = letterNoticeDuration;

            // 1. 2번 노래 → 1번 노래(따뜻한 엔딩/온기 BGM) 전환
            if (BGMAudioController.Instance != null)
            {
                BGMAudioController.Instance.NotifyAllSpotsCompleted();
            }

            // 2. 작업대 위에 '할아버지의 편지와 오래된 사진' 3D 오브젝트 생성
            SpawnGrandpaLetterAndPhoto();
            Debug.Log("[PermanentLightingSystem] 3가지 스팟 온기 정착 완료! 1번 노래 전환 및 작업대 위 할아버지의 편지·사진 등장");
        }

        private void SpawnGrandpaLetterAndPhoto()
        {
            if (_endingArtifactObj != null) return;

            EnsureGrandpaPhotoTexture();

            Vector3 spawnPos = fallbackLetterWorldPos;
            Quaternion spawnRot = Quaternion.Euler(0f, 180f, 0f);

            CameraDeskStand desk = FindFirstObjectByType<CameraDeskStand>(FindObjectsInactive.Include);
            if (desk != null)
            {
                spawnPos = desk.transform.TransformPoint(letterSpawnOffsetOnWorkbench);
                spawnRot = desk.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
            }

            _endingArtifactObj = new GameObject("Grandpa_LetterAndPhoto");
            _endingArtifactObj.transform.position = spawnPos;
            _endingArtifactObj.transform.rotation = spawnRot;

            BoxCollider col = _endingArtifactObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, letterFloatHeight, 0f);
            col.size = new Vector3(0.76f, 0.48f, 0.48f);

            // 책상 상판 위로 떠 있는 부유 비주얼 루트 (로컬 -Z 방향이 앞면)
            GameObject visualRoot = new GameObject("LetterPhoto_Visual");
            visualRoot.transform.SetParent(_endingArtifactObj.transform, false);
            visualRoot.transform.localPosition = new Vector3(0f, letterFloatHeight, 0f);

            Material matPaper = MaterialShaderHelper.CreateSafeMaterial("Mat_Grandpa_LetterPaper", new Color(0.96f, 0.90f, 0.77f), 0.15f, 0f);
            Material matFlapLine = MaterialShaderHelper.CreateSafeMaterial("Mat_Grandpa_LetterFlap", new Color(0.76f, 0.64f, 0.46f), 0.12f, 0f);
            Material matSeal = MaterialShaderHelper.CreateSafeMaterial("Mat_Grandpa_WaxSeal", new Color(0.76f, 0.14f, 0.12f), 0.48f, 0.05f);
            Material matPolaroidMount = MaterialShaderHelper.CreateSafeMaterial("Mat_Grandpa_PolaroidMount", new Color(0.98f, 0.97f, 0.94f), 0.18f, 0f);
            Material matPhotoFace = MaterialShaderHelper.CreateSafePhotoMaterial("Mat_Grandpa_PhotoFace", _resolvedGrandpaPhoto);
            _endingPhotoFaceMat = matPhotoFace;

            // 1) 세워진 빈티지 편지 봉투 + V자 덮개 라인 + 붉은 밀랍 인장 (왼쪽 배치)
            GameObject letterGroup = new GameObject("Grandpa_Letter_Prop");
            letterGroup.transform.SetParent(visualRoot.transform, false);
            letterGroup.transform.localPosition = new Vector3(-0.17f, 0.01f, 0f);
            letterGroup.transform.localRotation = Quaternion.Euler(0f, 8f, 6f);

            CreateDetailPart(letterGroup.transform, "Letter_Envelope", Vector3.zero, Vector3.zero, new Vector3(0.28f, 0.19f, 0.016f), PrimitiveType.Cube, matPaper);
            CreateDetailPart(letterGroup.transform, "Letter_FlapLine_L", new Vector3(-0.068f, 0.044f, -0.009f), new Vector3(0f, 0f, -32f), new Vector3(0.16f, 0.005f, 0.003f), PrimitiveType.Cube, matFlapLine);
            CreateDetailPart(letterGroup.transform, "Letter_FlapLine_R", new Vector3(0.068f, 0.044f, -0.009f), new Vector3(0f, 0f, 32f), new Vector3(0.16f, 0.005f, 0.003f), PrimitiveType.Cube, matFlapLine);
            CreateDetailPart(letterGroup.transform, "Letter_WaxSeal", new Vector3(0f, -0.002f, -0.011f), new Vector3(90f, 0f, 0f), new Vector3(0.044f, 0.006f, 0.044f), PrimitiveType.Cylinder, matSeal);

            // 2) 세워진 할아버지의 추억 폴라로이드 사진 (3:2 가로 비율, 오른쪽 배치)
            GameObject photoGroup = new GameObject("Grandpa_Polaroid_Prop");
            photoGroup.transform.SetParent(visualRoot.transform, false);
            photoGroup.transform.localPosition = new Vector3(0.17f, -0.01f, 0.01f);
            photoGroup.transform.localRotation = Quaternion.Euler(0f, -10f, -5f);

            CreateDetailPart(photoGroup.transform, "Polaroid_Frame", Vector3.zero, Vector3.zero, new Vector3(0.26f, 0.22f, 0.012f), PrimitiveType.Cube, matPolaroidMount);
            CreateDetailPart(photoGroup.transform, "Polaroid_Image", new Vector3(0f, 0.018f, -0.007f), Vector3.zero, new Vector3(0.225f, 0.150f, 1f), PrimitiveType.Quad, matPhotoFace);

            // 3) 시선을 이끄는 따뜻한 황금빛 포인트 라이트
            GameObject lightObj = new GameObject("Letter_WarmthBeacon");
            lightObj.transform.SetParent(_endingArtifactObj.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, letterFloatHeight + 0.10f, 0f);

            Light beaconLight = lightObj.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = new Color(1.0f, 0.82f, 0.45f);
            beaconLight.range = 4.2f;
            beaconLight.intensity = letterGlowLightIntensity;

            // 4) 멀리서도 한눈에 알아볼 수 있는 은은한 황금빛 반짝이 파티클
            if (enableLetterSparkleParticles)
            {
                CreateLetterSparkleParticles(_endingArtifactObj.transform, new Vector3(0f, letterFloatHeight, 0f));
            }

            GrandpaEndingInteractable interactable = _endingArtifactObj.AddComponent<GrandpaEndingInteractable>();
            interactable.Initialize(
                this,
                beaconLight,
                letterGlowLightIntensity,
                visualRoot.transform,
                letterBobAmplitude,
                letterFacePlayerSmoothly);
        }

        private static void CreateLetterSparkleParticles(Transform parent, Vector3 localPos)
        {
            GameObject psObj = new GameObject("Letter_SparkleParticles");
            psObj.transform.SetParent(parent, false);
            psObj.transform.localPosition = localPos;

            ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.022f, 0.052f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.94f, 0.68f, 0.95f),
                new Color(1.0f, 0.78f, 0.36f, 0.85f));
            main.gravityModifier = -0.04f;
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 14f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.28f;

            ParticleSystem.ColorOverLifetimeModule colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1.0f, 0.95f, 0.72f), 0f),
                    new GradientColorKey(new Color(1.0f, 0.82f, 0.42f), 0.6f),
                    new GradientColorKey(new Color(1.0f, 0.72f, 0.30f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.95f, 0.22f),
                    new GradientAlphaKey(0.75f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.2f),
                new Keyframe(0.3f, 1.0f),
                new Keyframe(1f, 0.1f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystemRenderer renderer = psObj.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialShaderHelper.CreateSafeParticleMaterial(
                    "Mat_Grandpa_LetterSparkle",
                    new Color(1.0f, 0.86f, 0.48f, 0.95f));
            }

            ps.Play();
        }

        private static void CreateDetailPart(Transform parent, string name, Vector3 pos, Vector3 euler, Vector3 scale, PrimitiveType type, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localEulerAngles = euler;
            obj.transform.localScale = scale;

            Collider c = obj.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = obj.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }

        private void EnsureGrandpaPhotoTexture()
        {
            if (_resolvedMemoryPhotos.Count == 0)
            {
                if (grandpaMemoryPhotos != null)
                {
                    for (int i = 0; i < grandpaMemoryPhotos.Length; i++)
                    {
                        if (grandpaMemoryPhotos[i] != null)
                        {
                            _resolvedMemoryPhotos.Add(grandpaMemoryPhotos[i]);
                        }
                    }
                }

                if (_resolvedMemoryPhotos.Count == 0)
                {
                    string[] defaultResourcePaths = { "Image/화로", "Image/모루", "Image/의자" };
                    for (int i = 0; i < defaultResourcePaths.Length; i++)
                    {
                        Texture2D loaded = Resources.Load<Texture2D>(defaultResourcePaths[i]);
                        if (loaded != null)
                        {
                            _resolvedMemoryPhotos.Add(loaded);
                        }
                    }
                }

                if (_resolvedMemoryPhotos.Count == 0 && grandpaPhotoTexture != null)
                {
                    _resolvedMemoryPhotos.Add(grandpaPhotoTexture);
                }

                if (_resolvedMemoryPhotos.Count == 0)
                {
                    _resolvedMemoryPhotos.Add(CreateFallbackMemoryTexture());
                }
            }

            _endingPhotoIndex = Mathf.Clamp(_endingPhotoIndex, 0, _resolvedMemoryPhotos.Count - 1);
            _resolvedGrandpaPhoto = _resolvedMemoryPhotos[_endingPhotoIndex];
            Sync3DPolaroidTexture();
        }

        private void SelectEndingPhoto(int index)
        {
            if (_resolvedMemoryPhotos.Count == 0) EnsureGrandpaPhotoTexture();
            if (_resolvedMemoryPhotos.Count == 0) return;

            int count = _resolvedMemoryPhotos.Count;
            _endingPhotoIndex = ((index % count) + count) % count;
            _resolvedGrandpaPhoto = _resolvedMemoryPhotos[_endingPhotoIndex];
            _endingSlideTimer = 0f;
            Sync3DPolaroidTexture();
        }

        private void StepEndingPhoto(int delta)
        {
            SelectEndingPhoto(_endingPhotoIndex + delta);
        }

        private void Sync3DPolaroidTexture()
        {
            if (_endingPhotoFaceMat == null || _resolvedGrandpaPhoto == null) return;
            if (_endingPhotoFaceMat.HasProperty("_UnlitColorMap")) _endingPhotoFaceMat.SetTexture("_UnlitColorMap", _resolvedGrandpaPhoto);
            if (_endingPhotoFaceMat.HasProperty("_BaseColorMap")) _endingPhotoFaceMat.SetTexture("_BaseColorMap", _resolvedGrandpaPhoto);
            if (_endingPhotoFaceMat.HasProperty("_MainTex")) _endingPhotoFaceMat.SetTexture("_MainTex", _resolvedGrandpaPhoto);
            try { _endingPhotoFaceMat.mainTexture = _resolvedGrandpaPhoto; } catch {}
        }

        private string GetCurrentMemoryCaption()
        {
            if (grandpaMemoryCaptions != null && _endingPhotoIndex >= 0 && _endingPhotoIndex < grandpaMemoryCaptions.Length)
            {
                string cap = grandpaMemoryCaptions[_endingPhotoIndex];
                if (!string.IsNullOrEmpty(cap)) return cap;
            }
            return grandpaPhotoCaption;
        }

        private string GetMemoryLabel(int index)
        {
            if (grandpaMemoryLabels != null && index >= 0 && index < grandpaMemoryLabels.Length && !string.IsNullOrEmpty(grandpaMemoryLabels[index]))
            {
                return grandpaMemoryLabels[index];
            }
            return (index + 1).ToString();
        }

        private Texture2D CreateFallbackMemoryTexture()
        {
            // 사용자가 사진을 넣기 전에도 감성적으로 보이도록 따뜻한 노을빛 대장간 추억 폴라로이드 텍스처 생성
            const int w = 256;
            const int h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    float dx = nx - 0.5f;
                    float dy = ny - 0.56f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // 따뜻한 황금빛 배경 + 비네팅
                    Color bg = Color.Lerp(new Color(0.26f, 0.14f, 0.09f), new Color(0.98f, 0.72f, 0.36f), Mathf.Clamp01(1f - dist * 1.45f));

                    // 작은 실루엣(어린 시절 손주 + 할아버지 곁)
                    bool childHead = Mathf.Sqrt((nx - 0.50f) * (nx - 0.50f) + (ny - 0.53f) * (ny - 0.53f)) < 0.075f;
                    bool childBody = Mathf.Abs(nx - 0.50f) < 0.10f * (1f - (ny - 0.2f) * 0.6f) && ny >= 0.16f && ny <= 0.46f;
                    bool warmSunGlow = dist < 0.24f;

                    if (warmSunGlow)
                    {
                        bg = Color.Lerp(bg, new Color(1.0f, 0.90f, 0.62f), (1f - dist / 0.24f) * 0.55f);
                    }
                    if (childHead || childBody)
                    {
                        bg = Color.Lerp(bg, new Color(0.18f, 0.10f, 0.07f), 0.85f);
                    }

                    // 빈티지 필름 비네팅
                    float edge = Mathf.Sqrt((nx - 0.5f) * (nx - 0.5f) + (ny - 0.5f) * (ny - 0.5f));
                    bg *= Mathf.Clamp01(1.12f - edge * 0.65f);
                    bg.a = 1f;

                    pixels[y * w + x] = bg;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        public void OpenEndingLetterOverlay()
        {
            EnsureGrandpaPhotoTexture();
            _endingStage = EndingOverlayStage.ReadingLetter;
            _endingOpenedFrame = Time.frameCount;
            _endingFadeAlpha = 0f;
            _endingSlideTimer = 0f;
            _pendingCursorRelockFrames = 0;
            IsEndingOverlayActive = true;

            if (_viewfinder != null && _viewfinder.IsAiming)
            {
                GameEvents.RaisePlayerStateChanged(PlayerStateType.Exploring);
            }

            if (_playerController == null) _playerController = FindFirstObjectByType<PlayerController>();
            if (_playerController != null)
            {
                _playerController.enabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseEndingOverlay()
        {
            _endingStage = EndingOverlayStage.None;
            IsEndingOverlayActive = false;
            _lastEndingClosedFrame = Time.frameCount;
            _pendingCursorRelockFrames = 2;

            if (_playerController != null)
            {
                _playerController.enabled = true;
                _playerController.LockCursor(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void LateUpdate()
        {
            if (_pendingCursorRelockFrames > 0)
            {
                _pendingCursorRelockFrames--;
                if (!IsEndingOverlayActive && !GameEvents.IsIntroBlockingInput && !ScreenCaptureArchiver.IsAnyPhotoInspecting)
                {
                    if (_playerController != null) _playerController.LockCursor(true);
                    else
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                }
            }
        }

        private void HandleEndingOverlayInput()
        {
            if (Time.frameCount == _endingOpenedFrame) return;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (_endingStage == EndingOverlayStage.ReadingLetter)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                {
                    StepEndingPhoto(-1);
                }
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                {
                    StepEndingPhoto(1);
                }
                else if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    _endingStage = EndingOverlayStage.EndingCredits;
                    _endingFadeAlpha = 0f;
                    _endingSlideTimer = 0f;
                    _endingScrollPos = Vector2.zero;
                }
                else if (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                {
                    CloseEndingOverlay();
                }
            }
            else if (_endingStage == EndingOverlayStage.EndingCredits)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                {
                    StepEndingPhoto(-1);
                }
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                {
                    StepEndingPhoto(1);
                }
                else if (kb.escapeKey.wasPressedThisFrame)
                {
                    CloseEndingOverlay();
                }
            }
        }

        // =========================================================================
        // 중앙 조준 스팟 감지 및 좌클릭(LMB) 셔터 입력 처리
        // =========================================================================
        private void CheckAimingSpot()
        {
            CurrentAimedSpot = null;
            if (_mainCamera == null) return;

            bool isAiming = (_viewfinder != null && _viewfinder.IsAiming && _viewfinder.HasCamera);
            if (!isAiming) return;

            Ray ray = new Ray(_mainCamera.transform.position, _mainCamera.transform.forward);

            if (Physics.SphereCast(ray, aimSphereRadius, out RaycastHit hit, aimRayDistance, spotLayers))
            {
                CurrentAimedSpot = hit.collider.GetComponentInParent<WarmthSpotTarget>();
            }
            else if (Physics.Raycast(ray, out RaycastHit lineHit, aimRayDistance, spotLayers))
            {
                CurrentAimedSpot = lineHit.collider.GetComponentInParent<WarmthSpotTarget>();
            }
        }

        private void HandleShutterInput()
        {
            bool isAiming = (_viewfinder != null && _viewfinder.IsAiming && _viewfinder.HasCamera);
            if (!isAiming) return;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                TriggerShutter();
            }
        }

        private void TriggerShutter()
        {
            _shutterFlashAlpha = 0.85f;

            GameEvents.RaiseShutterPressed();
            Debug.Log("[PermanentLightingSystem] 찰칵! 셔터 입력 감지");

            if (CurrentAimedSpot != null)
            {
                if (!CurrentAimedSpot.IsLightFixed)
                {
                    Debug.Log($"[PermanentLightingSystem] {CurrentAimedSpot.SpotName} 영구 웜톤 라이팅 정착 시작 ({spotFixDuration}초 점등)...");
                    CurrentAimedSpot.FixLightPermanently(spotFixDuration);
                }
                else
                {
                    Debug.Log($"[PermanentLightingSystem] {CurrentAimedSpot.SpotName}은(는) 이미 영구 정착된 스팟입니다.");
                }
            }
            else
            {
                Debug.Log("[PermanentLightingSystem] 조준된 스팟이 없는 일반 촬영입니다.");
            }
        }

        private void UpdateShutterFlash()
        {
            if (_shutterFlashAlpha > 0f)
            {
                _shutterFlashAlpha = Mathf.MoveTowards(_shutterFlashAlpha, 0f, Time.deltaTime * 3.5f);
            }
        }

        // =========================================================================
        // 셔터 플래시, 조준 안내, 편지 발견 알림 및 할아버지 편지·엔딩 화면 UI
        // =========================================================================
        private void OnGUI()
        {
            if (GameEvents.IsIntroBlockingInput || ScreenCaptureArchiver.IsCapturingFrame) return;

            // 1. 엔딩 오버레이(할아버지의 편지 & 사진 / 엔딩 크레딧)
            if (_endingStage == EndingOverlayStage.ReadingLetter)
            {
                DrawGrandpaLetterModal();
                return;
            }
            if (_endingStage == EndingOverlayStage.EndingCredits)
            {
                DrawEndingCreditsOverlay();
                return;
            }

            // 2. 셔터 플래시 오버레이
            if (_shutterFlashAlpha > 0.01f)
            {
                Color prevCol = GUI.color;
                GUI.color = new Color(1f, 0.98f, 0.92f, _shutterFlashAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevCol;
            }

            // 3. 3스팟 완료 시 '작업대 위 편지 발견' 알림 배너
            if (_letterNoticeTimer > 0f)
            {
                float alpha = Mathf.Clamp01(_letterNoticeTimer * 1.2f);
                float bannerW = Mathf.Min(Screen.width - 80f, 680f);
                float bannerH = 56f;
                Rect bannerRect = new Rect((Screen.width - bannerW) * 0.5f, 36f, bannerW, bannerH);

                Color prev = GUI.color;
                GUI.color = new Color(0.12f, 0.08f, 0.05f, 0.88f * alpha);
                GUI.DrawTexture(bannerRect, Texture2D.whiteTexture);

                GUI.color = new Color(1.0f, 0.84f, 0.42f, 0.9f * alpha);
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
                GUI.Label(bannerRect, "대장간에 모든 온기가 돌아왔습니다... 작업대 위에 할아버지의 편지와 오래된 사진이 놓여 있습니다.", noticeStyle);
                GUI.color = prev;
            }

            // 4. 조준 중일 때 하단 셔터 안내 문구
            bool isAiming = (_viewfinder != null && _viewfinder.IsAiming && _viewfinder.HasCamera);
            if (isAiming && CurrentAimedSpot != null)
            {
                float promptWidth = 420f;
                float promptHeight = 40f;
                Rect promptRect = new Rect((Screen.width - promptWidth) * 0.5f, Screen.height * 0.74f, promptWidth, promptHeight);

                Color prev = GUI.color;
                GUI.color = new Color(0.1f, 0.08f, 0.05f, 0.88f);
                GUI.Box(promptRect, GUIContent.none);

                GUIStyle style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };

                if (CurrentAimedSpot.IsLightFixed)
                {
                    style.normal.textColor = new Color(0.5f, 1.0f, 0.5f);
                    GUI.color = Color.white;
                    GUI.Label(promptRect, $"[영구 정착됨] {CurrentAimedSpot.SpotName} 온기 깃듦", style);
                }
                else
                {
                    style.normal.textColor = new Color(1.0f, 0.82f, 0.4f);
                    GUI.color = Color.white;
                    GUI.Label(promptRect, $"[좌클릭 셔터] {CurrentAimedSpot.SpotName} 온기 빛 영구 정착하기", style);
                }

                GUI.color = prev;
            }
        }

        private void DrawGrandpaLetterModal()
        {
            Color prevColor = GUI.color;

            // 따뜻한 어두운 세피아 배경
            GUI.color = new Color(0.05f, 0.04f, 0.03f, 0.88f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            float totalW = Mathf.Min(Screen.width - 60f, 1040f);
            float totalH = Mathf.Min(Screen.height - 130f, 550f);
            float leftX = (Screen.width - totalW) * 0.5f;
            float topY = (Screen.height - totalH) * 0.5f - 18f;

            // 왼쪽: 할아버지의 양피지 편지
            float letterW = totalW * 0.49f;
            Rect letterRect = new Rect(leftX, topY, letterW, totalH);
            GUI.color = new Color(0.95f, 0.90f, 0.78f, 0.99f);
            GUI.DrawTexture(letterRect, Texture2D.whiteTexture);

            // 편지 테두리
            GUI.color = new Color(0.62f, 0.48f, 0.30f, 0.85f);
            GUI.DrawTexture(new Rect(letterRect.x + 10f, letterRect.y + 10f, letterRect.width - 20f, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(letterRect.x + 10f, letterRect.yMax - 12f, letterRect.width - 20f, 2f), Texture2D.whiteTexture);

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 21,
                fontStyle = FontStyle.Bold
            };
            titleStyle.normal.textColor = new Color(0.24f, 0.14f, 0.08f);

            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 14,
                wordWrap = true,
                richText = true
            };
            bodyStyle.normal.textColor = new Color(0.20f, 0.14f, 0.10f);

            GUI.color = Color.white;
            GUI.Label(new Rect(letterRect.x + 28f, letterRect.y + 24f, letterRect.width - 56f, 36f), letterTitle, titleStyle);
            GUI.Label(new Rect(letterRect.x + 28f, letterRect.y + 70f, letterRect.width - 56f, letterRect.height - 96f), letterBody, bodyStyle);

            // 오른쪽: 할아버지가 찍어둔 3장 추억 폴라로이드 캐러셀 (화로 · 모루 · 의자)
            float gap = 20f;
            float polaroidW = totalW - letterW - gap;
            float polaroidH = Mathf.Min(totalH, Mathf.Max(390f, polaroidW * 0.90f));
            float polaroidY = topY + (totalH - polaroidH) * 0.5f;
            Rect polaroidRect = new Rect(letterRect.xMax + gap, polaroidY, polaroidW, polaroidH);

            DrawMemoryPolaroidCarousel(polaroidRect, 1f);

            // 하단 버튼 바
            float btnW = 210f;
            float btnH = 42f;
            float btnY = topY + totalH + 18f;
            float centerX = Screen.width * 0.5f;

            GUI.color = new Color(1.0f, 0.86f, 0.48f);
            if (GUI.Button(new Rect(centerX - btnW - 10f, btnY, btnW, btnH), "엔딩 & 해설 보기 (Space / Enter)"))
            {
                _endingStage = EndingOverlayStage.EndingCredits;
                _endingFadeAlpha = 0f;
                _endingSlideTimer = 0f;
                _endingScrollPos = Vector2.zero;
            }

            GUI.color = Color.white;
            if (GUI.Button(new Rect(centerX + 10f, btnY, btnW, btnH), "닫고 대장간 둘러보기 (ESC)"))
            {
                CloseEndingOverlay();
            }

            GUI.color = prevColor;
        }

        private void DrawEndingCreditsOverlay()
        {
            Color prevColor = GUI.color;
            float a = Mathf.Clamp01(_endingFadeAlpha);

            GUI.color = new Color(0.06f, 0.04f, 0.03f, 0.94f * a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

            GUIStyle mainTitleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 28,
                fontStyle = FontStyle.Bold
            };
            mainTitleStyle.normal.textColor = new Color(1.0f, 0.88f, 0.58f, a);

            GUIStyle subStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                wordWrap = true
            };
            subStyle.normal.textColor = new Color(0.95f, 0.90f, 0.82f, a);

            float cx = Screen.width * 0.5f;
            float contentW = Mathf.Min(Screen.width - 60f, 1080f);
            float contentH = Mathf.Min(Screen.height - 76f, 650f);
            float startX = cx - contentW * 0.5f;
            float startY = (Screen.height - contentH) * 0.5f;

            GUI.color = Color.white;
            GUI.Label(new Rect(cx - 480f, startY, 960f, 40f), endingTitle, mainTitleStyle);
            GUI.Label(new Rect(cx - 480f, startY + 42f, 960f, 30f), endingSubtitle, subStyle);

            // 중단 2열 레이아웃: 왼쪽(스토리 설명 + 기획 의도 스크롤 카드) / 오른쪽(추억 사진 3장 캐러셀)
            float middleTop = startY + 84f;
            float middleH = contentH - 144f;
            float leftColW = contentW * 0.51f;
            float gap = 20f;
            float rightColW = contentW - leftColW - gap;

            Rect commentaryCardRect = new Rect(startX, middleTop, leftColW, middleH);
            DrawGameCommentaryCard(commentaryCardRect, a);

            float cardH = Mathf.Min(middleH, Mathf.Max(360f, rightColW * 0.88f));
            float cardY = middleTop + (middleH - cardH) * 0.5f;
            Rect creditsPolaroidRect = new Rect(startX + leftColW + gap, cardY, rightColW, cardH);
            DrawMemoryPolaroidCarousel(creditsPolaroidRect, a);

            if (a > 0.6f)
            {
                float btnW = 210f;
                float btnH = 42f;
                float btnY = startY + contentH - btnH;

                GUI.color = new Color(1.0f, 0.92f, 0.75f, a);
                if (GUI.Button(new Rect(cx - btnW - 10f, btnY, btnW, btnH), "편지 다시 읽기"))
                {
                    _endingStage = EndingOverlayStage.ReadingLetter;
                }

                GUI.color = new Color(1f, 1f, 1f, a);
                if (GUI.Button(new Rect(cx + 10f, btnY, btnW, btnH), "대장간 계속 둘러보기 (ESC)"))
                {
                    CloseEndingOverlay();
                }
            }

            GUI.color = prevColor;
        }

        /// <summary>
        /// 엔딩 화면 좌측에 표시되는 게임 해설 카드 (상단: 스토리 설명 / 하단: 기획 의도, 마우스 휠 스크롤 지원)
        /// </summary>
        private void DrawGameCommentaryCard(Rect cardRect, float alpha)
        {
            Color prevColor = GUI.color;

            // 따뜻한 다크 세피아 카드 배경 + 상·하단 금빛 라인
            GUI.color = new Color(0.11f, 0.08f, 0.06f, 0.88f * alpha);
            GUI.DrawTexture(cardRect, Texture2D.whiteTexture);

            GUI.color = new Color(1.0f, 0.84f, 0.45f, 0.68f * alpha);
            GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, cardRect.width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cardRect.x, cardRect.yMax - 2f, cardRect.width, 2f), Texture2D.whiteTexture);

            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            headerStyle.normal.textColor = new Color(1.0f, 0.88f, 0.56f, alpha);

            GUIStyle sectionStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            sectionStyle.normal.textColor = new Color(1.0f, 0.84f, 0.46f, alpha);

            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 14,
                wordWrap = true,
                richText = true
            };
            bodyStyle.normal.textColor = new Color(0.94f, 0.90f, 0.83f, alpha);

            GUIStyle finStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = 14,
                fontStyle = FontStyle.Italic,
                wordWrap = true
            };
            finStyle.normal.textColor = new Color(1.0f, 0.82f, 0.48f, alpha);

            GUIStyle scrollHintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = 11
            };
            scrollHintStyle.normal.textColor = new Color(0.76f, 0.68f, 0.56f, 0.85f * alpha);

            // 상단 카드 타이틀
            GUI.color = Color.white;
            GUI.Label(new Rect(cardRect.x + 16f, cardRect.y + 10f, cardRect.width - 32f, 26f), commentaryHeaderTitle, headerStyle);

            GUI.color = new Color(1.0f, 0.84f, 0.45f, 0.25f * alpha);
            GUI.DrawTexture(new Rect(cardRect.x + 18f, cardRect.y + 40f, cardRect.width - 36f, 1f), Texture2D.whiteTexture);

            // 스크롤 영역 계산
            Rect scrollViewport = new Rect(cardRect.x + 16f, cardRect.y + 48f, cardRect.width - 28f, cardRect.height - 76f);
            float innerW = scrollViewport.width - 22f;

            float storyHeadingH = sectionStyle.CalcHeight(new GUIContent(storySectionHeading), innerW);
            float storyBodyH = bodyStyle.CalcHeight(new GUIContent(storyDescriptionBody), innerW);
            float intentHeadingH = sectionStyle.CalcHeight(new GUIContent(designIntentHeading), innerW);
            float intentBodyH = bodyStyle.CalcHeight(new GUIContent(designIntentBody), innerW);
            float finH = finStyle.CalcHeight(new GUIContent(endingFooter), innerW);

            float totalContentH = 4f + storyHeadingH + 8f + storyBodyH + 22f + intentHeadingH + 8f + intentBodyH + 20f + finH + 14f;
            Rect contentRect = new Rect(0f, 0f, innerW, Mathf.Max(scrollViewport.height, totalContentH));

            GUI.color = Color.white;
            _endingScrollPos = GUI.BeginScrollView(scrollViewport, _endingScrollPos, contentRect);

            float y = 4f;
            GUI.Label(new Rect(0f, y, innerW, storyHeadingH), storySectionHeading, sectionStyle);
            y += storyHeadingH + 8f;

            GUI.Label(new Rect(0f, y, innerW, storyBodyH), storyDescriptionBody, bodyStyle);
            y += storyBodyH + 12f;

            // 스토리 / 기획 의도 구분선
            GUI.color = new Color(1.0f, 0.84f, 0.45f, 0.30f * alpha);
            GUI.DrawTexture(new Rect(0f, y, innerW, 1f), Texture2D.whiteTexture);
            y += 10f;

            GUI.color = Color.white;
            GUI.Label(new Rect(0f, y, innerW, intentHeadingH), designIntentHeading, sectionStyle);
            y += intentHeadingH + 8f;

            GUI.Label(new Rect(0f, y, innerW, intentBodyH), designIntentBody, bodyStyle);
            y += intentBodyH + 20f;

            GUI.Label(new Rect(0f, y, innerW, finH), endingFooter, finStyle);

            GUI.EndScrollView();

            if (totalContentH > scrollViewport.height + 4f)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(cardRect.x + 16f, cardRect.yMax - 24f, cardRect.width - 32f, 18f), "마우스 휠로 아래 내용 스크롤 ▼", scrollHintStyle);
            }

            GUI.color = prevColor;
        }

        /// <summary>
        /// 편지 모달 및 엔딩 크레딧에서 공용으로 사용하는 추억 사진 캐러셀 폴라로이드 UI.
        /// 3:2 가로 비율 사진(화로·모루·의자)을 잘림 없이 표시하고, 버튼 및 좌우 키로 돌려볼 수 있습니다.
        /// </summary>
        private void DrawMemoryPolaroidCarousel(Rect frameRect, float alpha)
        {
            if (_resolvedMemoryPhotos.Count == 0) EnsureGrandpaPhotoTexture();

            Color prevColor = GUI.color;
            int total = _resolvedMemoryPhotos.Count;

            // 폴라로이드 화이트 종이 프레임
            GUI.color = new Color(0.98f, 0.97f, 0.94f, 0.99f * alpha);
            GUI.DrawTexture(frameRect, Texture2D.whiteTexture);

            float pad = 16f;
            float footerH = total > 1 ? 94f : 58f;
            float availW = Mathf.Max(80f, frameRect.width - pad * 2f);
            float availH = Mathf.Max(60f, frameRect.height - pad - footerH);

            // 3:2 가로 비율 프레임 계산 (원본 2496x1664 비율 보존)
            float photoW = availW;
            float photoH = photoW / 1.5f;
            if (photoH > availH)
            {
                photoH = availH;
                photoW = photoH * 1.5f;
            }

            float photoX = frameRect.x + (frameRect.width - photoW) * 0.5f;
            float photoY = frameRect.y + pad + (availH - photoH) * 0.5f;
            Rect photoRect = new Rect(photoX, photoY, photoW, photoH);

            // 어두운 사진 매트 배경
            GUI.color = new Color(0.10f, 0.08f, 0.07f, alpha);
            GUI.DrawTexture(photoRect, Texture2D.whiteTexture);

            if (_resolvedGrandpaPhoto != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(photoRect, _resolvedGrandpaPhoto, ScaleMode.ScaleToFit);
            }

            // 사진 우측 상단 순서 배지 (예: 1 / 3)
            if (total > 1)
            {
                Rect badgeRect = new Rect(photoRect.xMax - 54f, photoRect.y + 8f, 46f, 22f);
                GUI.color = new Color(0.06f, 0.04f, 0.03f, 0.72f * alpha);
                GUI.DrawTexture(badgeRect, Texture2D.whiteTexture);

                GUIStyle badgeStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    fontStyle = FontStyle.Bold
                };
                badgeStyle.normal.textColor = new Color(1.0f, 0.90f, 0.65f, alpha);
                GUI.color = Color.white;
                GUI.Label(badgeRect, $"{_endingPhotoIndex + 1} / {total}", badgeStyle);
            }

            // 캡션 텍스트
            GUIStyle capStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.BoldAndItalic,
                wordWrap = true
            };
            capStyle.normal.textColor = new Color(0.24f, 0.18f, 0.14f, alpha);

            float captionY = photoRect.yMax + 8f;
            GUI.color = Color.white;
            GUI.Label(new Rect(frameRect.x + 12f, captionY, frameRect.width - 24f, 34f), GetCurrentMemoryCaption(), capStyle);

            // 다중 사진 전환 네비게이션 바 (◀ | [화로] [모루] [의자] | ▶)
            if (total > 1 && alpha > 0.5f)
            {
                float navY = frameRect.yMax - 42f;
                float arrowW = 42f;
                float btnH = 28f;
                float innerW = frameRect.width - 24f;
                float navLeft = frameRect.x + 12f;

                GUI.color = new Color(0.92f, 0.85f, 0.72f, alpha);
                if (GUI.Button(new Rect(navLeft, navY, arrowW, btnH), "◀"))
                {
                    StepEndingPhoto(-1);
                }

                if (GUI.Button(new Rect(navLeft + innerW - arrowW, navY, arrowW, btnH), "▶"))
                {
                    StepEndingPhoto(1);
                }

                // 중앙 스팟 선택 탭 버튼들
                float tabsAreaW = innerW - arrowW * 2f - 12f;
                float tabGap = 6f;
                float tabW = Mathf.Min(82f, (tabsAreaW - tabGap * (total - 1)) / total);
                float totalTabsW = tabW * total + tabGap * (total - 1);
                float tabStartX = navLeft + arrowW + 6f + (tabsAreaW - totalTabsW) * 0.5f;

                for (int i = 0; i < total; i++)
                {
                    bool isSelected = (i == _endingPhotoIndex);
                    GUI.color = isSelected
                        ? new Color(1.0f, 0.82f, 0.40f, alpha)
                        : new Color(0.86f, 0.82f, 0.76f, alpha);

                    if (GUI.Button(new Rect(tabStartX + i * (tabW + tabGap), navY, tabW, btnH), GetMemoryLabel(i)))
                    {
                        SelectEndingPhoto(i);
                    }
                }
            }

            GUI.color = prevColor;
        }
    }

    // =========================================================================
    // 2. 작업대 위에 나타나는 '할아버지의 편지와 오래된 사진' 상호작용 오브젝트
    // =========================================================================
    [DisallowMultipleComponent]
    public class GrandpaEndingInteractable : MonoBehaviour, IInteractable
    {
        private PermanentLightingSystem _ownerSystem;
        private Light _beaconLight;
        private HDAdditionalLightData _beaconHdLight;
        private float _baseLightIntensity = 35000f;
        private Transform _floatingVisualRoot;
        private Vector3 _initialVisualLocalPos;
        private float _bobAmplitude = 0.035f;
        private bool _facePlayerSmoothly = true;

        public void Initialize(
            PermanentLightingSystem owner,
            Light beaconLight,
            float lightIntensity,
            Transform visualRoot,
            float bobAmplitude = 0.035f,
            bool facePlayerSmoothly = true)
        {
            _ownerSystem = owner;
            _beaconLight = beaconLight;
            _baseLightIntensity = lightIntensity;
            _floatingVisualRoot = visualRoot;
            _bobAmplitude = bobAmplitude;
            _facePlayerSmoothly = facePlayerSmoothly;

            if (_floatingVisualRoot != null)
            {
                _initialVisualLocalPos = _floatingVisualRoot.localPosition;
            }
            if (_beaconLight != null)
            {
                _beaconHdLight = _beaconLight.GetComponent<HDAdditionalLightData>();
            }
        }

        private void Update()
        {
            // 편지와 사진 위를 감싸는 은은한 온기 빛 맥동
            float pulse = 0.82f + 0.18f * Mathf.Sin(Time.time * 2.2f);
            if (_beaconLight != null)
            {
                float val = _baseLightIntensity * pulse;
                _beaconLight.intensity = val;
                if (_beaconHdLight != null) _beaconHdLight.intensity = val;
            }

            if (_floatingVisualRoot != null)
            {
                // 책상 위 공중에서 부드럽게 둥실둥실 부유
                Vector3 pos = _initialVisualLocalPos;
                pos.y += Mathf.Sin(Time.time * 2.0f) * _bobAmplitude;
                _floatingVisualRoot.localPosition = pos;

                float swayZ = Mathf.Sin(Time.time * 1.3f) * 2.2f;

                if (_facePlayerSmoothly)
                {
                    Camera mainCam = Camera.main;
                    if (mainCam != null)
                    {
                        Vector3 toCam = mainCam.transform.position - _floatingVisualRoot.position;
                        toCam.y = 0f;
                        if (toCam.sqrMagnitude > 0.001f)
                        {
                            // LetterPhoto_Visual의 로컬 -Z가 앞면이므로 -toCam을 forward로 정렬
                            Quaternion targetRot = Quaternion.LookRotation(-toCam.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, swayZ);
                            _floatingVisualRoot.rotation = Quaternion.Slerp(_floatingVisualRoot.rotation, targetRot, Time.deltaTime * 4.5f);
                        }
                    }
                }
                else
                {
                    _floatingVisualRoot.Rotate(0f, Time.deltaTime * 28f, 0f, Space.World);
                }
            }
        }

        public string GetInteractionPrompt()
        {
            return "[E] 할아버지의 편지와 오래된 사진 펼쳐보기";
        }

        public void Interact()
        {
            if (_ownerSystem == null)
            {
                _ownerSystem = FindAnyObjectByType<PermanentLightingSystem>();
            }
            if (_ownerSystem != null)
            {
                _ownerSystem.OpenEndingLetterOverlay();
            }
        }
    }
}
