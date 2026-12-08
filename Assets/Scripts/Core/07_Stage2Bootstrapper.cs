using UnityEngine;
using UnityEngine.SceneManagement;

namespace WarmthViewfinder.Core
{
    public static class Stage2Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void InitializeStage2()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName != "stage2") return;

            Debug.Log("[Stage2Bootstrapper] 2단계(stage2) 대장간 책상 및 뷰파인더 구축 시작");

            // 1. 카메라 뷰파인더 컴포넌트 보장
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.GetComponent<CameraViewfinder>() == null)
            {
                mainCam.gameObject.AddComponent<CameraViewfinder>();
            }

            // 2. 대장간 책상 & 카메라 거치대(CameraDeskStand) 보장
            CameraDeskStand deskStand = Object.FindFirstObjectByType<CameraDeskStand>(FindObjectsInactive.Include);
            if (deskStand == null)
            {
                SpawnWorkbenchWithCameraInWorld();
            }

            // 3. 2단계 검증기 보장
            Stage2Validator validator = Object.FindFirstObjectByType<Stage2Validator>();
            if (validator == null)
            {
                GameObject valObj = new GameObject("_Stage2Validator");
                validator = valObj.AddComponent<Stage2Validator>();
            }

            // 1단계 검증기 중복 방지
            Stage1Validator oldVal = Object.FindFirstObjectByType<Stage1Validator>();
            if (oldVal != null) Object.Destroy(oldVal);

            Debug.Log("[Stage2Bootstrapper] 2단계 부트스트랩 완료");
        }

        public static GameObject SpawnWorkbenchWithCameraInWorld()
        {
            Vector3 spawnPos = new Vector3(0.0f, 0.0f, 2.6f);

            GameObject workbench = new GameObject("Prop_Workbench");
            workbench.transform.position = spawnPos;
            workbench.transform.rotation = Quaternion.Euler(0, 0, 0);

            // 상판 (Tabletop)
            GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name = "Tabletop";
            top.transform.SetParent(workbench.transform);
            top.transform.localPosition = new Vector3(0, 0.72f, 0);
            top.transform.localScale = new Vector3(1.4f, 0.08f, 0.8f);
            Object.Destroy(top.GetComponent<Collider>());

            Renderer topRend = top.GetComponent<Renderer>();
            if (topRend != null)
            {
                topRend.material = MaterialShaderHelper.CreateSafeMaterial(
                    "Mat_Workbench_Wood",
                    new Color(0.24f, 0.17f, 0.12f, 1.0f),
                    smoothness: 0.3f
                );
            }

            // 4개 다리 (Legs)
            CreateLeg(workbench.transform, new Vector3(-0.6f, 0.34f, -0.32f));
            CreateLeg(workbench.transform, new Vector3(0.6f, 0.34f, -0.32f));
            CreateLeg(workbench.transform, new Vector3(-0.6f, 0.34f, 0.32f));
            CreateLeg(workbench.transform, new Vector3(0.6f, 0.34f, 0.32f));

            // 책상 상호작용 콜라이더
            BoxCollider col = workbench.AddComponent<BoxCollider>();
            col.size = new Vector3(1.5f, 0.9f, 0.9f);
            col.center = new Vector3(0, 0.45f, 0);

            // 카메라 거치 앵커
            GameObject anchor = new GameObject("CameraRestAnchor");
            anchor.transform.SetParent(workbench.transform);
            anchor.transform.localPosition = new Vector3(0, 0.76f, 0);

            // 거치대 스크립트 부착
            workbench.AddComponent<CameraDeskStand>();

            Debug.Log("[Stage2Bootstrapper] 대장간 책상(Prop_Workbench) 및 카메라 거치대 스폰 완료");
            return workbench;
        }

        private static void CreateLeg(Transform parent, Vector3 localPos)
        {
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = "Leg";
            leg.transform.SetParent(parent);
            leg.transform.localPosition = localPos;
            leg.transform.localScale = new Vector3(0.08f, 0.68f, 0.08f);
            Object.Destroy(leg.GetComponent<Collider>());

            Renderer rend = leg.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = MaterialShaderHelper.CreateSafeMaterial(
                    "Mat_Workbench_Iron",
                    new Color(0.12f, 0.12f, 0.13f, 1.0f),
                    smoothness: 0.5f,
                    metallic: 0.7f
                );
            }
        }
    }
}
