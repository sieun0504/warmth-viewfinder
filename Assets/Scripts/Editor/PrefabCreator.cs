using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WarmthViewfinder.Core;

namespace WarmthViewfinder.EditorScripts
{
    [InitializeOnLoad]
    public static class PrefabCreator
    {
        private const string PrefabDir = "Assets/Resources/SwappablePrefabs";
        private const string MaterialDir = "Assets/Materials/HDRP";

        static PrefabCreator()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists($"{PrefabDir}/Player_Rig.prefab"))
                {
                    GenerateAllPrefabs();
                }
            };
        }

        [MenuItem("WarmthViewfinder/Generate Swappable Prefabs (전체)", false, 10)]
        public static void GenerateAllPrefabs()
        {
            EnsureDirectories();
            CreatePlayerRigPrefab();
            CreateCameraBoxPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PrefabCreator] SwappablePrefabs 생성 완료!");
        }

        private static void EnsureDirectories()
        {
            if (!Directory.Exists(PrefabDir))
            {
                Directory.CreateDirectory(PrefabDir);
            }
            if (!Directory.Exists(MaterialDir))
            {
                Directory.CreateDirectory(MaterialDir);
            }
            AssetDatabase.Refresh();
        }

        private static Material GetOrCreateSafeMaterial(string matName, Color color, float smoothness = 0.5f, float metallic = 0.0f)
        {
            EnsureDirectories();
            string matPath = $"{MaterialDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = MaterialShaderHelper.GetSafeLitShader();
                mat = new Material(shader) { name = matName };

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }

        private static void CreatePlayerRigPrefab()
        {
            string prefabPath = $"{PrefabDir}/Player_Rig.prefab";

            GameObject root = new GameObject("Player_Rig");

            // 1. 몸통 (Capsule)
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0, 0.9f, 0);
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            Object.DestroyImmediate(body.GetComponent<Collider>());

            Material bodyMat = GetOrCreateSafeMaterial("Mat_Player_Coat", new Color(0.22f, 0.28f, 0.36f, 1.0f), 0.3f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            // 2. 머리 (Sphere)
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform);
            head.transform.localPosition = new Vector3(0, 1.65f, 0);
            head.transform.localScale = new Vector3(0.35f, 0.4f, 0.35f);
            Object.DestroyImmediate(head.GetComponent<Collider>());

            Material skinMat = GetOrCreateSafeMaterial("Mat_Player_Skin", new Color(0.85f, 0.72f, 0.62f, 1.0f), 0.2f);
            head.GetComponent<Renderer>().sharedMaterial = skinMat;

            // 3. 뷰파인더 카메라 거치대 / 앵커
            GameObject cameraPivot = new GameObject("CameraPivotAnchor");
            cameraPivot.transform.SetParent(root.transform);
            cameraPivot.transform.localPosition = new Vector3(0, 1.62f, 0.2f);

            // 프리팹 에셋 저장
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"[PrefabCreator] 저장 완료: {prefabPath}");
        }

        private static void CreateCameraBoxPrefab()
        {
            string prefabPath = $"{PrefabDir}/Prop_CameraBox.prefab";

            GameObject root = new GameObject("Prop_CameraBox");
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.5f, 0.45f, 0.5f);
            col.center = new Vector3(0, 0.2f, 0);

            root.AddComponent<CameraPickupItem>();

            // 본체 (Cube)
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0, 0.18f, 0);
            body.transform.localScale = new Vector3(0.4f, 0.3f, 0.35f);
            Object.DestroyImmediate(body.GetComponent<Collider>());

            Material bodyMat = GetOrCreateSafeMaterial("Mat_Camera_Body", new Color(0.18f, 0.16f, 0.15f, 1.0f), 0.45f, 0.2f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;

            // 렌즈 (Cylinder)
            GameObject lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lens.name = "Lens";
            lens.transform.SetParent(root.transform);
            lens.transform.localPosition = new Vector3(0, 0.18f, 0.2f);
            lens.transform.localRotation = Quaternion.Euler(90, 0, 0);
            lens.transform.localScale = new Vector3(0.2f, 0.1f, 0.2f);
            Object.DestroyImmediate(lens.GetComponent<Collider>());

            Material lensMat = GetOrCreateSafeMaterial("Mat_Camera_Lens", new Color(0.75f, 0.62f, 0.38f, 1.0f), 0.85f, 0.8f);
            lens.GetComponent<Renderer>().sharedMaterial = lensMat;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            Debug.Log($"[PrefabCreator] 카메라 박스 프리팹 저장 완료: {prefabPath}");
        }
    }
}
