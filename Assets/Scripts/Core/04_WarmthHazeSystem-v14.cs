using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.VFX;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace WarmthViewfinder.Core
{
    // =========================================================================
    // 1. 온기 스팟 타겟 컴포넌트
    //    - 거리 기반 자동 소멸(2.5m 접근 시 사라짐 / 2.65m 이탈 시 복원)
    //    - 카메라 뷰파인더 조준(Aiming) 시 아지랑이 숨김 & 웜톤 라이트 제어
    //    - 셔터 촬영 시 1.5초간 웜톤 라이트 영구 정착
    // =========================================================================
    [DisallowMultipleComponent]
    public class WarmthSpotTarget : MonoBehaviour, ISpotTarget
    {
        // =========================================================================
        // [튜닝 가이드] 아래 인스펙터 수치로 아지랑이 거리, 라이트 밝기, 숯불 발광을 조절합니다.
        // =========================================================================

        [Header("1. 스팟 식별 정보")]
        [SerializeField] private int spotId = 0;
        [SerializeField] private string spotName = "온기 스팟";

        [Header("2. 거리 기반 신기루(아지랑이) 튜닝")]
        [Tooltip("이 거리(m) 이하로 다가가면 아지랑이가 신기루처럼 사라집니다.")]
        [Range(0.8f, 6.0f)]
        [SerializeField] private float disappearDistance = 2.5f;

        [Tooltip("이 거리(m) 이상 멀어지면 아지랑이가 즉시 다시 피어오릅니다. (disappearDistance보다 약간 크게 설정)")]
        [Range(1.0f, 7.0f)]
        [SerializeField] private float reappearDistance = 2.65f;

        [Tooltip("아지랑이 파티클 방출 밀도 배율. 높일수록 아지랑이가 더 풍성하게 올라옵니다.")]
        [Range(0.2f, 3.0f)]
        [SerializeField] private float hazeEmissionMultiplier = 1.0f;

        [Header("3. 온기 라이팅 & 신기루 VFX 튜닝 (HDRP Lumen 단위)")]
        [SerializeField] private VisualEffect hazeVfx;
        [SerializeField] private ParticleSystem hazeParticle;
        [SerializeField] private ParticleSystemRenderer particleRenderer;
        [SerializeField] private Light spotWarmthLight;
        [SerializeField] private Color warmthColor = new Color(1.0f, 0.65f, 0.25f, 0.8f);

        [Tooltip("카메라 조준 중 미리보기 점등 밝기(Lumen).")]
        [Range(10000f, 150000f)]
        [SerializeField] private float baseTargetIntensity = 65000f;

        [Tooltip("셔터(좌클릭)로 영구 정착된 후 유지되는 최종 밝기(Lumen).")]
        [Range(20000f, 250000f)]
        [SerializeField] private float fixedEndIntensity = 120000f;

        [Tooltip("스팟에서 퍼져나가는 따뜻한 불빛의 반경(m).")]
        [Range(3.0f, 20.0f)]
        [SerializeField] private float warmthLightRange = 9.5f;

        // ISpotTarget 인터페이스 구현
        public int SpotId => spotId;
        public string SpotName => spotName;
        public Vector3 Position => transform.position;
        public bool IsTargeted { get; set; } = false;

        // 런타임 상태
        public float DistanceToPlayer { get; private set; } = 999f;
        public bool IsTooClose { get; private set; } = false;
        public bool IsHazeVisible { get; private set; } = true;
        public bool IsHiddenByViewfinder { get; private set; } = false;
        public bool IsLightFixed { get; private set; } = false;

        public ParticleSystem HazeParticle => hazeParticle;
        public Light SpotWarmthLight => spotWarmthLight;

        private HDAdditionalLightData _hdLightData;
        private float _targetLightIntensity = 65000f;
        private float _baseEmissionRate = -1f;
        private bool _clearVfxImmediatelyOnAim = true;
        private float _closeFadeOutDelay = 0f;
        private Coroutine _hideVfxCoroutine;

        private void Awake()
        {
            if (hazeVfx == null)
            {
                hazeVfx = GetComponentInChildren<VisualEffect>(true);
            }

            if (hazeParticle == null)
            {
                hazeParticle = GetComponentInChildren<ParticleSystem>();
            }

            if (hazeParticle != null && particleRenderer == null)
            {
                particleRenderer = hazeParticle.GetComponent<ParticleSystemRenderer>();
            }

            if (hazeParticle != null)
            {
                _baseEmissionRate = hazeParticle.emission.rateOverTime.constant;
                var emission = hazeParticle.emission;
                emission.rateOverTime = _baseEmissionRate * hazeEmissionMultiplier;
            }

            if (spotWarmthLight == null)
            {
                spotWarmthLight = GetComponentInChildren<Light>();
            }

            if (spotWarmthLight != null)
            {
                _hdLightData = spotWarmthLight.GetComponent<HDAdditionalLightData>();
                spotWarmthLight.range = Mathf.Max(spotWarmthLight.range, warmthLightRange);

                if (baseTargetIntensity < 10000f) baseTargetIntensity = 65000f;
                if (fixedEndIntensity < 20000f) fixedEndIntensity = 120000f;
                _targetLightIntensity = baseTargetIntensity;

                if (!IsLightFixed)
                {
                    spotWarmthLight.enabled = false;
                    SetLightIntensity(0f);
                }
                else
                {
                    spotWarmthLight.enabled = true;
                    SetLightIntensity(fixedEndIntensity);
                }
            }
        }

        private void SetLightIntensity(float val)
        {
            if (spotWarmthLight != null)
            {
                spotWarmthLight.intensity = val;
                if (_hdLightData != null)
                {
                    _hdLightData.intensity = val;
                }
            }
        }

        public void SetupSpot(int id, string name, Color color, ParticleSystem ps, Light lightComp, float customIntensity = 65000f)
        {
            spotId = id;
            spotName = name;
            warmthColor = color;
            baseTargetIntensity = Mathf.Max(customIntensity, 65000f);
            fixedEndIntensity = baseTargetIntensity * 1.8f;
            _targetLightIntensity = baseTargetIntensity;

            hazeParticle = ps;
            if (hazeParticle != null)
            {
                particleRenderer = hazeParticle.GetComponent<ParticleSystemRenderer>();
                var emission = hazeParticle.emission;
                emission.enabled = true;
                _baseEmissionRate = emission.rateOverTime.constant;
                hazeParticle.Play(true);
            }

            spotWarmthLight = lightComp;
            if (spotWarmthLight != null)
            {
                _hdLightData = spotWarmthLight.GetComponent<HDAdditionalLightData>();
                spotWarmthLight.color = color;
                spotWarmthLight.range = warmthLightRange;

                if (!IsLightFixed)
                {
                    spotWarmthLight.enabled = false;
                    SetLightIntensity(0f);
                }
                else
                {
                    spotWarmthLight.enabled = true;
                    SetLightIntensity(fixedEndIntensity);
                }
            }
        }

        public void UpdateHazeState(Vector3 playerPos, bool isViewfinderAiming)
        {
            DistanceToPlayer = Vector3.Distance(transform.position, playerPos);
            IsHiddenByViewfinder = isViewfinderAiming;

            if (IsTooClose)
            {
                if (DistanceToPlayer > reappearDistance)
                {
                    IsTooClose = false;
                }
            }
            else
            {
                if (DistanceToPlayer < disappearDistance)
                {
                    IsTooClose = true;
                }
            }

            bool shouldShowHaze = (!IsHiddenByViewfinder && !IsTooClose);

            if (IsHazeVisible != shouldShowHaze)
            {
                IsHazeVisible = shouldShowHaze;
                ApplyVisibility(IsHazeVisible);
            }

            if (spotWarmthLight != null)
            {
                if (IsLightFixed)
                {
                    spotWarmthLight.enabled = true;
                    SetLightIntensity(_targetLightIntensity);
                }
                else
                {
                    spotWarmthLight.enabled = isViewfinderAiming;
                    SetLightIntensity(isViewfinderAiming ? baseTargetIntensity : 0f);
                }
            }
        }

        public void FixLightPermanently(float duration = 1.5f)
        {
            if (IsLightFixed) return;
            IsLightFixed = true;
            StartCoroutine(RoutineFadeInFixedLight(duration));
        }

        private IEnumerator RoutineFadeInFixedLight(float duration)
        {
            if (spotWarmthLight == null) yield break;

            spotWarmthLight.enabled = true;
            float startVal = spotWarmthLight.intensity > 1000f ? spotWarmthLight.intensity : baseTargetIntensity * 0.5f;
            float endVal = fixedEndIntensity;
            _targetLightIntensity = endVal;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                float currentVal = Mathf.Lerp(startVal, endVal, smoothT);
                SetLightIntensity(currentVal);
                yield return null;
            }

            SetLightIntensity(endVal);
            Debug.Log($"[WarmthSpotTarget] {spotName}(ID:{spotId}) 웜톤 라이트 영구 정착 완료! (밝기: {endVal} Lumen)");
            GameEvents.RaiseSpotLightFixed(spotId);
        }

        public void AttachVfx(VisualEffect vfx, bool clearImmediatelyOnAim, float closeFadeOutDelay = 0f)
        {
            hazeVfx = vfx;
            _clearVfxImmediatelyOnAim = clearImmediatelyOnAim;
            _closeFadeOutDelay = Mathf.Max(0f, closeFadeOutDelay);
            if (hazeParticle != null)
            {
                hazeParticle = null;
                particleRenderer = null;
            }
        }

        private void StopHideVfxCoroutine()
        {
            if (_hideVfxCoroutine != null)
            {
                StopCoroutine(_hideVfxCoroutine);
                _hideVfxCoroutine = null;
            }
        }

        private IEnumerator RoutineDisableVfxAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!IsHazeVisible && hazeVfx != null)
            {
                hazeVfx.gameObject.SetActive(false);
            }
            _hideVfxCoroutine = null;
        }

        private void ApplyVisibility(bool visible)
        {
            if (hazeVfx != null)
            {
                StopHideVfxCoroutine();
                VisualEffect[] vfxLayers = hazeVfx.GetComponentsInChildren<VisualEffect>(true);
                if (visible)
                {
                    hazeVfx.gameObject.SetActive(true);
                    for (int i = 0; i < vfxLayers.Length; i++)
                    {
                        VisualEffect layer = vfxLayers[i];
                        if (layer == null || !layer.gameObject.activeInHierarchy) continue;
                        layer.enabled = true;
                        layer.Reinit();
                        layer.Play();
                    }
                }
                else
                {
                    for (int i = 0; i < vfxLayers.Length; i++)
                    {
                        if (vfxLayers[i] != null)
                        {
                            vfxLayers[i].Stop();
                        }
                    }

                    if ((IsHiddenByViewfinder && _clearVfxImmediatelyOnAim) || _closeFadeOutDelay <= 0f)
                    {
                        hazeVfx.gameObject.SetActive(false);
                    }
                    else
                    {
                        _hideVfxCoroutine = StartCoroutine(RoutineDisableVfxAfterDelay(_closeFadeOutDelay));
                    }
                }
            }

            if (hazeParticle == null) return;

            var emission = hazeParticle.emission;
            emission.enabled = visible;

            if (visible)
            {
                if (particleRenderer != null)
                {
                    particleRenderer.enabled = true;
                }

                hazeParticle.Play(true);
                hazeParticle.Emit(4);
            }
            else
            {
                if (IsHiddenByViewfinder)
                {
                    if (particleRenderer != null)
                    {
                        particleRenderer.enabled = false;
                    }
                    hazeParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                else
                {
                    hazeParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }

    // =========================================================================
    // 2. 온기 아지랑이 시스템 관리자 & 3대 스팟 프로시저럴 모델링 + 2중 신기루 VFX 빌더 (v14)
    // =========================================================================
    [DisallowMultipleComponent]
    public class WarmthHazeSystem : MonoBehaviour
    {
        public const string DefaultRibbonsVfxPath = "Assets/VFXs/WarmthMirage_Ribbons.vfx";
        public const string DefaultMotesVfxPath = "Assets/VFXs/WarmthMirage_Motes.vfx";
        public const string LegacyFallbackVfxPath = "Assets/VFXs/0001.vfx";

        [Header("1. 신비로운 2중 신기루 VFX 튜닝 (리본 + 빛 알갱이)")]
        [Tooltip("1겹(메인) 신기루 이펙트 에셋 (기본: WarmthMirage_Ribbons.vfx - 굽이치는 황금·신비빛 리본).")]
        [SerializeField] private VisualEffectAsset mirageVfxAsset;

        [Tooltip("체크하면 1겹 리본 위로 별빛·불씨처럼 반짝이는 2겹 온기 입자를 함께 띄웁니다.")]
        [SerializeField] private bool enableSparkleMotesLayer = true;

        [Tooltip("2겹(보조) 떠다니는 빛 알갱이 에셋 (기본: WarmthMirage_Motes.vfx).")]
        [SerializeField] private VisualEffectAsset mirageMotesVfxAsset;

        [Tooltip("체크하면 씬 시작 시 기존 아지랑이 또는 구버전(0001.vfx)을 새 2중 신기루 VFX로 자동 연결합니다.")]
        [SerializeField] private bool replaceParticleWithVfxOnStart = true;

        [Tooltip("체크하면 구버전 0001.vfx가 남아있을 때 자동으로 새 WarmthMirage_Ribbons.vfx로 업그레이드합니다.")]
        [SerializeField] private bool autoUpgradeLegacy0001Vfx = true;

        [Tooltip("스팟 기준 VFX 위치 미세 보정(m). 이미 씬에 배치된 VFX는 사용자가 맞춘 위치를 그대로 보존합니다.")]
        [SerializeField] private Vector3 vfxLocalOffset = Vector3.zero;

        [Tooltip("최초 생성 시 VFX 전체 크기 배율. (1,1,1)이 기본 크기입니다.")]
        [SerializeField] private Vector3 vfxLocalScale = Vector3.one;

        [Tooltip("체크하면 우클릭 카메라 조준 시 신기루 VFX를 즉시 숨깁니다. 해제하면 서서히 사라집니다.")]
        [SerializeField] private bool clearVfxImmediatelyOnAim = true;

        [Tooltip("가까이 다가가서 사라질 때 대기 시간(초). 0이면 즉시 사라지고, 0.3~0.8이면 서서히 흩어지다 꺼집니다.")]
        [Range(0f, 2.0f)]
        [SerializeField] private float closeFadeOutDelay = 0f;

        [Header("2. 스팟 모델링 업그레이드 & 연출 튜닝")]
        [Tooltip("체크하면 씬에 남아있는 구버전 단순 큐브 스팟을 고퀄리티 디테일 모델로 자동 교체합니다.")]
        [SerializeField] private bool upgradeLegacySpotModelsOnStart = true;

        [Tooltip("화로 숯불의 자체 발광(Emissive) 밝기 강도. 높일수록 숯불이 붉게 이글거립니다.")]
        [Range(0.2f, 10.0f)]
        [SerializeField] private float furnaceEmberGlowIntensity = 2.8f;

        [Tooltip("체크하면 흔들의자가 잔잔하게 앞뒤로 흔들립니다. (촬영 시 방해되면 끄세요)")]
        [SerializeField] private bool enableRockingChairSway = true;

        [Tooltip("흔들의자가 앞뒤로 기울어지는 최대 각도(도).")]
        [Range(0.5f, 8.0f)]
        [SerializeField] private float rockingSwayAngle = 2.4f;

        [Tooltip("흔들의자 흔들림 속도(라디안/초). 작을수록 느긋하게 흔들립니다.")]
        [Range(0.3f, 3.0f)]
        [SerializeField] private float rockingSwaySpeed = 1.15f;

        private Camera _mainCamera;
        private CameraViewfinder _viewfinder;
        private PlayerController _player;
        private Transform _rockingChairSwayPivot;

        private readonly List<WarmthSpotTarget> _allSpots = new List<WarmthSpotTarget>();
        public IReadOnlyList<WarmthSpotTarget> AllSpots => _allSpots;
        public bool IsAimingWithCamera { get; private set; } = false;

        private void Awake()
        {
            _mainCamera = Camera.main;
            if (_mainCamera != null)
            {
                _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
            }
            _player = FindFirstObjectByType<PlayerController>();

            if (upgradeLegacySpotModelsOnStart)
            {
                UpgradeAllLegacySpotsInScene(furnaceEmberGlowIntensity);
            }

            if (replaceParticleWithVfxOnStart)
            {
                mirageVfxAsset = ResolveMirageVfxAsset(mirageVfxAsset, autoUpgradeLegacy0001Vfx);
                mirageMotesVfxAsset = ResolveMotesVfxAsset(mirageMotesVfxAsset);
                ReplaceAllSpotsWithVfx(
                    mirageVfxAsset,
                    vfxLocalOffset,
                    vfxLocalScale,
                    clearVfxImmediatelyOnAim,
                    closeFadeOutDelay,
                    mirageMotesVfxAsset,
                    enableSparkleMotesLayer);
            }

            RefreshAllSpots();
        }

        public bool SyncDefaultVfxReferences()
        {
            bool changed = false;
            VisualEffectAsset resolvedRibbon = ResolveMirageVfxAsset(mirageVfxAsset, autoUpgradeLegacy0001Vfx);
            if (resolvedRibbon != null && mirageVfxAsset != resolvedRibbon)
            {
                mirageVfxAsset = resolvedRibbon;
                changed = true;
            }

            VisualEffectAsset resolvedMotes = ResolveMotesVfxAsset(mirageMotesVfxAsset);
            if (resolvedMotes != null && mirageMotesVfxAsset != resolvedMotes)
            {
                mirageMotesVfxAsset = resolvedMotes;
                changed = true;
            }

            return changed;
        }

        public void RefreshAllSpots()
        {
            _allSpots.Clear();
            _allSpots.AddRange(FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None));
            _rockingChairSwayPivot = null;

            for (int i = 0; i < _allSpots.Count; i++)
            {
                if (_allSpots[i] != null && _allSpots[i].SpotId == 2)
                {
                    _rockingChairSwayPivot = _allSpots[i].transform.Find("Chair_Detail_Root");
                }
            }
        }

        private void Update()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera != null) _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
            }

            if (_player == null)
            {
                _player = FindFirstObjectByType<PlayerController>();
            }

            IsAimingWithCamera = (_viewfinder != null && _viewfinder.IsAiming && _viewfinder.HasCamera);

            Vector3 playerPos = (_player != null) ? _player.transform.position : transform.position;
            for (int i = 0; i < _allSpots.Count; i++)
            {
                if (_allSpots[i] != null)
                {
                    _allSpots[i].UpdateHazeState(playerPos, IsAimingWithCamera);
                }
            }

            if (enableRockingChairSway && _rockingChairSwayPivot != null)
            {
                float angle = Mathf.Sin(Time.time * rockingSwaySpeed) * rockingSwayAngle;
                _rockingChairSwayPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
            }
        }

        // =========================================================================
        // 3대 스팟 생성 및 구버전 모델 자동 업그레이드 진입점
        // =========================================================================
        public static void SpawnForgeWarmthSpots()
        {
            WarmthSpotTarget[] existing = Object.FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None);
            if (existing != null && existing.Length >= 3)
            {
                UpgradeAllLegacySpotsInScene(2.8f);
                return;
            }

            Debug.Log("[WarmthHazeSystem] 대장간 3대 고퀄리티 온기 스팟(화로, 모루, 흔들의자) 생성 시작...");

            CreateFurnaceSpot(new Vector3(-3.2f, 0.0f, 6.2f));
            CreateAnvilSpot(new Vector3(2.8f, 0.0f, 4.8f));
            CreateRockingChairSpot(new Vector3(-4.2f, 0.0f, 1.8f));

            Debug.Log("[WarmthHazeSystem] 대장간 3대 고퀄리티 온기 스팟 생성 완료!");
        }

        public static bool UpgradeAllLegacySpotsInScene(float emberGlow = 2.8f)
        {
            WarmthSpotTarget[] spots = Object.FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None);
            if (spots == null || spots.Length == 0) return false;

            bool anyUpgraded = false;
            for (int i = 0; i < spots.Length; i++)
            {
                WarmthSpotTarget spot = spots[i];
                if (spot == null) continue;

                if (spot.SpotId == 0 && NeedsUpgradeOrMissingMesh(spot.transform, "Furnace_Detail_Root"))
                {
                    RemoveLegacyChildren(spot.transform, new[] { "Hearth_Base", "Hearth_Embers", "Chimney", "Furnace_Detail_Root" });
                    BuildFurnaceVisuals(spot.transform, emberGlow);
                    anyUpgraded = true;
                }
                else if (spot.SpotId == 1 && NeedsUpgradeOrMissingMesh(spot.transform, "Anvil_Detail_Root"))
                {
                    RemoveLegacyChildren(spot.transform, new[] { "Stump_Base", "Anvil_Body", "Anvil_Horn", "Anvil_Detail_Root" });
                    BuildAnvilVisuals(spot.transform);
                    anyUpgraded = true;
                }
                else if (spot.SpotId == 2 && NeedsUpgradeOrMissingMesh(spot.transform, "Chair_Detail_Root"))
                {
                    RemoveLegacyChildren(spot.transform, new[] { "Chair_Seat", "Chair_Back", "Rocker_L", "Rocker_R", "Chair_Detail_Root" });
                    BuildRockingChairVisuals(spot.transform);
                    anyUpgraded = true;
                }
            }

            if (anyUpgraded)
            {
                Debug.Log("[WarmthHazeSystem] 기존 3대 스팟을 고퀄리티 디테일 모델로 업그레이드 완료!");
            }
            return anyUpgraded;
        }

        public static VisualEffectAsset ResolveMirageVfxAsset(VisualEffectAsset currentAsset = null, bool upgradeLegacy0001 = true)
        {
#if UNITY_EDITOR
            if (currentAsset == null || (upgradeLegacy0001 && currentAsset.name == "0001"))
            {
                VisualEffectAsset customRibbons = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(DefaultRibbonsVfxPath);
                if (customRibbons != null) return customRibbons;
            }
            if (currentAsset != null) return currentAsset;
            return AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(LegacyFallbackVfxPath);
#else
            return currentAsset;
#endif
        }

        public static VisualEffectAsset ResolveMotesVfxAsset(VisualEffectAsset currentAsset = null)
        {
            if (currentAsset != null) return currentAsset;
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(DefaultMotesVfxPath);
#else
            return null;
#endif
        }

        public static bool ReplaceAllSpotsWithVfx(
            VisualEffectAsset vfxAsset,
            Vector3 localOffset,
            Vector3 localScale,
            bool clearImmediatelyOnAim = true,
            float closeFadeDelay = 0f,
            VisualEffectAsset motesVfxAsset = null,
            bool enableMotesLayer = true)
        {
            vfxAsset = ResolveMirageVfxAsset(vfxAsset, true);
            motesVfxAsset = ResolveMotesVfxAsset(motesVfxAsset);

            if (vfxAsset == null)
            {
                Debug.LogWarning("[WarmthHazeSystem] 신기루 VFX 에셋을 찾을 수 없어 기존 파티클을 유지합니다.");
                return false;
            }

            WarmthSpotTarget[] spots = Object.FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None);
            if (spots == null || spots.Length == 0) return false;

            bool anyChanged = false;
            for (int i = 0; i < spots.Length; i++)
            {
                WarmthSpotTarget spot = spots[i];
                if (spot == null) continue;

                // 기존 파티클 위치 참고 후 제거
                Vector3 baseLocalPos = GetDefaultHazeLocalPos(spot.SpotId);
                Transform oldHaze = spot.transform.Find("FX_WarmthHaze");
                if (oldHaze != null)
                {
                    baseLocalPos = oldHaze.localPosition;
                    DestroySafe(oldHaze.gameObject);
                    anyChanged = true;
                }

                Transform vfxTr = spot.transform.Find("VFX_WarmthMirage");
                GameObject vfxObj;
                if (vfxTr == null)
                {
                    vfxObj = new GameObject("VFX_WarmthMirage");
                    vfxObj.transform.SetParent(spot.transform, false);
                    vfxObj.transform.localPosition = baseLocalPos + localOffset;
                    vfxObj.transform.localRotation = Quaternion.identity;
                    vfxObj.transform.localScale = localScale;
                    anyChanged = true;
                }
                else
                {
                    // 이미 씬에 배치된 VFX는 사용자가 직접 조절한 위치·회전·크기를 100% 보존
                    vfxObj = vfxTr.gameObject;
                }

                VisualEffect vfx = vfxObj.GetComponent<VisualEffect>();
                if (vfx == null)
                {
                    vfx = vfxObj.AddComponent<VisualEffect>();
                    anyChanged = true;
                }

                if (vfx.visualEffectAsset != vfxAsset)
                {
                    vfx.visualEffectAsset = vfxAsset;
                    anyChanged = true;
                }

                vfx.enabled = true;
                vfx.Play();

                // 2겹: 떠다니는 빛 알갱이(VFX_WarmthMotes) 자식 레이어 동기화
                // 부모(VFX_WarmthMirage)에 종속되므로 씬에서 부모 하나만 움직여도 두 겹이 같이 이동함
                Transform motesTr = vfxObj.transform.Find("VFX_WarmthMotes");
                if (enableMotesLayer && motesVfxAsset != null)
                {
                    GameObject motesObj;
                    if (motesTr == null)
                    {
                        motesObj = new GameObject("VFX_WarmthMotes");
                        motesObj.transform.SetParent(vfxObj.transform, false);
                        motesObj.transform.localPosition = Vector3.zero;
                        motesObj.transform.localRotation = Quaternion.identity;
                        motesObj.transform.localScale = Vector3.one;
                        anyChanged = true;
                    }
                    else
                    {
                        motesObj = motesTr.gameObject;
                    }

                    if (!motesObj.activeSelf)
                    {
                        motesObj.SetActive(true);
                        anyChanged = true;
                    }

                    VisualEffect motesVfx = motesObj.GetComponent<VisualEffect>();
                    if (motesVfx == null)
                    {
                        motesVfx = motesObj.AddComponent<VisualEffect>();
                        anyChanged = true;
                    }

                    if (motesVfx.visualEffectAsset != motesVfxAsset)
                    {
                        motesVfx.visualEffectAsset = motesVfxAsset;
                        anyChanged = true;
                    }

                    motesVfx.enabled = true;
                    motesVfx.Play();
                }
                else if (motesTr != null && motesTr.gameObject.activeSelf)
                {
                    motesTr.gameObject.SetActive(false);
                    anyChanged = true;
                }

                spot.AttachVfx(vfx, clearImmediatelyOnAim, closeFadeDelay);
            }

            if (anyChanged)
            {
                string motesInfo = (enableMotesLayer && motesVfxAsset != null) ? $" + '{motesVfxAsset.name}.vfx'" : "";
                Debug.Log($"[WarmthHazeSystem] 3대 스팟 신기루 이펙트를 '{vfxAsset.name}.vfx'{motesInfo} 2중 레이어로 적용 완료!");
            }
            return anyChanged;
        }

        private static Vector3 GetDefaultHazeLocalPos(int spotId)
        {
            switch (spotId)
            {
                case 0: return new Vector3(0f, 1.15f, 0.25f);
                case 1: return new Vector3(0f, 1.22f, 0f);
                case 2: return new Vector3(0f, 0.85f, 0f);
                default: return new Vector3(0f, 1.0f, 0f);
            }
        }

        private static bool NeedsUpgradeOrMissingMesh(Transform spotRoot, string detailRootName)
        {
            // 커스텀 대장간 모델(brazier/moru 등)로 교체된 스팟은 프로시저럴 모델로 덮어쓰지 않음
            if (spotRoot.Find("Custom_Spot_Visual") != null) return false;

            Transform detailRoot = spotRoot.Find(detailRootName);
            if (detailRoot == null) return true;

            // 프로시저럴 메쉬가 씬 리로드 등으로 비어있는 경우 재구축
            MeshFilter[] filters = detailRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] != null && filters[i].sharedMesh == null) return true;
            }
            return false;
        }

        private static void RemoveLegacyChildren(Transform parent, string[] names)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                for (int n = 0; n < names.Length; n++)
                {
                    if (child.name == names[n])
                    {
                        DestroySafe(child.gameObject);
                        break;
                    }
                }
            }
        }

        private static void CreateFurnaceSpot(Vector3 pos)
        {
            GameObject furnaceRoot = new GameObject("Spot_0_Furnace");
            furnaceRoot.transform.position = pos;
            furnaceRoot.transform.rotation = Quaternion.Euler(0, 135f, 0);

            BuildFurnaceVisuals(furnaceRoot.transform, 2.8f);

            BoxCollider col = furnaceRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.25f, 0);
            col.size = new Vector3(2.2f, 2.6f, 2.0f);

            ParticleSystem ps = CreateHazeParticle(furnaceRoot.transform, new Vector3(0, 1.15f, 0.25f), new Color(1.0f, 0.55f, 0.15f, 0.75f), 28f);
            Light spotLight = CreateWarmthLight(furnaceRoot.transform, new Vector3(0, 1.35f, 0.45f), new Color(1.0f, 0.55f, 0.2f), 4.5f);

            WarmthSpotTarget target = furnaceRoot.AddComponent<WarmthSpotTarget>();
            target.SetupSpot(0, "화로(Furnace)", new Color(1.0f, 0.55f, 0.15f), ps, spotLight);
        }

        private static void CreateAnvilSpot(Vector3 pos)
        {
            GameObject anvilRoot = new GameObject("Spot_1_Anvil");
            anvilRoot.transform.position = pos;
            anvilRoot.transform.rotation = Quaternion.Euler(0, -35f, 0);

            BuildAnvilVisuals(anvilRoot.transform);

            BoxCollider col = anvilRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.72f, 0);
            col.size = new Vector3(1.5f, 1.45f, 1.2f);

            ParticleSystem ps = CreateHazeParticle(anvilRoot.transform, new Vector3(0, 1.22f, 0), new Color(1.0f, 0.72f, 0.35f, 0.7f), 18f);
            Light spotLight = CreateWarmthLight(anvilRoot.transform, new Vector3(0, 1.28f, 0), new Color(1.0f, 0.7f, 0.35f), 3.5f);

            WarmthSpotTarget target = anvilRoot.AddComponent<WarmthSpotTarget>();
            target.SetupSpot(1, "모루(Anvil)", new Color(1.0f, 0.72f, 0.35f), ps, spotLight);
        }

        private static void CreateRockingChairSpot(Vector3 pos)
        {
            GameObject chairRoot = new GameObject("Spot_2_RockingChair");
            chairRoot.transform.position = pos;
            chairRoot.transform.rotation = Quaternion.Euler(0, 50f, 0);

            BuildRockingChairVisuals(chairRoot.transform);

            BoxCollider col = chairRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.8f, 0);
            col.size = new Vector3(1.2f, 1.6f, 1.4f);

            ParticleSystem ps = CreateHazeParticle(chairRoot.transform, new Vector3(0, 0.85f, 0), new Color(1.0f, 0.82f, 0.45f, 0.65f), 15f);
            Light spotLight = CreateWarmthLight(chairRoot.transform, new Vector3(0, 1.0f, 0), new Color(1.0f, 0.78f, 0.45f), 3.0f);

            WarmthSpotTarget target = chairRoot.AddComponent<WarmthSpotTarget>();
            target.SetupSpot(2, "흔들의자(Rocking Chair)", new Color(1.0f, 0.82f, 0.45f), ps, spotLight);
        }

        // =========================================================================
        // 3. 화로(Furnace) 고퀄리티 디테일 빌더
        // =========================================================================
        private static void BuildFurnaceVisuals(Transform parent, float emberGlowIntensity)
        {
            GameObject root = new GameObject("Furnace_Detail_Root");
            root.transform.SetParent(parent, false);

            Material matDarkStone = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_Plinth", new Color(0.16f, 0.15f, 0.16f), 0.18f, 0.05f);
            Material matStone = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_StoneBody", new Color(0.27f, 0.23f, 0.21f), 0.22f, 0.02f);
            Material matWarmBrick = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_WarmBrick", new Color(0.35f, 0.22f, 0.17f), 0.2f, 0.0f);
            Material matSoot = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_Soot", new Color(0.06f, 0.05f, 0.05f), 0.08f, 0.0f);
            Material matIron = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_ForgedIron", new Color(0.14f, 0.14f, 0.16f), 0.55f, 0.85f);
            Material matBrass = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_Brass", new Color(0.68f, 0.52f, 0.24f), 0.7f, 0.85f);
            Material matWood = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_Wood", new Color(0.32f, 0.19f, 0.11f), 0.25f, 0.0f);
            Material matLeather = MaterialShaderHelper.CreateSafeMaterial("Mat_Furnace_Leather", new Color(0.24f, 0.11f, 0.08f), 0.35f, 0.0f);
            Material matEmberGlow = CreateEmissiveMaterial("Mat_Furnace_EmberGlow", new Color(0.85f, 0.22f, 0.04f), new Color(1.0f, 0.38f, 0.05f) * emberGlowIntensity, 0.15f, 0.0f);
            Material matCoal = CreateEmissiveMaterial("Mat_Furnace_Coal", new Color(0.10f, 0.08f, 0.08f), new Color(0.45f, 0.10f, 0.02f) * (emberGlowIntensity * 0.45f), 0.25f, 0.1f);

            // 1. 계단식 석조 기단 및 본체
            CreatePart(root.transform, "Hearth_Plinth", new Vector3(0, 0.08f, 0), Vector3.zero, new Vector3(1.86f, 0.16f, 1.56f), PrimitiveType.Cube, matDarkStone);
            CreatePart(root.transform, "Hearth_BaseBlock", new Vector3(0, 0.48f, -0.05f), Vector3.zero, new Vector3(1.66f, 0.64f, 1.38f), PrimitiveType.Cube, matStone);
            CreatePart(root.transform, "Hearth_ApronShelf", new Vector3(0, 0.82f, 0.20f), Vector3.zero, new Vector3(1.74f, 0.08f, 1.05f), PrimitiveType.Cube, matDarkStone);

            // 2. 측벽 & 후벽 & 개별 석재 디테일
            CreatePart(root.transform, "Firebox_BackWall", new Vector3(0, 1.24f, -0.46f), Vector3.zero, new Vector3(1.56f, 0.84f, 0.38f), PrimitiveType.Cube, matStone);
            CreatePart(root.transform, "Firebox_SideWall_L", new Vector3(-0.62f, 1.22f, 0.08f), Vector3.zero, new Vector3(0.32f, 0.80f, 0.90f), PrimitiveType.Cube, matStone);
            CreatePart(root.transform, "Firebox_SideWall_R", new Vector3(0.62f, 1.22f, 0.08f), Vector3.zero, new Vector3(0.32f, 0.80f, 0.90f), PrimitiveType.Cube, matStone);
            CreatePart(root.transform, "Firebox_SootLining", new Vector3(0, 1.18f, -0.24f), Vector3.zero, new Vector3(0.92f, 0.68f, 0.08f), PrimitiveType.Cube, matSoot);

            // 모서리 벽돌 블록 악센트
            float[] brickHeights = { 0.28f, 0.56f, 0.98f, 1.32f };
            for (int i = 0; i < brickHeights.Length; i++)
            {
                Material bMat = (i % 2 == 0) ? matWarmBrick : matDarkStone;
                CreatePart(root.transform, $"CornerBrick_L_{i}", new Vector3(-0.80f, brickHeights[i], 0.44f), Vector3.zero, new Vector3(0.14f, 0.16f, 0.24f), PrimitiveType.Cube, bMat);
                CreatePart(root.transform, $"CornerBrick_R_{i}", new Vector3(0.80f, brickHeights[i], 0.44f), Vector3.zero, new Vector3(0.14f, 0.16f, 0.24f), PrimitiveType.Cube, bMat);
            }

            // 3. 철제 보강 프레임 & 리벳
            CreatePart(root.transform, "Iron_FrontBeam", new Vector3(0, 1.60f, 0.51f), Vector3.zero, new Vector3(1.60f, 0.10f, 0.08f), PrimitiveType.Cube, matIron);
            CreatePart(root.transform, "Iron_BaseStrap", new Vector3(0, 0.82f, 0.72f), Vector3.zero, new Vector3(1.76f, 0.06f, 0.05f), PrimitiveType.Cube, matIron);
            for (int r = -3; r <= 3; r++)
            {
                CreatePart(root.transform, $"Strap_Rivet_{r + 3}", new Vector3(r * 0.24f, 0.82f, 0.75f), Vector3.zero, new Vector3(0.03f, 0.03f, 0.025f), PrimitiveType.Sphere, matBrass);
            }

            // 4. 이글거리는 화덕 숯불 베드 + 석쇠 + 다면체 석탄/불씨
            CreatePart(root.transform, "Ember_Bed", new Vector3(0, 0.88f, 0.12f), Vector3.zero, new Vector3(0.88f, 0.10f, 0.68f), PrimitiveType.Cube, matEmberGlow);

            for (int g = -2; g <= 2; g++)
            {
                CreatePart(root.transform, $"Grate_Bar_{g + 2}", new Vector3(g * 0.15f, 0.94f, 0.14f), Vector3.zero, new Vector3(0.025f, 0.025f, 0.62f), PrimitiveType.Cube, matIron);
            }

            Vector3[] coalOffsets =
            {
                new Vector3(0f, 0.95f, 0.12f), new Vector3(-0.18f, 0.94f, 0.06f), new Vector3(0.19f, 0.95f, 0.18f),
                new Vector3(-0.08f, 0.97f, 0.24f), new Vector3(0.11f, 0.96f, 0.02f), new Vector3(-0.26f, 0.93f, 0.22f),
                new Vector3(0.28f, 0.93f, 0.08f), new Vector3(0.02f, 0.99f, 0.11f), new Vector3(-0.15f, 0.94f, -0.04f),
                new Vector3(0.15f, 0.94f, 0.27f)
            };
            for (int c = 0; c < coalOffsets.Length; c++)
            {
                Material cMat = (c % 2 == 0) ? matEmberGlow : matCoal;
                float s = 0.12f + (c % 3) * 0.035f;
                Vector3 rot = new Vector3(c * 27f, c * 49f, c * 19f);
                CreatePart(root.transform, $"Coal_Chunk_{c}", coalOffsets[c], rot, new Vector3(s * 1.2f, s * 0.8f, s), PrimitiveType.Sphere, cMat);
            }

            // 5. 사다리꼴 테이퍼 후드 & 굴뚝 & 굴뚝 갓(Cap)
            Mesh hoodMesh = BuildTaperedBoxMesh(1.62f, 1.12f, 0.84f, 0.78f, 0.92f);
            CreateMeshPart(root.transform, "Furnace_Hood", new Vector3(0, 1.62f, -0.02f), Vector3.zero, hoodMesh, matIron);

            Mesh chimneyMesh = BuildTaperedBoxMesh(0.76f, 0.72f, 0.56f, 0.56f, 1.45f);
            CreateMeshPart(root.transform, "Furnace_Chimney", new Vector3(0, 2.54f, -0.10f), Vector3.zero, chimneyMesh, matStone);

            CreatePart(root.transform, "Chimney_Collar", new Vector3(0, 2.56f, -0.10f), Vector3.zero, new Vector3(0.84f, 0.08f, 0.80f), PrimitiveType.Cube, matIron);
            CreatePart(root.transform, "Chimney_CapSupport_L", new Vector3(-0.22f, 4.08f, -0.10f), Vector3.zero, new Vector3(0.04f, 0.22f, 0.04f), PrimitiveType.Cube, matIron);
            CreatePart(root.transform, "Chimney_CapSupport_R", new Vector3(0.22f, 4.08f, -0.10f), Vector3.zero, new Vector3(0.04f, 0.22f, 0.04f), PrimitiveType.Cube, matIron);
            Mesh capMesh = BuildTaperedBoxMesh(0.84f, 0.84f, 0.18f, 0.18f, 0.22f);
            CreateMeshPart(root.transform, "Chimney_Cap", new Vector3(0, 4.18f, -0.10f), Vector3.zero, capMesh, matIron);

            // 6. 측면 풀무(Bellows) & 단조 부지깽이 디테일
            CreatePart(root.transform, "Bellows_TopBoard", new Vector3(-1.02f, 0.78f, -0.02f), new Vector3(0, 0, -14f), new Vector3(0.46f, 0.04f, 0.38f), PrimitiveType.Cube, matWood);
            CreatePart(root.transform, "Bellows_BottomBoard", new Vector3(-1.02f, 0.58f, -0.02f), new Vector3(0, 0, 8f), new Vector3(0.46f, 0.04f, 0.38f), PrimitiveType.Cube, matWood);
            Mesh bellowsPleat = BuildTaperedBoxMesh(0.38f, 0.32f, 0.22f, 0.18f, 0.18f);
            CreateMeshPart(root.transform, "Bellows_Leather", new Vector3(-1.00f, 0.60f, -0.02f), new Vector3(0, 0, -90f), bellowsPleat, matLeather);
            CreatePart(root.transform, "Bellows_Nozzle", new Vector3(-0.76f, 0.72f, -0.02f), new Vector3(0, 0, 90f), new Vector3(0.05f, 0.18f, 0.05f), PrimitiveType.Cylinder, matIron);

            // 오른쪽 세워둔 부지깽이
            CreatePart(root.transform, "Poker_Rod", new Vector3(0.95f, 0.52f, 0.35f), new Vector3(-8f, 0, 6f), new Vector3(0.02f, 0.50f, 0.02f), PrimitiveType.Cylinder, matIron);
            CreatePart(root.transform, "Poker_Handle", new Vector3(0.90f, 0.98f, 0.42f), new Vector3(-8f, 0, 6f), new Vector3(0.036f, 0.10f, 0.036f), PrimitiveType.Cylinder, matWood);
        }

        // =========================================================================
        // 4. 모루(Anvil) 고퀄리티 디테일 빌더 (London-Pattern 커스텀 메쉬)
        // =========================================================================
        private static void BuildAnvilVisuals(Transform parent)
        {
            GameObject root = new GameObject("Anvil_Detail_Root");
            root.transform.SetParent(parent, false);

            Material matBark = MaterialShaderHelper.CreateSafeMaterial("Mat_Anvil_OakBark", new Color(0.22f, 0.15f, 0.10f), 0.12f, 0.0f);
            Material matHeartwood = MaterialShaderHelper.CreateSafeMaterial("Mat_Anvil_Heartwood", new Color(0.46f, 0.33f, 0.20f), 0.22f, 0.0f);
            Material matIronBody = MaterialShaderHelper.CreateSafeMaterial("Mat_Anvil_CastIron", new Color(0.15f, 0.16f, 0.18f), 0.52f, 0.85f);
            Material matPolishedFace = MaterialShaderHelper.CreateSafeMaterial("Mat_Anvil_PolishedFace", new Color(0.44f, 0.46f, 0.50f), 0.82f, 0.95f);
            Material matSteelTool = MaterialShaderHelper.CreateSafeMaterial("Mat_Anvil_ToolSteel", new Color(0.26f, 0.27f, 0.30f), 0.72f, 0.90f);
            Material matBrass = MaterialShaderHelper.CreateSafeMaterial("Mat_Anvil_BrassStud", new Color(0.70f, 0.54f, 0.24f), 0.72f, 0.85f);
            Material matHandleWood = MaterialShaderHelper.CreateSafeMaterial("Mat_Anvil_HammerWood", new Color(0.42f, 0.25f, 0.14f), 0.32f, 0.0f);
            Material matHotBar = CreateEmissiveMaterial("Mat_Anvil_WarmWorkpiece", new Color(0.24f, 0.14f, 0.12f), new Color(0.65f, 0.18f, 0.03f), 0.45f, 0.75f);

            // 1. 참나무 통나무 받침대 (2톤 껍질/심재 + 철제 보강 밴드 2줄)
            CreatePart(root.transform, "Stump_OuterBark", new Vector3(0, 0.36f, 0), Vector3.zero, new Vector3(0.86f, 0.36f, 0.86f), PrimitiveType.Cylinder, matBark);
            CreatePart(root.transform, "Stump_InnerWood", new Vector3(0, 0.365f, 0), Vector3.zero, new Vector3(0.76f, 0.365f, 0.76f), PrimitiveType.Cylinder, matHeartwood);

            CreatePart(root.transform, "Stump_Hoop_Low", new Vector3(0, 0.18f, 0), Vector3.zero, new Vector3(0.89f, 0.032f, 0.89f), PrimitiveType.Cylinder, matIronBody);
            CreatePart(root.transform, "Stump_Hoop_High", new Vector3(0, 0.58f, 0), Vector3.zero, new Vector3(0.89f, 0.032f, 0.89f), PrimitiveType.Cylinder, matIronBody);

            for (int r = 0; r < 6; r++)
            {
                float rad = r * Mathf.PI / 3f;
                Vector3 studPos = new Vector3(Mathf.Cos(rad) * 0.445f, 0.58f, Mathf.Sin(rad) * 0.445f);
                CreatePart(root.transform, $"Hoop_Rivet_{r}", studPos, Vector3.zero, new Vector3(0.028f, 0.028f, 0.028f), PrimitiveType.Sphere, matBrass);
            }

            // 2. 모루 하부 고정 발판 (Beveled Foot)
            Mesh footMesh = BuildTaperedBoxMesh(0.66f, 0.38f, 0.48f, 0.28f, 0.11f);
            CreateMeshPart(root.transform, "Anvil_BeveledFoot", new Vector3(-0.04f, 0.73f, 0), Vector3.zero, footMesh, matIronBody);

            // 모루 고정 꺾쇠 4개
            CreatePart(root.transform, "Mounting_Clamp_FL", new Vector3(0.18f, 0.75f, 0.16f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.08f), PrimitiveType.Cube, matIronBody);
            CreatePart(root.transform, "Mounting_Clamp_FR", new Vector3(0.18f, 0.75f, -0.16f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.08f), PrimitiveType.Cube, matIronBody);
            CreatePart(root.transform, "Mounting_Clamp_BL", new Vector3(-0.26f, 0.75f, 0.16f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.08f), PrimitiveType.Cube, matIronBody);
            CreatePart(root.transform, "Mounting_Clamp_BR", new Vector3(-0.26f, 0.75f, -0.16f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.08f), PrimitiveType.Cube, matIronBody);

            // 3. 클래식 런던 패턴 커스텀 3D 모루 본체 + 뿔
            Mesh anvilMesh = BuildLondonAnvilMesh();
            CreateMeshPart(root.transform, "Anvil_Body_London", new Vector3(0, 0.80f, 0), Vector3.zero, anvilMesh, matIronBody);

            // 단련되어 반짝이는 상단 강철 작업면 + Hardy 사각 구멍 & Pritchel 원형 구멍
            CreatePart(root.transform, "Anvil_PolishedFace", new Vector3(-0.11f, 1.138f, 0), Vector3.zero, new Vector3(0.50f, 0.018f, 0.23f), PrimitiveType.Cube, matPolishedFace);
            CreatePart(root.transform, "Anvil_HardyHole", new Vector3(-0.27f, 1.148f, 0.04f), Vector3.zero, new Vector3(0.042f, 0.006f, 0.042f), PrimitiveType.Cube, matIronBody);
            CreatePart(root.transform, "Anvil_PritchelHole", new Vector3(-0.31f, 1.148f, -0.05f), Vector3.zero, new Vector3(0.024f, 0.004f, 0.024f), PrimitiveType.Cylinder, matIronBody);

            // 4. 작업 중이던 쇠망치 & 단조 막대 소품
            CreatePart(root.transform, "Workpiece_IronBar", new Vector3(-0.04f, 1.158f, 0.02f), new Vector3(0, 22f, 0), new Vector3(0.32f, 0.020f, 0.042f), PrimitiveType.Cube, matHotBar);

            // 망치 (모루 앞쪽 귀퉁이에 자연스럽게 비스듬히 거치)
            GameObject hammer = new GameObject("Blacksmith_Hammer");
            hammer.transform.SetParent(root.transform, false);
            hammer.transform.localPosition = new Vector3(-0.19f, 1.168f, -0.04f);
            hammer.transform.localRotation = Quaternion.Euler(0, -32f, 0);
            CreatePart(hammer.transform, "Hammer_Handle", new Vector3(0, 0.01f, 0.14f), new Vector3(90f, 0, 0), new Vector3(0.028f, 0.19f, 0.024f), PrimitiveType.Cylinder, matHandleWood);
            CreatePart(hammer.transform, "Hammer_Head", new Vector3(0, 0.028f, -0.02f), Vector3.zero, new Vector3(0.11f, 0.052f, 0.052f), PrimitiveType.Cube, matSteelTool);
            CreatePart(hammer.transform, "Hammer_FaceCap", new Vector3(-0.056f, 0.028f, -0.02f), new Vector3(0, 0, 90f), new Vector3(0.046f, 0.008f, 0.046f), PrimitiveType.Cylinder, matPolishedFace);
        }

        // =========================================================================
        // 5. 흔들의자(Rocking Chair) 고퀄리티 디테일 빌더 (곡선 록커 + 살대 등받이 + 담요)
        // =========================================================================
        private static void BuildRockingChairVisuals(Transform parent)
        {
            GameObject root = new GameObject("Chair_Detail_Root");
            root.transform.SetParent(parent, false);

            Material matDarkOak = MaterialShaderHelper.CreateSafeMaterial("Mat_Chair_DarkOak", new Color(0.32f, 0.19f, 0.11f), 0.36f, 0.0f);
            Material matWarmOak = MaterialShaderHelper.CreateSafeMaterial("Mat_Chair_WarmOak", new Color(0.42f, 0.25f, 0.14f), 0.40f, 0.0f);
            Material matCushion = MaterialShaderHelper.CreateSafeMaterial("Mat_Chair_Cushion", new Color(0.76f, 0.69f, 0.58f), 0.12f, 0.0f);
            Material matBlanket = MaterialShaderHelper.CreateSafeMaterial("Mat_Chair_ThrowBlanket", new Color(0.56f, 0.20f, 0.16f), 0.10f, 0.0f);

            // 1. 진짜 둥글게 휘어진 바닥 곡선 록커(Curved Rocker Runners) 좌/우
            Mesh rockerMesh = BuildCurvedArcRailMesh(chordLength: 1.06f, radius: 1.65f, thicknessX: 0.052f, heightY: 0.058f, segments: 18);
            CreateMeshPart(root.transform, "Rocker_Arc_L", new Vector3(-0.30f, 0f, -0.02f), Vector3.zero, rockerMesh, matDarkOak);
            CreateMeshPart(root.transform, "Rocker_Arc_R", new Vector3(0.30f, 0f, -0.02f), Vector3.zero, rockerMesh, matDarkOak);

            // 2. 원통형 4개 다리 & 가로 보강목(Stretchers)
            CreatePart(root.transform, "Leg_Front_L", new Vector3(-0.30f, 0.28f, 0.25f), new Vector3(-8f, 0, 3f), new Vector3(0.048f, 0.23f, 0.048f), PrimitiveType.Cylinder, matDarkOak);
            CreatePart(root.transform, "Leg_Front_R", new Vector3(0.30f, 0.28f, 0.25f), new Vector3(-8f, 0, -3f), new Vector3(0.048f, 0.23f, 0.048f), PrimitiveType.Cylinder, matDarkOak);
            CreatePart(root.transform, "Leg_Back_L", new Vector3(-0.29f, 0.27f, -0.26f), new Vector3(12f, 0, 3f), new Vector3(0.048f, 0.22f, 0.048f), PrimitiveType.Cylinder, matDarkOak);
            CreatePart(root.transform, "Leg_Back_R", new Vector3(0.29f, 0.27f, -0.26f), new Vector3(12f, 0, -3f), new Vector3(0.048f, 0.22f, 0.048f), PrimitiveType.Cylinder, matDarkOak);

            // 다리 보강 가로목
            CreatePart(root.transform, "Stretcher_Front", new Vector3(0, 0.22f, 0.26f), new Vector3(0, 0, 90f), new Vector3(0.028f, 0.29f, 0.028f), PrimitiveType.Cylinder, matWarmOak);
            CreatePart(root.transform, "Stretcher_Side_L", new Vector3(-0.29f, 0.22f, 0.0f), new Vector3(90f, 0, 0), new Vector3(0.026f, 0.25f, 0.026f), PrimitiveType.Cylinder, matWarmOak);
            CreatePart(root.transform, "Stretcher_Side_R", new Vector3(0.29f, 0.22f, 0.0f), new Vector3(90f, 0, 0), new Vector3(0.026f, 0.25f, 0.026f), PrimitiveType.Cylinder, matWarmOak);

            // 3. 약간 뒤로 젖혀진 좌판 & 앞단 둥근 엣지 + 방석 쿠션
            GameObject seatGroup = new GameObject("Seat_Assembly");
            seatGroup.transform.SetParent(root.transform, false);
            seatGroup.transform.localPosition = new Vector3(0, 0.48f, 0f);
            seatGroup.transform.localRotation = Quaternion.Euler(-5f, 0, 0);

            CreatePart(seatGroup.transform, "Chair_SeatWood", Vector3.zero, Vector3.zero, new Vector3(0.68f, 0.055f, 0.60f), PrimitiveType.Cube, matWarmOak);
            CreatePart(seatGroup.transform, "Chair_SeatFrontEdge", new Vector3(0, 0, 0.295f), new Vector3(0, 0, 90f), new Vector3(0.055f, 0.34f, 0.055f), PrimitiveType.Cylinder, matWarmOak);
            CreatePart(seatGroup.transform, "Chair_SeatCushion", new Vector3(0, 0.048f, 0.01f), Vector3.zero, new Vector3(0.58f, 0.052f, 0.50f), PrimitiveType.Cube, matCushion);
            CreatePart(seatGroup.transform, "Chair_CushionFrontRoll", new Vector3(0, 0.048f, 0.255f), new Vector3(0, 0, 90f), new Vector3(0.052f, 0.29f, 0.052f), PrimitiveType.Cylinder, matCushion);

            // 4. 기울어진 등받이 기둥 + 수직 살대(Spindles) 6개 + 아치형 상단 크레스트 레일
            GameObject backGroup = new GameObject("Backrest_Assembly");
            backGroup.transform.SetParent(root.transform, false);
            backGroup.transform.localPosition = new Vector3(0, 0.50f, -0.27f);
            backGroup.transform.localRotation = Quaternion.Euler(-14f, 0, 0);

            CreatePart(backGroup.transform, "Back_Post_L", new Vector3(-0.29f, 0.42f, 0), Vector3.zero, new Vector3(0.048f, 0.44f, 0.048f), PrimitiveType.Cylinder, matDarkOak);
            CreatePart(backGroup.transform, "Back_Post_R", new Vector3(0.29f, 0.42f, 0), Vector3.zero, new Vector3(0.048f, 0.44f, 0.048f), PrimitiveType.Cylinder, matDarkOak);
            CreatePart(backGroup.transform, "Back_Finial_L", new Vector3(-0.29f, 0.88f, 0), Vector3.zero, new Vector3(0.068f, 0.075f, 0.068f), PrimitiveType.Sphere, matDarkOak);
            CreatePart(backGroup.transform, "Back_Finial_R", new Vector3(0.29f, 0.88f, 0), Vector3.zero, new Vector3(0.068f, 0.075f, 0.068f), PrimitiveType.Sphere, matDarkOak);

            // 하단 레일 & 상단 크레스트 레일
            CreatePart(backGroup.transform, "Back_LowerRail", new Vector3(0, 0.14f, 0), Vector3.zero, new Vector3(0.58f, 0.05f, 0.042f), PrimitiveType.Cube, matWarmOak);
            CreatePart(backGroup.transform, "Back_CrestRail", new Vector3(0, 0.78f, 0.01f), Vector3.zero, new Vector3(0.64f, 0.11f, 0.052f), PrimitiveType.Cube, matDarkOak);
            CreatePart(backGroup.transform, "Back_CrestArchTop", new Vector3(0, 0.835f, 0.01f), new Vector3(0, 0, 90f), new Vector3(0.052f, 0.31f, 0.052f), PrimitiveType.Cylinder, matDarkOak);

            // 6개 목재 살대(Spindles)
            for (int s = 0; s < 6; s++)
            {
                float x = Mathf.Lerp(-0.21f, 0.21f, s / 5f);
                CreatePart(backGroup.transform, $"Back_Spindle_{s}", new Vector3(x, 0.46f, 0), Vector3.zero, new Vector3(0.024f, 0.31f, 0.024f), PrimitiveType.Cylinder, matWarmOak);
            }

            // 5. 앞쪽 기둥 & 팔걸이(Armrests)
            CreatePart(root.transform, "ArmPost_L", new Vector3(-0.31f, 0.62f, 0.22f), Vector3.zero, new Vector3(0.036f, 0.15f, 0.036f), PrimitiveType.Cylinder, matDarkOak);
            CreatePart(root.transform, "ArmPost_R", new Vector3(0.31f, 0.62f, 0.22f), Vector3.zero, new Vector3(0.036f, 0.15f, 0.036f), PrimitiveType.Cylinder, matDarkOak);

            CreatePart(root.transform, "Armrest_L", new Vector3(-0.31f, 0.76f, -0.02f), new Vector3(-3f, 0, 0), new Vector3(0.075f, 0.038f, 0.56f), PrimitiveType.Cube, matWarmOak);
            CreatePart(root.transform, "Armrest_R", new Vector3(0.31f, 0.76f, -0.02f), new Vector3(-3f, 0, 0), new Vector3(0.075f, 0.038f, 0.56f), PrimitiveType.Cube, matWarmOak);
            CreatePart(root.transform, "Armrest_Scroll_L", new Vector3(-0.31f, 0.775f, 0.26f), new Vector3(0, 0, 90f), new Vector3(0.052f, 0.038f, 0.052f), PrimitiveType.Cylinder, matWarmOak);
            CreatePart(root.transform, "Armrest_Scroll_R", new Vector3(0.31f, 0.775f, 0.26f), new Vector3(0, 0, 90f), new Vector3(0.052f, 0.038f, 0.052f), PrimitiveType.Cylinder, matWarmOak);

            // 6. 등받이에 걸쳐둔 따뜻한 무릎담요(Throw Blanket) 디테일
            CreatePart(backGroup.transform, "ThrowBlanket_TopFold", new Vector3(0.11f, 0.82f, 0.015f), new Vector3(0, 0, -2f), new Vector3(0.32f, 0.075f, 0.085f), PrimitiveType.Cube, matBlanket);
            CreatePart(backGroup.transform, "ThrowBlanket_FrontDrape", new Vector3(0.11f, 0.54f, 0.035f), new Vector3(2f, 0, -2f), new Vector3(0.31f, 0.54f, 0.028f), PrimitiveType.Cube, matBlanket);
            CreatePart(backGroup.transform, "ThrowBlanket_BackDrape", new Vector3(0.11f, 0.62f, -0.035f), new Vector3(-3f, 0, -2f), new Vector3(0.31f, 0.36f, 0.026f), PrimitiveType.Cube, matBlanket);
        }

        // =========================================================================
        // 6. 커스텀 프로시저럴 3D 메쉬 생성 유틸리티
        // =========================================================================

        /// <summary>
        /// 하단/상단 크기가 다른 사다리꼴 박스(후드, 굴뚝, 발판) 메쉬를 생성합니다. (바닥 y=0 ~ 꼭대기 y=height)
        /// </summary>
        private static Mesh BuildTaperedBoxMesh(float bottomW, float bottomD, float topW, float topD, float height)
        {
            float bw = bottomW * 0.5f;
            float bd = bottomD * 0.5f;
            float tw = topW * 0.5f;
            float td = topD * 0.5f;

            Vector3 b0 = new Vector3(-bw, 0f, -bd);
            Vector3 b1 = new Vector3(bw, 0f, -bd);
            Vector3 b2 = new Vector3(bw, 0f, bd);
            Vector3 b3 = new Vector3(-bw, 0f, bd);

            Vector3 t0 = new Vector3(-tw, height, -td);
            Vector3 t1 = new Vector3(tw, height, -td);
            Vector3 t2 = new Vector3(tw, height, td);
            Vector3 t3 = new Vector3(-tw, height, td);

            List<Vector3> verts = new List<Vector3>(24);
            List<int> tris = new List<int>(36);

            AddQuad(verts, tris, b0, b1, t1, t0); // Back (-Z)
            AddQuad(verts, tris, b2, b3, t3, t2); // Front (+Z)
            AddQuad(verts, tris, b3, b0, t0, t3); // Left (-X)
            AddQuad(verts, tris, b1, b2, t2, t1); // Right (+X)
            AddQuad(verts, tris, t0, t1, t2, t3); // Top (+Y)
            AddQuad(verts, tris, b3, b2, b1, b0); // Bottom (-Y)

            Mesh mesh = new Mesh { name = "Proc_TaperedBox" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// 클래식 런던 패턴 단조 모루(잘록한 허리 + 평면 작업대 + 원뿔형 뿔 + 사각 힐) 커스텀 메쉬를 생성합니다.
        /// </summary>
        private static Mesh BuildLondonAnvilMesh()
        {
            // (x위치, 바닥y, 상단y, 좌우 반너비, 모서리 깎임비율)
            (float x, float yMin, float yMax, float hw, float bevel)[] stations =
            {
                (-0.36f, 0.23f, 0.34f, 0.115f, 0.12f), // 뒤쪽 힐 끝
                (-0.24f, 0.08f, 0.34f, 0.135f, 0.15f), // 뒤쪽 허리 시작
                (-0.06f, 0.03f, 0.34f, 0.105f, 0.20f), // 가장 잘록한 허리 중앙
                ( 0.12f, 0.06f, 0.34f, 0.128f, 0.16f), // 작업대 앞쪽
                ( 0.17f, 0.14f, 0.315f, 0.115f, 0.25f), // Step 단차 + 뿔 시작부
                ( 0.26f, 0.18f, 0.300f, 0.085f, 0.35f), // 뿔 중간 1
                ( 0.39f, 0.215f, 0.285f, 0.052f, 0.38f), // 뿔 중간 2
                ( 0.54f, 0.245f, 0.268f, 0.014f, 0.40f)  // 뿔 끝
            };

            const int ringVerts = 8;
            Vector3[][] rings = new Vector3[stations.Length][];

            for (int s = 0; s < stations.Length; s++)
            {
                var st = stations[s];
                float midY = (st.yMin + st.yMax) * 0.5f;
                float hh = (st.yMax - st.yMin) * 0.5f;
                float innerW = st.hw * (1f - st.bevel);
                float innerH = hh * (1f - st.bevel);

                // +X 방향에서 바라볼 때 시계 방향(또는 일관된 링 순서): 상단좌 -> 상단우 -> 우상 -> 우하 -> 하단우 -> 하단좌 -> 좌하 -> 좌상
                rings[s] = new Vector3[ringVerts]
                {
                    new Vector3(st.x, st.yMax, -innerW),
                    new Vector3(st.x, st.yMax,  innerW),
                    new Vector3(st.x, midY + innerH,  st.hw),
                    new Vector3(st.x, midY - innerH,  st.hw),
                    new Vector3(st.x, st.yMin,  innerW),
                    new Vector3(st.x, st.yMin, -innerW),
                    new Vector3(st.x, midY - innerH, -st.hw),
                    new Vector3(st.x, midY + innerH, -st.hw),
                };
            }

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            // 스테이션 사이 측면 쿼드 생성 (플랫 쉐이딩 각진 맛을 위해 쿼드별 버텍스 분리)
            for (int s = 0; s < stations.Length - 1; s++)
            {
                for (int r = 0; r < ringVerts; r++)
                {
                    int nextR = (r + 1) % ringVerts;
                    Vector3 a0 = rings[s][r];
                    Vector3 a1 = rings[s][nextR];
                    Vector3 b1 = rings[s + 1][nextR];
                    Vector3 b0 = rings[s + 1][r];
                    AddQuad(verts, tris, a0, a1, b1, b0);
                }
            }

            // 뒤쪽 힐 캡(-X) & 앞쪽 뿔 끝 캡(+X)
            AddCapFan(verts, tris, rings[0], reverse: true);
            AddCapFan(verts, tris, rings[stations.Length - 1], reverse: false);

            Mesh mesh = new Mesh { name = "Proc_LondonAnvil" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// 바닥 y=0에 접하면서 앞뒤로 부드럽게 휘어 올라가는 흔들의자 곡선 록커 레일 메쉬를 생성합니다.
        /// </summary>
        private static Mesh BuildCurvedArcRailMesh(float chordLength, float radius, float thicknessX, float heightY, int segments)
        {
            float halfChord = chordLength * 0.5f;
            float hx = thicknessX * 0.5f;

            Vector3[][] slices = new Vector3[segments + 1][];
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float z = Mathf.Lerp(-halfChord, halfChord, t);
                float arcRise = radius - Mathf.Sqrt(Mathf.Max(0.0001f, radius * radius - z * z));
                float yBot = arcRise;
                float yTop = arcRise + heightY;

                slices[i] = new Vector3[4]
                {
                    new Vector3(-hx, yTop, z),
                    new Vector3( hx, yTop, z),
                    new Vector3( hx, yBot, z),
                    new Vector3(-hx, yBot, z)
                };
            }

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            for (int i = 0; i < segments; i++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int nextC = (c + 1) % 4;
                    AddQuad(verts, tris, slices[i][c], slices[i][nextC], slices[i + 1][nextC], slices[i + 1][c]);
                }
            }

            // 양 끝 마구리
            AddQuad(verts, tris, slices[0][3], slices[0][2], slices[0][1], slices[0][0]);
            AddQuad(verts, tris, slices[segments][0], slices[segments][1], slices[segments][2], slices[segments][3]);

            Mesh mesh = new Mesh { name = "Proc_CurvedRockerRail" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3)
        {
            int idx = verts.Count;
            verts.Add(v0);
            verts.Add(v1);
            verts.Add(v2);
            verts.Add(v3);

            tris.Add(idx + 0);
            tris.Add(idx + 2);
            tris.Add(idx + 1);
            tris.Add(idx + 0);
            tris.Add(idx + 3);
            tris.Add(idx + 2);
        }

        private static void AddCapFan(List<Vector3> verts, List<int> tris, Vector3[] ring, bool reverse)
        {
            Vector3 center = Vector3.zero;
            for (int i = 0; i < ring.Length; i++) center += ring[i];
            center /= ring.Length;

            int baseIdx = verts.Count;
            verts.Add(center);
            for (int i = 0; i < ring.Length; i++) verts.Add(ring[i]);

            for (int i = 0; i < ring.Length; i++)
            {
                int cur = 1 + i;
                int nxt = 1 + ((i + 1) % ring.Length);
                if (reverse)
                {
                    tris.Add(baseIdx);
                    tris.Add(baseIdx + cur);
                    tris.Add(baseIdx + nxt);
                }
                else
                {
                    tris.Add(baseIdx);
                    tris.Add(baseIdx + nxt);
                    tris.Add(baseIdx + cur);
                }
            }
        }

        private static GameObject CreatePart(Transform parent, string name, Vector3 localPos, Vector3 localEuler, Vector3 localScale, PrimitiveType type, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localEulerAngles = localEuler;
            obj.transform.localScale = localScale;

            Collider col = obj.GetComponent<Collider>();
            if (col != null) DestroySafe(col);

            Renderer rend = obj.GetComponent<Renderer>();
            if (rend != null && mat != null)
            {
                rend.sharedMaterial = mat;
            }
            return obj;
        }

        private static GameObject CreateMeshPart(Transform parent, string name, Vector3 localPos, Vector3 localEuler, Mesh mesh, Material mat)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localEulerAngles = localEuler;

            MeshFilter mf = obj.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = obj.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;

            return obj;
        }

        private static Material CreateEmissiveMaterial(string matName, Color baseColor, Color emissiveColor, float smoothness, float metallic)
        {
            Material mat = MaterialShaderHelper.CreateSafeMaterial(matName, baseColor, smoothness, metallic);
            if (mat != null)
            {
                if (mat.HasProperty("_EmissiveColor"))
                {
                    mat.SetColor("_EmissiveColor", emissiveColor);
                }
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", emissiveColor);
                    mat.EnableKeyword("_EMISSION");
                }
                if (mat.HasProperty("_EmissiveIntensity"))
                {
                    mat.SetFloat("_EmissiveIntensity", 1.0f);
                }
                if (mat.HasProperty("_UseEmissiveIntensity"))
                {
                    mat.SetFloat("_UseEmissiveIntensity", 0f);
                }
            }
            return mat;
        }

        private static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Object.Destroy(obj);
            }
            else
            {
                Object.DestroyImmediate(obj);
            }
        }

        private static ParticleSystem CreateHazeParticle(Transform parent, Vector3 localPos, Color color, float emissionRate)
        {
            GameObject pObj = new GameObject("FX_WarmthHaze");
            pObj.transform.SetParent(parent);
            pObj.transform.localPosition = localPos;
            pObj.transform.localRotation = Quaternion.Euler(-90f, 0, 0);

            ParticleSystem ps = pObj.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = 3.2f;
            main.startSpeed = 0.55f;
            main.startSize = 0.35f;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = emissionRate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.6f, 0.6f, 0.2f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0f, 0.4f);
            sizeCurve.AddKey(0.4f, 1.0f);
            sizeCurve.AddKey(1f, 1.6f);
            sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(color.a, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            ParticleSystemRenderer rend = pObj.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                rend.material = MaterialShaderHelper.CreateSafeParticleMaterial("Mat_FX_Haze", color);
            }

            return ps;
        }

        private static Light CreateWarmthLight(Transform parent, Vector3 localPos, Color color, float range)
        {
            GameObject lObj = new GameObject("Light_WarmthGlow");
            lObj.transform.SetParent(parent);
            lObj.transform.localPosition = localPos;

            Light light = lObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = Mathf.Max(range, 9.5f);
            light.intensity = 0f;
            light.enabled = false;

            HDAdditionalLightData hdData = light.GetComponent<HDAdditionalLightData>();
            if (hdData != null)
            {
                hdData.intensity = 0f;
            }

            return light;
        }
    }
}
