using UnityEngine;

namespace WarmthViewfinder.Core
{
    public static class Stage1Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitializeStage1()
        {
            Debug.Log("[Stage1Bootstrapper] 1단계 코드-퍼스트 환경 자동 구축 시작");

            // 1. 환경 기본 지형 생성 (씬에 콜라이더 바닥이 없을 시)
            EnsureGroundEnvironment();

            // 2. 조명 보장
            EnsureEnvironmentLighting();

            // 3. 플레이어 컨트롤러 보장
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                GameObject playerObj = new GameObject("_PlayerController");
                playerObj.transform.position = new Vector3(0, 1.0f, 0);
                player = playerObj.AddComponent<PlayerController>();
                Debug.Log("[Stage1Bootstrapper] PlayerController 자동 스폰 완료");
            }

            // 4. 피드백 루프 자동 검증기 바인딩 (stage1 씬인 경우에만 생성)
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName == "stage1" || string.IsNullOrEmpty(sceneName))
            {
                Stage1Validator validator = Object.FindFirstObjectByType<Stage1Validator>();
                if (validator == null)
                {
                    GameObject validatorObj = new GameObject("_Stage1Validator");
                    validator = validatorObj.AddComponent<Stage1Validator>();
                }
            }

            Debug.Log("[Stage1Bootstrapper] 1단계 환경 보장 완료");
        }

        private static void EnsureGroundEnvironment()
        {
            // 바닥 콜라이더 탐색
            Collider[] colliders = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            bool hasGround = false;
            foreach (var col in colliders)
            {
                if (col.bounds.min.y <= 0.1f && col.bounds.size.x > 3f)
                {
                    hasGround = true;
                    break;
                }
            }

            if (!hasGround)
            {
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Auto_Ground_Plane";
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(3f, 1f, 3f); // 30m x 30m

                Renderer rend = ground.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.material = MaterialShaderHelper.CreateSafeMaterial(
                        "Mat_Forge_Floor",
                        new Color(0.18f, 0.17f, 0.16f, 1.0f),
                        smoothness: 0.15f
                    );
                }
                Debug.Log("[Stage1Bootstrapper] 테스트용 바닥 평면(30x30m) 자동 생성");
            }
        }

        private static void EnsureEnvironmentLighting()
        {
            Light existingLight = Object.FindFirstObjectByType<Light>();
            if (existingLight == null)
            {
                GameObject lightObj = new GameObject("Auto_DirectionalLight");
                Light dirLight = lightObj.AddComponent<Light>();
                dirLight.type = LightType.Directional;
                dirLight.color = new Color(1.0f, 0.95f, 0.85f);
                dirLight.intensity = 1.2f;
                lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                Debug.Log("[Stage1Bootstrapper] 디렉셔널 라이트 자동 생성");
            }
        }
    }
}
