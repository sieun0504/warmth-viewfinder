using UnityEngine;
using UnityEngine.SceneManagement;

namespace WarmthViewfinder.Core
{
    public static class Stage4Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitializeStage4()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "stage4") return;

            Debug.Log("[Stage4Bootstrapper] 4단계(stage4) 온기 아지랑이 시스템 부트스트랩 시작");

            Camera mainCam = Camera.main;

            // 1. 카메라 뷰파인더 보장
            if (mainCam != null && mainCam.GetComponent<CameraViewfinder>() == null)
            {
                mainCam.gameObject.AddComponent<CameraViewfinder>();
            }

            // 2. 포스트 프로세싱 컨트롤러 보장
            PostProcessingController ppController = Object.FindFirstObjectByType<PostProcessingController>();
            if (ppController == null)
            {
                if (mainCam != null)
                {
                    ppController = mainCam.gameObject.AddComponent<PostProcessingController>();
                }
                else
                {
                    GameObject ppObj = new GameObject("_PostProcessingController");
                    ppController = ppObj.AddComponent<PostProcessingController>();
                }
            }

            // 3. 대장간 책상 & 카메라 거치대 보장
            CameraDeskStand deskStand = Object.FindFirstObjectByType<CameraDeskStand>(FindObjectsInactive.Include);
            if (deskStand == null)
            {
                Stage2Bootstrapper.SpawnWorkbenchWithCameraInWorld();
            }

            // 4. 대장간 3대 온기 스팟(화로, 모루, 흔들의자) 보장
            WarmthHazeSystem.SpawnForgeWarmthSpots();

            // 5. WarmthHazeSystem 보장
            WarmthHazeSystem hazeSystem = Object.FindFirstObjectByType<WarmthHazeSystem>();
            if (hazeSystem == null)
            {
                if (mainCam != null)
                {
                    hazeSystem = mainCam.gameObject.AddComponent<WarmthHazeSystem>();
                }
                else
                {
                    GameObject hazeObj = new GameObject("_WarmthHazeSystem");
                    hazeSystem = hazeObj.AddComponent<WarmthHazeSystem>();
                }
            }
            hazeSystem.RefreshAllSpots();

            // 6. 4단계 검증기 보장
            Stage4Validator validator = Object.FindFirstObjectByType<Stage4Validator>();
            if (validator == null)
            {
                GameObject valObj = new GameObject("_Stage4Validator");
                validator = valObj.AddComponent<Stage4Validator>();
            }

            // 이전 단계 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Object.Destroy(v1.gameObject);

            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Object.Destroy(v2.gameObject);

            Stage3Validator v3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (v3 != null) Object.Destroy(v3.gameObject);

            Debug.Log("[Stage4Bootstrapper] 4단계 부트스트랩 완료");
        }
    }
}
