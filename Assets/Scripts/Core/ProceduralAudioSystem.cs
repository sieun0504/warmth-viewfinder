using System;
using UnityEngine;

namespace WarmthViewfinder.Core
{
    /// <summary>
    /// 외부 오디오 파일 종속성 없이 실시간 수학적 파형 합성(Procedural Audio Synthesis)을 통해
    /// 1. 카메라 셔터 소리 ("찰칵!")
    /// 2. 벽면 폴라로이드 부착/압정 소리 ("탁! / 콕!")
    /// 3. 만년필/브러시 종이 마찰 필기 소리 ("사각사각!")
    /// 4. 지우개 마찰 소리 ("슥슥!")
    /// 를 생성하고 재생하는 전담 오디오 시스템.
    /// </summary>
    [DisallowMultipleComponent]
    public class ProceduralAudioSystem : MonoBehaviour
    {
        private static ProceduralAudioSystem _instance;
        public static ProceduralAudioSystem Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<ProceduralAudioSystem>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("_ProceduralAudioSystem");
                        _instance = go.AddComponent<ProceduralAudioSystem>();
                    }
                }
                return _instance;
            }
        }

        private AudioSource _sfxSource;
        private AudioSource _scratchSource;

        // 캐시된 절차적 및 오디오 리소스 클립
        private AudioClip _shutterClip;
        private AudioClip _pinningClip;
        private AudioClip _trashClip;
        private AudioClip[] _scratchClips;
        private AudioClip[] _eraserClips;

        // 사각사각 드로잉 연속음 쿨다운 및 속도 제어
        private float _lastScratchTime = -1f;
        private int _scratchClipIndex = 0;

        public int ShutterPlayCount { get; private set; } = 0;
        public int PinningPlayCount { get; private set; } = 0;
        public int ScratchPlayCount { get; private set; } = 0;
        public int TrashPlayCount { get; private set; } = 0;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            SetupAudioSources();
            GenerateAllClips();
        }

        private void SetupAudioSources()
        {
            AudioSource[] sources = GetComponents<AudioSource>();
            if (sources.Length >= 2)
            {
                _sfxSource = sources[0];
                _scratchSource = sources[1];
            }
            else
            {
                if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
                if (_scratchSource == null) _scratchSource = gameObject.AddComponent<AudioSource>();
            }

            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f; // 2D 선명한 사운드
            _sfxSource.volume = 1f;

            _scratchSource.playOnAwake = false;
            _scratchSource.spatialBlend = 0f;
            _scratchSource.volume = 0.90f;
        }

        private void GenerateAllClips()
        {
            // 1. 진짜 카메라 셔터 오디오 리소스 우선 로드 (24-bit 44.1kHz 실제 셔터 사운드)
            _shutterClip = Resources.Load<AudioClip>("Audio/Camera_shutter");
            if (_shutterClip == null)
            {
                _shutterClip = CreateShutterAudioClip();
            }
            else
            {
                Debug.Log("[ProceduralAudioSystem] 실제 카메라 셔터 오디오(Audio/Camera_shutter) 로드 완료!");
            }

            // 2. 벽면 폴라로이드 부착/황동 압정 사운드
            if (_pinningClip == null) _pinningClip = CreatePinningAudioClip();

            // 3. 사진 폐기 및 잉크 전체 삭제(C) 시 재생할 휴지통/종이 구김 사운드
            _trashClip = Resources.Load<AudioClip>("Audio/Paper_trash");
            if (_trashClip == null)
            {
                _trashClip = CreateTrashAudioClip();
            }
            else
            {
                Debug.Log("[ProceduralAudioSystem] 실제 종이 휴지통 사운드(Audio/Paper_trash) 로드 완료!");
            }

            // 4. 진짜 사각거리는 펜 종이 마찰 사운드 (4종 다형성 오디오 리소스 로드)
            if (_scratchClips == null || _scratchClips.Length == 0)
            {
                _scratchClips = new AudioClip[4];
                for (int i = 0; i < _scratchClips.Length; i++)
                {
                    _scratchClips[i] = Resources.Load<AudioClip>($"Audio/Pen_scratch_{i}");
                    if (_scratchClips[i] == null)
                    {
                        _scratchClips[i] = CreatePenScratchAudioClip(i);
                    }
                    else
                    {
                        Debug.Log($"[ProceduralAudioSystem] 실제 펜 사각사각 오디오(Audio/Pen_scratch_{i}) 로드 완료!");
                    }
                }
            }

            // 5. 지우개 마찰음
            if (_eraserClips == null || _eraserClips.Length == 0)
            {
                _eraserClips = new AudioClip[3];
                for (int i = 0; i < _eraserClips.Length; i++)
                {
                    _eraserClips[i] = CreateEraserScratchAudioClip(i);
                }
            }
        }

        // =========================================================================
        // 1. 카메라 셔터 소리 ("찰칵!")
        // 미러 젖힘(0.00s~0.04s) + 셔터막 주행(0.04s~0.12s) + 블레이드 닫힘/래치 체결(0.10s~0.25s)
        // =========================================================================
        private AudioClip CreateShutterAudioClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.32f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float s = 0f;

                // 1단계: 미러 젖힘 및 초기 금속 클릭 (0.00s ~ 0.05s) - 찰!
                if (t < 0.05f)
                {
                    float env1 = Mathf.Exp(-t * 130f);
                    float click1 = Mathf.Sin(2f * Mathf.PI * 3400f * t) * 0.65f;
                    float thud1 = Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.55f;
                    float noise1 = (UnityEngine.Random.value * 2f - 1f) * 0.45f;
                    s += (click1 + thud1 + noise1) * env1;
                }

                // 2단계: 셔터막 고속 주행 마찰음 (0.03s ~ 0.14s)
                if (t >= 0.03f && t < 0.15f)
                {
                    float tCurtain = t - 0.03f;
                    float envCurtain = Mathf.Sin(tCurtain / 0.12f * Mathf.PI) * 0.40f;
                    float curtainNoise = (UnityEngine.Random.value * 2f - 1f) * 0.45f;
                    s += curtainNoise * envCurtain;
                }

                // 3단계: 셔터 블레이드 닫힘 및 스프링 래치 스냅 (0.09s ~ 0.20s) - 칵!
                if (t >= 0.09f && t < 0.22f)
                {
                    float t2 = t - 0.09f;
                    float env2 = Mathf.Exp(-t2 * 95f);
                    float click2 = Mathf.Sin(2f * Mathf.PI * 2700f * t2) * 0.85f;
                    float thud2 = Mathf.Sin(2f * Mathf.PI * 260f * t2) * 0.60f;
                    float noise2 = (UnityEngine.Random.value * 2f - 1f) * 0.50f;
                    s += (click2 + thud2 + noise2) * env2;
                }

                // 4단계: 톱니 기어 감김 잔향 (0.19s ~ 0.31f) - 틱
                if (t >= 0.19f && t < 0.31f)
                {
                    float t3 = t - 0.19f;
                    float env3 = Mathf.Exp(-t3 * 45f);
                    float gearTick = Mathf.Sin(2f * Mathf.PI * 4100f * t3) * 0.30f;
                    s += gearTick * env3;
                }

                samples[i] = Mathf.Clamp(s * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Procedural_CameraShutter", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // =========================================================================
        // 2. 벽면 폴라로이드 부착/황동 압정 소리 ("탁! / 콕!")
        // 황동 핀의 종이 관통 고음 탭 + 나무 벽면 안착 저음 임팩트 + 종이 밀착 사운드
        // =========================================================================
        private AudioClip CreatePinningAudioClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.18f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;

                // 1. 황동 핀 관통 금속 탭 (2900Hz, 4100Hz 초고속 감쇄)
                float envTap = Mathf.Exp(-t * 240f);
                float metalTap = (Mathf.Sin(2f * Mathf.PI * 2900f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 4100f * t) * 0.35f);

                // 2. 나무 벽면 단단한 타격감 (220Hz, 140Hz 감쇄)
                float envThud = Mathf.Exp(-t * 65f);
                float woodThud = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.75f + Mathf.Sin(2f * Mathf.PI * 135f * t) * 0.45f;

                // 3. 사진 종이 압착 마찰음
                float envPaper = Mathf.Exp(-t * 90f);
                float paperNoise = (UnityEngine.Random.value * 2f - 1f) * 0.35f;

                float s = (metalTap * envTap) + (woodThud * envThud) + (paperNoise * envPaper);
                samples[i] = Mathf.Clamp(s * 0.90f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Procedural_PolaroidPinning", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // =========================================================================
        // 3. 만년필 종이 마찰 필기 소리 ("사각사각!")
        // 펜촉(Metal Nib)이 요철 있는 종이 섬유(Cellulose Fibers)를 긁는 순수 물리적 대역필터링 마찰음
        // (전자적인 단일 사인파/휘슬음을 완전히 배제하고, 섬유 걸림 미세 트랜지언트와 2폴 대역필터 적용)
        // =========================================================================
        private AudioClip CreatePenScratchAudioClip(int variation)
        {
            const int sampleRate = 44100;
            float duration = 0.055f + (variation * 0.020f); // 55ms ~ 115ms 실제 필기 획 길이
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            // 획 유형별 종이 거칠기 및 펜촉 공진 중심 주파수
            float f1 = 2500f + (variation * 250f);
            float f2 = 4200f - (variation * 180f);

            // 2-폴 대역통과 필터 (Formant 1: 종이 요철 몸통 사운드)
            float w1 = 2f * Mathf.PI * f1 / sampleRate;
            float r1 = 1f - (f1 / 2.8f * Mathf.PI / sampleRate);
            float a1_1 = 2f * r1 * Mathf.Cos(w1);
            float a2_1 = - (r1 * r1);
            float b0_1 = (1f - r1) * Mathf.Sqrt(1f - 2f * r1 * Mathf.Cos(2f * w1) + r1 * r1);

            // 2-폴 대역통과 필터 (Formant 2: 펜촉 날끝 마찰 에지)
            float w2 = 2f * Mathf.PI * f2 / sampleRate;
            float r2 = 1f - (f2 / 3.2f * Mathf.PI / sampleRate);
            float a1_2 = 2f * r2 * Mathf.Cos(w2);
            float a2_2 = - (r2 * r2);
            float b0_2 = (1f - r2) * Mathf.Sqrt(1f - 2f * r2 * Mathf.Cos(2f * w2) + r2 * r2);

            float y1_1 = 0f, y1_2 = 0f;
            float y2_1 = 0f, y2_2 = 0f;

            // 900Hz 하이패스 필터 상태 (초저역 먹먹함 제거)
            float hp_in_prev = 0f, hp_out_prev = 0f;
            float hp_rc = 1f / (2f * Mathf.PI * 900f);
            float hp_dt = 1f / sampleRate;
            float hp_alpha = hp_rc / (hp_rc + hp_dt);

            int spikeInterval = Mathf.Max(60, 110 - (variation * 15));

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;

                // 1. 순수 화이트 노이즈
                float white = UnityEngine.Random.value * 2f - 1f;

                // 2. 종이 섬유 걸림(Stick-slip) 미세 충격 스파이크 (사각거리는 알갱이 질감)
                if ((i % spikeInterval) < 3)
                {
                    white += (UnityEngine.Random.value * 2f - 1f) * 1.6f;
                }

                // 3. 900Hz 고역 통과 필터링
                float hp_out = hp_alpha * (hp_out_prev + white - hp_in_prev);
                hp_in_prev = white;
                hp_out_prev = hp_out;

                // 4. Formant 1 필터링
                float out1 = b0_1 * hp_out + a1_1 * y1_1 + a2_1 * y1_2;
                y1_2 = y1_1;
                y1_1 = out1;

                // 5. Formant 2 필터링
                float out2 = b0_2 * hp_out + a1_2 * y2_1 + a2_2 * y2_2;
                y2_2 = y2_1;
                y2_1 = out2;

                // 6. 공기층 초고역 마찰
                float air = hp_out * 0.22f;

                // 7. 포락선 (빠른 어택 6ms, 미세 떨림, 자연스러운 감쇄)
                float env = 1f;
                int attackSamples = (int)(sampleRate * 0.006f);
                int decaySamples = (int)(sampleRate * 0.022f);
                if (i < attackSamples)
                {
                    env = Mathf.Sin(((float)i / attackSamples) * (Mathf.PI * 0.5f));
                }
                else if (i > (totalSamples - decaySamples))
                {
                    float dProg = (float)(totalSamples - i) / decaySamples;
                    env = Mathf.Sin(dProg * (Mathf.PI * 0.5f));
                }

                float jitter = 1f + ((UnityEngine.Random.value * 2f - 1f) * 0.15f);
                float mixed = (out1 * 0.55f + out2 * 0.45f + air) * env * jitter;

                samples[i] = Mathf.Clamp(mixed * 1.25f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create($"Procedural_PenScratch_{variation}", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // =========================================================================
        // 4. 사진 삭제 / 잉크 전체 삭제(C) 시 재생할 절차적 휴지통/종이 구김 소리 ("바스락!")
        // =========================================================================
        private AudioClip CreateTrashAudioClip()
        {
            const int sampleRate = 44100;
            const float duration = 0.45f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;

                // 1단계: 초기 손에 쥐며 종이 구겨짐 (0.00s ~ 0.15s)
                float crumple1 = 0f;
                if (t < 0.18f)
                {
                    float env1 = Mathf.Exp(-t * 22f);
                    float n1 = (UnityEngine.Random.value * 2f - 1f);
                    // 종이 꺾임 스냅 클릭
                    float snap = (UnityEngine.Random.value > 0.96f) ? (UnityEngine.Random.value * 2f - 1f) * 2.2f : 0f;
                    crumple1 = (n1 * 0.7f + snap) * env1;
                }

                // 2단계: 휴지통 속으로 바스락 떨어지며 안착 (0.10s ~ 0.42s)
                float crumple2 = 0f;
                if (t >= 0.08f)
                {
                    float t2 = t - 0.08f;
                    float env2 = Mathf.Exp(-t2 * 14f) * Mathf.Sin((t2 / 0.35f) * Mathf.PI);
                    float n2 = (UnityEngine.Random.value * 2f - 1f);
                    float lowRustle = Mathf.Sin(2f * Mathf.PI * 180f * t2) * 0.35f;
                    crumple2 = (n2 * 0.65f + lowRustle) * env2;
                }

                float s = (crumple1 + crumple2) * 0.85f;
                samples[i] = Mathf.Clamp(s, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Procedural_PaperTrash", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // =========================================================================
        // 5. 지우개 고무 마찰 소리 ("슥슥!")
        // =========================================================================
        private AudioClip CreateEraserScratchAudioClip(int variation)
        {
            const int sampleRate = 44100;
            float duration = 0.11f + (variation * 0.02f);
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float env = Mathf.Sin(progress * Mathf.PI);

                // 고무 지우개의 뭉툭하고 부드러운 저주파 마찰음
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.40f;
                float friction = Mathf.Sin(2f * Mathf.PI * (480f + variation * 80f) * t) * 0.35f;

                float s = (noise + friction) * env;
                samples[i] = Mathf.Clamp(s * 0.55f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create($"Procedural_EraserScratch_{variation}", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // =========================================================================
        // 재생 API
        // =========================================================================

        /// <summary>
        /// 셔터 촬영 시 찰칵 소리 재생
        /// </summary>
        public static void PlayShutterSound()
        {
            var sys = Instance;
            if (sys == null || sys._sfxSource == null || sys._shutterClip == null) return;

            sys._sfxSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            sys._sfxSource.PlayOneShot(sys._shutterClip, 1.0f);
            sys.ShutterPlayCount++;
            Debug.Log("[ProceduralAudio] 찰칵! 셔터 사운드 재생");
        }

        /// <summary>
        /// 벽면에 폴라로이드 사진 부착 시 탁/콕 소리 재생
        /// </summary>
        public static void PlayPinningSound()
        {
            var sys = Instance;
            if (sys == null || sys._sfxSource == null || sys._pinningClip == null) return;

            sys._sfxSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            sys._sfxSource.PlayOneShot(sys._pinningClip, 0.95f);
            sys.PinningPlayCount++;
            Debug.Log("[ProceduralAudio] 탁! 벽면 폴라로이드 부착 사운드 재생");
        }

        /// <summary>
        /// 사진 삭제 또는 드로잉 전체삭제(C) 시 재생되는 바스락거리는 휴지통 버리기 사운드
        /// </summary>
        public static void PlayTrashSound()
        {
            var sys = Instance;
            if (sys == null || sys._sfxSource == null || sys._trashClip == null) return;

            sys._sfxSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            sys._sfxSource.PlayOneShot(sys._trashClip, 0.95f);
            sys.TrashPlayCount++;
            Debug.Log("[ProceduralAudio] 🗑️ 바스락! 사진/드로잉 휴지통 폐기 사운드 재생");
        }

        /// <summary>
        /// 만년필로 드로잉/글씨 쓸 때 사각사각 마찰음 재생
        /// </summary>
        public static void PlayPenScratchSound(float strokeDistance = 1.0f)
        {
            var sys = Instance;
            if (sys == null || sys._scratchSource == null || sys._scratchClips == null || sys._scratchClips.Length == 0) return;

            // 빠른 필기 시에도 끊김 없이 자연스러운 사각사각 알갱이감 유지 (최소 0.038초 간격)
            if (Time.unscaledTime - sys._lastScratchTime < 0.038f) return;
            sys._lastScratchTime = Time.unscaledTime;

            AudioClip clip = sys._scratchClips[sys._scratchClipIndex % sys._scratchClips.Length];
            sys._scratchClipIndex++;

            float pitch = UnityEngine.Random.Range(0.94f, 1.08f);
            float volume = Mathf.Clamp(0.60f + Mathf.Min(strokeDistance * 0.035f, 0.35f), 0.55f, 0.95f);

            sys._scratchSource.pitch = pitch;
            sys._scratchSource.PlayOneShot(clip, volume);
            sys.ScratchPlayCount++;
        }

        /// <summary>
        /// 지우개로 지울 때 슥슥 마찰음 재생
        /// </summary>
        public static void PlayEraserScratchSound(float strokeDistance = 1.0f)
        {
            var sys = Instance;
            if (sys == null || sys._scratchSource == null || sys._eraserClips == null || sys._eraserClips.Length == 0) return;

            if (Time.unscaledTime - sys._lastScratchTime < 0.075f) return;
            sys._lastScratchTime = Time.unscaledTime;

            AudioClip clip = sys._eraserClips[sys._scratchClipIndex % sys._eraserClips.Length];
            sys._scratchClipIndex++;

            float pitch = UnityEngine.Random.Range(0.90f, 1.08f);
            float volume = Mathf.Clamp(0.50f + Mathf.Min(strokeDistance * 0.02f, 0.30f), 0.45f, 0.85f);

            sys._scratchSource.pitch = pitch;
            sys._scratchSource.PlayOneShot(clip, volume);
            sys.ScratchPlayCount++;
        }
    }
}
