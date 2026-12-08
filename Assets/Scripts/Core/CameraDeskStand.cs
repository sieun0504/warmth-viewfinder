using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class CameraDeskStand : MonoBehaviour, IInteractable
    {
        [Header("거치대 설정")]
        [SerializeField] private Transform cameraRestAnchor;
        [SerializeField] private GameObject cameraOnDeskVisual;

        public bool IsCameraOnDesk { get; private set; } = true;

        private void Start()
        {
            SetupCameraOnDesk();
        }

        private void SetupCameraOnDesk()
        {
            if (cameraRestAnchor == null)
            {
                Transform existingAnchor = transform.Find("CameraRestAnchor");
                if (existingAnchor != null)
                {
                    cameraRestAnchor = existingAnchor;
                }
                else
                {
                    GameObject anchorObj = new GameObject("CameraRestAnchor");
                    anchorObj.transform.SetParent(transform);
                    anchorObj.transform.localPosition = new Vector3(0, 0.78f, 0);
                    cameraRestAnchor = anchorObj.transform;
                }
            }

            if (cameraOnDeskVisual == null)
            {
                Transform existingVisual = cameraRestAnchor.Find("Prop_CameraBox");
                if (existingVisual != null)
                {
                    cameraOnDeskVisual = existingVisual.gameObject;
                }
                else
                {
                    // SwappablePrefabs 에서 카메라 로드
                    GameObject prefab = Resources.Load<GameObject>("SwappablePrefabs/Prop_CameraBox");
                    if (prefab != null)
                    {
                        cameraOnDeskVisual = Instantiate(prefab, cameraRestAnchor);
                        cameraOnDeskVisual.name = "Prop_CameraBox";
                        cameraOnDeskVisual.transform.localPosition = Vector3.zero;
                        cameraOnDeskVisual.transform.localRotation = Quaternion.Euler(0, -15f, 0);
                    }
                    else
                    {
                        cameraOnDeskVisual = CreateSimpleCameraVisual(cameraRestAnchor);
                    }
                }
            }

            // 책상 위의 카메라 비주얼에는 개별 콜라이더 제거(책상 본체 콜라이더로 일괄 감지)
            Collider[] cols = cameraOnDeskVisual.GetComponentsInChildren<Collider>();
            foreach (var col in cols) Destroy(col);

            SetCameraOnDesk(true);
        }

        private GameObject CreateSimpleCameraVisual(Transform parent)
        {
            GameObject cam = new GameObject("Prop_CameraBox");
            cam.transform.SetParent(parent);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.Euler(0, -15f, 0);

            // 본체
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(cam.transform);
            body.transform.localPosition = new Vector3(0, 0.14f, 0);
            body.transform.localScale = new Vector3(0.35f, 0.25f, 0.3f);
            Destroy(body.GetComponent<Collider>());

            Renderer bRend = body.GetComponent<Renderer>();
            if (bRend != null)
            {
                bRend.material = MaterialShaderHelper.CreateSafeMaterial(
                    "Mat_Camera_Body_Safe",
                    new Color(0.2f, 0.18f, 0.16f, 1.0f),
                    smoothness: 0.45f
                );
            }

            // 렌즈
            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lens.name = "Lens";
            lens.transform.SetParent(cam.transform);
            lens.transform.localPosition = new Vector3(0, 0.14f, 0.18f);
            lens.transform.localRotation = Quaternion.Euler(90, 0, 0);
            lens.transform.localScale = new Vector3(0.18f, 0.08f, 0.18f);
            Destroy(lens.GetComponent<Collider>());

            Renderer lRend = lens.GetComponent<Renderer>();
            if (lRend != null)
            {
                lRend.material = MaterialShaderHelper.CreateSafeMaterial(
                    "Mat_Camera_Lens_Safe",
                    new Color(0.75f, 0.62f, 0.38f, 1.0f),
                    smoothness: 0.85f,
                    metallic: 0.8f
                );
            }

            return cam;
        }

        public string GetInteractionPrompt()
        {
            // 책상에 카메라가 있으면 -> 들기 안내
            // 책상에 카메라가 없고 플레이어가 들고 있으면 -> 내려놓기 안내
            CameraViewfinder viewfinder = Camera.main != null ? Camera.main.GetComponent<CameraViewfinder>() : null;
            bool playerHasCamera = (viewfinder != null && viewfinder.HasCamera);

            if (IsCameraOnDesk)
            {
                return "[E] 카메라 들기";
            }
            else if (playerHasCamera)
            {
                return "[E] 카메라 내려놓기";
            }

            return string.Empty;
        }

        public void Interact()
        {
            CameraViewfinder viewfinder = Camera.main != null ? Camera.main.GetComponent<CameraViewfinder>() : null;
            bool playerHasCamera = (viewfinder != null && viewfinder.HasCamera);

            if (IsCameraOnDesk)
            {
                // 책상에서 카메라 집어 들기
                SetCameraOnDesk(false);
                GameEvents.RaiseCameraEquipped(true);
                Debug.Log("[CameraDeskStand] 책상에서 카메라를 집어 들었습니다.");
            }
            else if (playerHasCamera)
            {
                // 책상 위에 카메라 다시 내려놓기
                SetCameraOnDesk(true);
                GameEvents.RaiseCameraEquipped(false);
                Debug.Log("[CameraDeskStand] 책상 위에 카메라를 다시 가지런히 내려놓았습니다.");
            }
        }

        public void SetCameraOnDesk(bool onDesk)
        {
            IsCameraOnDesk = onDesk;
            if (cameraOnDeskVisual != null)
            {
                cameraOnDeskVisual.SetActive(onDesk);
            }
        }
    }
}
