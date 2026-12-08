using UnityEngine;
using UnityEngine.SceneManagement;

namespace WarmthViewfinder.Core
{
    public static class Stage8Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitializeStage8()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "stage8") return;

            Debug.Log("[Stage8Bootstrapper] 8단계(stage8) 오디오 피드백(찰칵/벽부착/사각사각) 및 아카이빙 부트스트랩 시작");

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

            // 4. 대장간 3대 온기 스팟 보장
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

            // 6. PermanentLightingSystem 보장
            PermanentLightingSystem lightingSystem = Object.FindFirstObjectByType<PermanentLightingSystem>();
            if (lightingSystem == null)
            {
                if (mainCam != null)
                {
                    lightingSystem = mainCam.gameObject.AddComponent<PermanentLightingSystem>();
                }
                else
                {
                    GameObject lightObj = new GameObject("_PermanentLightingSystem");
                    lightingSystem = lightObj.AddComponent<PermanentLightingSystem>();
                }
            }
            lightingSystem.RefreshSpots();

            // 7. ScreenCaptureArchiver 보장 (다중 사진 스택 관리)
            ScreenCaptureArchiver archiver = Object.FindFirstObjectByType<ScreenCaptureArchiver>();
            if (archiver == null)
            {
                if (mainCam != null)
                {
                    archiver = mainCam.gameObject.AddComponent<ScreenCaptureArchiver>();
                }
                else
                {
                    GameObject arcObj = new GameObject("_ScreenCaptureArchiver");
                    archiver = arcObj.AddComponent<ScreenCaptureArchiver>();
                }
            }
            archiver.RefreshExistingPhotos();

            // 8. ProceduralAudioSystem 보장 (찰칵 / 부착 / 사각사각 사운드 합성)
            ProceduralAudioSystem audioSys = Object.FindFirstObjectByType<ProceduralAudioSystem>();
            if (audioSys == null)
            {
                GameObject audioObj = new GameObject("_ProceduralAudioSystem");
                audioSys = audioObj.AddComponent<ProceduralAudioSystem>();
            }

            // 9. 대장간 외벽 및 기억의 벽 (ArchiveWall) 보장
            ArchiveWall.EnsureWorkshopEnclosureWalls();
            EnsureMemoryArchiveWall();

            // 10. 8단계 검증기 보장
            Stage8Validator validator = Object.FindFirstObjectByType<Stage8Validator>();
            if (validator == null)
            {
                GameObject valObj = new GameObject("_Stage8Validator");
                validator = valObj.AddComponent<Stage8Validator>();
            }

            // 이전 단계 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Object.Destroy(v1.gameObject);
            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Object.Destroy(v2.gameObject);
            Stage3Validator v3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (v3 != null) Object.Destroy(v3.gameObject);
            Stage4Validator v4 = Object.FindFirstObjectByType<Stage4Validator>();
            if (v4 != null) Object.Destroy(v4.gameObject);
            Stage5Validator v5 = Object.FindFirstObjectByType<Stage5Validator>();
            if (v5 != null) Object.Destroy(v5.gameObject);
            Stage6Validator v6 = Object.FindFirstObjectByType<Stage6Validator>();
            if (v6 != null) Object.Destroy(v6.gameObject);
            Stage7Validator v7 = Object.FindFirstObjectByType<Stage7Validator>();
            if (v7 != null) Object.Destroy(v7.gameObject);

            Debug.Log("[Stage8Bootstrapper] 8단계(stage8) 부트스트랩 완료");
        }

        public static GameObject EnsureMemoryArchiveWall()
        {
            ArchiveWall existing = Object.FindFirstObjectByType<ArchiveWall>();
            if (existing != null) return existing.gameObject;

            // 대장간 남측 벽면 위치 (0, 1.6f, -3.8f)
            return ArchiveWall.CreateMemoryArchiveWall(new Vector3(0, 1.6f, -3.8f), Quaternion.identity);
        }
    }
}
