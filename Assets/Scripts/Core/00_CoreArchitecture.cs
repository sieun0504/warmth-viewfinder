using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WarmthViewfinder.Core
{
    // =========================================================================
    // 1. 상태 열거형
    // =========================================================================
    public enum PlayerStateType
    {
        Exploring,  // 일반 1인칭 이동 및 주변 탐색
        Aiming      // 뷰파인더(카메라) 조준 상태
    }

    // =========================================================================
    // 2. 중앙 이벤트 버스 (GameEvents)
    // =========================================================================
    public static class GameEvents
    {
        public static event Action<PlayerStateType> OnPlayerStateChanged;
        public static event Action<bool> OnCameraEquipped;
        public static event Action OnShutterPressed;
        public static event Action<int> OnSpotLightFixed;
        public static event Action<Texture2D> OnPolaroidCaptured;
        public static event Action<bool> OnHazeToggled;
        public static event Action OnIntroCompleted;

        public static bool IsIntroBlockingInput { get; private set; } = false;
        public static int IntroEndedFrame { get; private set; } = -1;

        public static void SetIntroBlockingInput(bool blocking)
        {
            if (IsIntroBlockingInput && !blocking)
            {
                IntroEndedFrame = Time.frameCount;
            }
            IsIntroBlockingInput = blocking;
        }

        public static bool IsIntroBlockingOrJustEnded()
        {
            return IsIntroBlockingInput || Time.frameCount == IntroEndedFrame;
        }

        public static void RaiseIntroCompleted()
        {
            OnIntroCompleted?.Invoke();
        }

        public static void RaisePlayerStateChanged(PlayerStateType state)
        {
            OnPlayerStateChanged?.Invoke(state);
        }

        public static void RaiseCameraEquipped(bool equipped)
        {
            OnCameraEquipped?.Invoke(equipped);
        }

        public static void RaiseShutterPressed()
        {
            OnShutterPressed?.Invoke();
        }

        public static void RaiseSpotLightFixed(int spotId)
        {
            OnSpotLightFixed?.Invoke(spotId);
        }

        public static void RaisePolaroidCaptured(Texture2D tex)
        {
            OnPolaroidCaptured?.Invoke(tex);
        }

        public static void RaiseHazeToggled(bool active)
        {
            OnHazeToggled?.Invoke(active);
        }
    }

    // =========================================================================
    // 3. 공통 인터페이스
    // =========================================================================
    public interface IInteractable
    {
        void Interact();
        string GetInteractionPrompt();
    }

    public interface ISpotTarget
    {
        int SpotId { get; }
        bool IsTargeted { get; set; }
        Vector3 Position { get; }
        string SpotName { get; }
    }

    // =========================================================================
    // 4. 머티리얼 & 셰이더 호환성 헬퍼 (HDRP / URP 머티리얼 깨짐 방지)
    // =========================================================================
    public static class MaterialShaderHelper
    {
        public static Shader GetSafeLitShader()
        {
            // 1) HDRP Lit 검사
            RenderPipelineAsset currentRp = GraphicsSettings.currentRenderPipeline;
            string rpType = currentRp != null ? currentRp.GetType().Name : string.Empty;

            Shader s = null;
            if (rpType.Contains("HighDefinition") || rpType.Contains("HDRP"))
            {
                s = Shader.Find("HDRP/Lit");
            }
            else if (rpType.Contains("Universal") || rpType.Contains("URP"))
            {
                s = Shader.Find("Universal Render Pipeline/Lit");
            }

            // Fallback 검색
            if (s == null) s = Shader.Find("HDRP/Lit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Unlit/Color");
            if (s == null) s = Shader.Find("Sprites/Default");

            return s;
        }

        public static Material CreateSafeMaterial(string matName, Color color, float smoothness = 0.5f, float metallic = 0.0f)
        {
            Shader shader = GetSafeLitShader();
            Material mat = new Material(shader)
            {
                name = matName
            };

            // 프로퍼티 세팅 (HDRP, URP, Standard의 다양한 프로퍼티 키 호환)
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            return mat;
        }

        public static Material CreateSafeParticleMaterial(string matName, Color color)
        {
            Shader shader = Shader.Find("HDRP/ParticlesUnlit");
            if (shader == null) shader = Shader.Find("HDRP/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = GetSafeLitShader();

            Material mat = new Material(shader)
            {
                name = matName
            };

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", color * 2.0f);

            return mat;
        }

        public static Material CreateSafePhotoMaterial(string matName, Texture tex)
        {
            Shader shader = Shader.Find("HDRP/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Texture");
            if (shader == null) shader = GetSafeLitShader();

            Material mat = new Material(shader)
            {
                name = matName
            };

            // 양면 렌더링 활성화 (컬링 방지)
            if (mat.HasProperty("_CullMode")) mat.SetFloat("_CullMode", 0f);
            if (mat.HasProperty("_OpaqueCullMode")) mat.SetInt("_OpaqueCullMode", 0);
            if (mat.HasProperty("_TransparentCullMode")) mat.SetInt("_TransparentCullMode", 0);

            // 1. HDRP/Unlit 전용 프로퍼티 바인딩 (핵심: _UnlitColorMap)
            if (mat.HasProperty("_UnlitColorMap")) mat.SetTexture("_UnlitColorMap", tex);
            if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", Color.white);

            // 2. HDRP/Lit & URP & Legacy 폴백 바인딩
            if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", tex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            try
            {
                mat.mainTexture = tex;
            }
            catch {}

            return mat;
        }

        public static Material CreateSafeTransparentMaterial(string matName, Texture tex)
        {
            // HDRP 환경에서는 HDRP/Unlit 또는 Sprites/Default
            Shader shader = Shader.Find("HDRP/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = GetSafeLitShader();

            Material mat = new Material(shader)
            {
                name = matName,
                renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent
            };

            // 양면 렌더링 활성화
            if (mat.HasProperty("_CullMode")) mat.SetFloat("_CullMode", 0f);
            if (mat.HasProperty("_TransparentCullMode")) mat.SetInt("_TransparentCullMode", 0);

            // 투명 블렌딩 세팅
            if (mat.HasProperty("_SurfaceType")) mat.SetFloat("_SurfaceType", 1f); // Transparent
            if (mat.HasProperty("_BlendMode")) mat.SetFloat("_BlendMode", 0f); // Alpha blend
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_AlphaSrcBlend")) mat.SetInt("_AlphaSrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_AlphaDstBlend")) mat.SetInt("_AlphaDstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_TransparentZWrite")) mat.SetFloat("_TransparentZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");

            // HDRP/Unlit
            if (mat.HasProperty("_UnlitColorMap")) mat.SetTexture("_UnlitColorMap", tex);
            if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", Color.white);

            // URP & Standard 폴백
            if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", tex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            try
            {
                mat.mainTexture = tex;
            }
            catch {}

            return mat;
        }
    }
}
