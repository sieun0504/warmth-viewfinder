using UnityEngine;
using UnityEngine.SceneManagement;

namespace WarmthViewfinder.Core
{
    public static class Stage3Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitializeStage3()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "stage3") return;

            Debug.Log("[Stage3Bootstrapper] 3단계(stage3) 포스트 프로세싱 초점 & 블룸 환경 구축 시작");

            // 1. 카메라 뷰파인더 보장
            Camera mainCam = Camera.main;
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

            // 4. 3단계 검증기 보장
            Stage3Validator validator = Object.FindFirstObjectByType<Stage3Validator>();
            if (validator == null)
            {
                GameObject valObj = new GameObject("_Stage3Validator");
                validator = valObj.AddComponent<Stage3Validator>();
            }

            // 이전 단계 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Object.Destroy(v1.gameObject);

            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Object.Destroy(v2.gameObject);

            Debug.Log("[Stage3Bootstrapper] 3단계 부트스트랩 완료");
        }
    }
}
