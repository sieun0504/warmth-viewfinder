using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WarmthViewfinder.Core;

namespace WarmthViewfinder.EditorScripts
{
    [InitializeOnLoad]
    public static class SceneSetupHelper
    {
        static SceneSetupHelper()
        {
            EditorApplication.delayCall += () =>
            {
                if (!Application.isPlaying)
                {
                    EnsureMixamoAnimationsConfigured();
                    AutoSetupActiveScene();
                }
            };

            EditorSceneManager.sceneOpened += (scene, mode) =>
            {
                if (!Application.isPlaying)
                {
                    AutoSetupScene(scene);
                }
            };
        }

        [MenuItem("WarmthViewfinder/Sync Mixamo Crouch & Jump Animations", false, 50)]
        public static void EnsureMixamoAnimationsConfigured()
        {
            Avatar mixamoAvatar = AssetDatabase.LoadAssetAtPath<Avatar>("Assets/Prefab/Mixamo_Player.fbx");
            if (mixamoAvatar == null) return;

            ConfigureMixamoClip("Assets/Prefab/Animation/Animatiions/crouch Idle.fbx", mixamoAvatar, loopTime: true);
            ConfigureMixamoClip("Assets/Prefab/Animation/Animatiions/Crouched Walking.fbx", mixamoAvatar, loopTime: true);
            ConfigureMixamoClip("Assets/Prefab/Animation/Animatiions/Jump.fbx", mixamoAvatar, loopTime: false);
        }

        private static void ConfigureMixamoClip(string assetPath, Avatar sourceAvatar, bool loopTime)
        {
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null) return;

            bool needsReimport = false;

            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                needsReimport = true;
            }

            if (importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                needsReimport = true;
            }

            if (importer.sourceAvatar != sourceAvatar)
            {
                importer.sourceAvatar = sourceAvatar;
                needsReimport = true;
            }

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            if (clips != null && clips.Length > 0)
            {
                bool clipChanged = false;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i].loopTime != loopTime || !clips[i].keepOriginalPositionY)
                    {
                        clips[i].loopTime = loopTime;
                        clips[i].keepOriginalPositionY = true;
                        clips[i].lockRootHeightY = true;
                        clips[i].lockRootRotation = true;
                        clipChanged = true;
                    }
                }

                if (clipChanged)
                {
                    importer.clipAnimations = clips;
                    needsReimport = true;
                }
            }

            if (needsReimport)
            {
                importer.SaveAndReimport();
                Debug.Log($"[SceneSetupHelper] Mixamo 애니메이션 Humanoid/루프 자동 설정 완료: {assetPath} (loop={loopTime})");
            }
        }

        public static void AutoSetupActiveScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            AutoSetupScene(activeScene);
        }

        public static void AutoSetupScene(Scene scene)
        {
            if (string.IsNullOrEmpty(scene.name) || !scene.isLoaded) return;

            bool modified = false;

            if (scene.name == "stage1")
            {
                EnsureSceneObjects(false);
            }
            else if (scene.name == "stage2")
            {
                EnsureSceneObjects(false);
                EnsureStage2Objects();
            }
            else if (scene.name == "stage3")
            {
                EnsureSceneObjects(false);
                EnsureStage2Objects();
                EnsureStage3Objects();
            }
            else if (scene.name == "stage4")
            {
                EnsureSceneObjects(false);
                EnsureStage2Objects();
                EnsureStage3Objects();
                EnsureStage4Objects();
                modified = true;
            }
            else if (scene.name == "stage5")
            {
                EnsureSceneObjects(false);
                EnsureStage2Objects();
                EnsureStage3Objects();
                EnsureStage4Objects();
                EnsureStage5Objects();
                modified = true;
            }
            else if (scene.name == "stage6")
            {
                EnsureSceneObjects(false);
                EnsureStage2Objects();
                EnsureStage3Objects();
                EnsureStage4Objects();
                EnsureStage5Objects();
                EnsureStage6Objects();
                modified = true;
            }
            else if (scene.name == "stage7")
            {
                EnsureSceneObjects(false);
                EnsureStage2Objects();
                EnsureStage3Objects();
                EnsureStage4Objects();
                EnsureStage5Objects();
                EnsureStage7Objects();
                modified = true;
            }
            else if (scene.name == "stage8")
            {
                EnsureSceneObjects(false);
                EnsureStage2Objects();
                EnsureStage3Objects();
                EnsureStage4Objects();
                EnsureStage5Objects();
                EnsureStage8Objects();
                modified = true;
            }
            else if (scene.name == "stage12")
            {
                modified = UpgradeSpotsAndSaveProceduralMeshes();
            }
            else if (scene.name == "stage13")
            {
                modified = SetupStage13PermanentPropsAndVfx();
            }
            else if (scene.name == "stage14")
            {
                modified = SetupStage14PermanentIntroPropsAndVfx();
            }

            if (modified && !Application.isPlaying && !string.IsNullOrEmpty(scene.path))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[SceneSetupHelper] {scene.name} 씬 프랍 영구 배치 및 자동 저장 완료!");
            }
        }

        [MenuItem("WarmthViewfinder/Setup stage13 (고퀄 프랍 + 2중 신기루 VFX 영구 배치)", false, 50)]
        public static void SetupStage13FromMenu()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (SetupStage13PermanentPropsAndVfx() && !Application.isPlaying && !string.IsNullOrEmpty(activeScene.path))
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                Debug.Log($"[SceneSetupHelper] {activeScene.name} 고퀄리티 3대 프랍 + 2중 신기루 VFX 영구 배치 및 저장 완료!");
            }
        }

        [MenuItem("WarmthViewfinder/Setup stage14 (인트로 시퀀스 + 고퀄 프랍 + 2중 신기루 VFX 영구 배치)", false, 51)]
        public static void SetupStage14FromMenu()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (SetupStage14PermanentIntroPropsAndVfx() && !Application.isPlaying && !string.IsNullOrEmpty(activeScene.path))
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                Debug.Log($"[SceneSetupHelper] {activeScene.name} 인트로 시퀀스 + 고퀄리티 프랍/VFX 영구 배치 및 저장 완료!");
            }
        }

        private static bool SetupStage14PermanentIntroPropsAndVfx()
        {
            bool changed = SetupStage13PermanentPropsAndVfx();

            IntroSequenceController intro = Object.FindAnyObjectByType<IntroSequenceController>(FindObjectsInactive.Include);
            if (intro == null)
            {
                GameObject introObj = new GameObject("_IntroSequenceController");
                intro = introObj.AddComponent<IntroSequenceController>();
                EditorUtility.SetDirty(introObj);
                changed = true;
                Debug.Log("[SceneSetupHelper] stage14 _IntroSequenceController 영구 배치 완료!");
            }

            return changed;
        }

        private static bool SetupStage13PermanentPropsAndVfx()
        {
            bool changed = UpgradeSpotsAndSaveProceduralMeshes();
            if (WarmthHazeSystem.ReplaceAllSpotsWithVfx(null, Vector3.zero, Vector3.one, true, 0f, null, true))
            {
                changed = true;
            }

            // 각 스팟 컴포넌트의 직렬화 참조(hazeVfx)도 씬에 영구 기록
            WarmthSpotTarget[] spots = Object.FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None);
            for (int i = 0; i < spots.Length; i++)
            {
                if (spots[i] != null) EditorUtility.SetDirty(spots[i]);
            }

            WarmthHazeSystem hazeSys = Object.FindFirstObjectByType<WarmthHazeSystem>();
            if (hazeSys != null)
            {
                if (hazeSys.SyncDefaultVfxReferences())
                {
                    changed = true;
                }
                EditorUtility.SetDirty(hazeSys);
            }

            // Main Camera에 이전 버전에서 잘못 붙은 BoxCollider / GrandpaEndingInteractable 자동 정리 및 PermanentLightingSystem 확인
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                GrandpaEndingInteractable strayEnding = mainCam.GetComponent<GrandpaEndingInteractable>();
                if (strayEnding != null)
                {
                    Object.DestroyImmediate(strayEnding);
                    changed = true;
                }

                BoxCollider strayCamBox = mainCam.GetComponent<BoxCollider>();
                if (strayCamBox != null)
                {
                    Object.DestroyImmediate(strayCamBox);
                    changed = true;
                }

                if (mainCam.GetComponent<PermanentLightingSystem>() == null)
                {
                    mainCam.gameObject.AddComponent<PermanentLightingSystem>();
                    changed = true;
                    Debug.Log("[SceneSetupHelper] Main Camera에 PermanentLightingSystem(셔터/촬영 컴포넌트) 자동 복구 완료!");
                }
                EditorUtility.SetDirty(mainCam.gameObject);
            }

            return changed;
        }

        [MenuItem("WarmthViewfinder/Upgrade 3대 스팟 고퀄리티 모델링 적용", false, 51)]
        public static void UpgradeSpotsFromMenu()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (UpgradeSpotsAndSaveProceduralMeshes() && !Application.isPlaying && !string.IsNullOrEmpty(activeScene.path))
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }
        }

        [MenuItem("WarmthViewfinder/Replace 3대 스팟 신기루를 2중 신기루 VFX로 교체", false, 52)]
        public static void ReplaceSpotsVfxFromMenu()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (WarmthHazeSystem.ReplaceAllSpotsWithVfx(null, Vector3.zero, Vector3.one, true, 0f, null, true) && !Application.isPlaying && !string.IsNullOrEmpty(activeScene.path))
            {
                WarmthHazeSystem hazeSys = Object.FindFirstObjectByType<WarmthHazeSystem>();
                if (hazeSys != null)
                {
                    hazeSys.SyncDefaultVfxReferences();
                    EditorUtility.SetDirty(hazeSys);
                }
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }
        }

        private static bool UpgradeSpotsAndSaveProceduralMeshes()
        {
            bool upgraded = WarmthHazeSystem.UpgradeAllLegacySpotsInScene(2.8f);
            bool savedAssets = SaveProceduralSpotMeshesAsAssets();
            return upgraded || savedAssets;
        }

        private static bool SaveProceduralSpotMeshesAsAssets()
        {
            const string folderPath = "Assets/Models/Procedural";
            if (!System.IO.Directory.Exists("Assets/Models"))
            {
                AssetDatabase.CreateFolder("Assets", "Models");
            }
            if (!System.IO.Directory.Exists(folderPath))
            {
                AssetDatabase.CreateFolder("Assets/Models", "Procedural");
            }

            bool anySaved = false;
            WarmthSpotTarget[] spots = Object.FindObjectsByType<WarmthSpotTarget>(FindObjectsSortMode.None);
            for (int s = 0; s < spots.Length; s++)
            {
                if (spots[s] == null) continue;
                MeshFilter[] filters = spots[s].GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    MeshFilter mf = filters[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mf.sharedMesh))) continue;
                    if (!mf.sharedMesh.name.StartsWith("Proc_")) continue;

                    string assetName = $"{spots[s].gameObject.name}_{mf.gameObject.name}_{mf.sharedMesh.name}.asset";
                    string fullAssetPath = $"{folderPath}/{assetName}";
                    Mesh existingAsset = AssetDatabase.LoadAssetAtPath<Mesh>(fullAssetPath);
                    if (existingAsset != null)
                    {
                        EditorUtility.CopySerialized(mf.sharedMesh, existingAsset);
                        mf.sharedMesh = existingAsset;
                    }
                    else
                    {
                        AssetDatabase.CreateAsset(Object.Instantiate(mf.sharedMesh), fullAssetPath);
                        mf.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(fullAssetPath);
                    }
                    anySaved = true;
                }
            }

            if (anySaved)
            {
                AssetDatabase.SaveAssets();
            }
            return anySaved;
        }

        [MenuItem("WarmthViewfinder/Setup 1단계 Scene (지형, 조명, 플레이어 영구 배치)", false, 1)]
        public static void SetupSceneFromMenu()
        {
            EnsureSceneObjects(true);
        }

        [MenuItem("WarmthViewfinder/Save Current as stage1 Scene (stage1 씬 저장 & 등록)", false, 2)]
        public static void SaveCurrentAsStage1Scene()
        {
            EnsureSceneObjects(true);
            Scene activeScene = SceneManager.GetActiveScene();
            string stage1Path = "Assets/Scenes/stage1.unity";

            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
                AssetDatabase.Refresh();
            }

            if (activeScene.path != stage1Path)
            {
                EditorSceneManager.SaveScene(activeScene, stage1Path);
                AssetDatabase.Refresh();
                Debug.Log($"[SceneSetupHelper] {stage1Path} 씬으로 복제 저장 완료!");
            }

            RegisterBuildScene(stage1Path);
        }

        [MenuItem("WarmthViewfinder/Setup 2단계 Scene (카메라 상호작용 및 뷰파인더 영구 배치)", false, 3)]
        public static void SetupStage2SceneFromMenu()
        {
            EnsureSceneObjects(false);
            EnsureStage2Objects();

            Scene activeScene = SceneManager.GetActiveScene();
            string stage2Path = "Assets/Scenes/stage2.unity";
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            EditorSceneManager.SaveScene(activeScene, stage2Path);
            AssetDatabase.Refresh();
            RegisterBuildScene(stage2Path);
            Debug.Log($"[SceneSetupHelper] 2단계 영구 씬({stage2Path}) 구축 및 저장 완료!");
        }

        [MenuItem("WarmthViewfinder/Setup 3단계 Scene (포스트 프로세싱 초점 & 블룸 영구 배치)", false, 4)]
        public static void SetupStage3SceneFromMenu()
        {
            EnsureSceneObjects(false);
            EnsureStage2Objects();
            EnsureStage3Objects();

            Scene activeScene = SceneManager.GetActiveScene();
            string stage3Path = "Assets/Scenes/stage3.unity";
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            EditorSceneManager.SaveScene(activeScene, stage3Path);
            AssetDatabase.Refresh();
            RegisterBuildScene(stage3Path);
            Debug.Log($"[SceneSetupHelper] 3단계 영구 씬({stage3Path}) 구축 및 저장 완료!");
        }

        [MenuItem("WarmthViewfinder/Setup 4단계 Scene (온기 아지랑이 시스템 영구 배치)", false, 5)]
        public static void SetupStage4SceneFromMenu()
        {
            EnsureSceneObjects(false);
            EnsureStage2Objects();
            EnsureStage3Objects();
            EnsureStage4Objects();

            Scene activeScene = SceneManager.GetActiveScene();
            string stage4Path = "Assets/Scenes/stage4.unity";
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            EditorSceneManager.SaveScene(activeScene, stage4Path);
            AssetDatabase.Refresh();
            RegisterBuildScene(stage4Path);
            Debug.Log($"[SceneSetupHelper] 4단계 영구 씬({stage4Path}) 구축 및 저장 완료!");
        }

        [MenuItem("WarmthViewfinder/Setup 5단계 Scene (영구 웜톤 라이팅 정착 영구 배치)", false, 6)]
        public static void SetupStage5SceneFromMenu()
        {
            EnsureSceneObjects(false);
            EnsureStage2Objects();
            EnsureStage3Objects();
            EnsureStage4Objects();
            EnsureStage5Objects();

            Scene activeScene = SceneManager.GetActiveScene();
            string stage5Path = "Assets/Scenes/stage5.unity";
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            EditorSceneManager.SaveScene(activeScene, stage5Path);
            AssetDatabase.Refresh();
            RegisterBuildScene(stage5Path);
            Debug.Log($"[SceneSetupHelper] 5단계 영구 씬({stage5Path}) 구축 및 저장 완료!");
        }

        [MenuItem("WarmthViewfinder/Setup 6단계 Scene (폴라로이드 사진 촬영 및 공간 아카이빙 영구 배치)", false, 7)]
        public static void SetupStage6SceneFromMenu()
        {
            EnsureSceneObjects(false);
            EnsureStage2Objects();
            EnsureStage3Objects();
            EnsureStage4Objects();
            EnsureStage5Objects();
            EnsureStage6Objects();

            Scene activeScene = SceneManager.GetActiveScene();
            string stage6Path = "Assets/Scenes/stage6.unity";
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            EditorSceneManager.SaveScene(activeScene, stage6Path);
            AssetDatabase.Refresh();
            RegisterBuildScene(stage6Path);
            Debug.Log($"[SceneSetupHelper] 6단계 영구 씬({stage6Path}) 구축 및 저장 완료!");
        }

        public static void EnsureStage6Objects()
        {
            // 1. ScreenCaptureArchiver 보장
            Camera mainCam = Camera.main;
            ScreenCaptureArchiver archiver = Object.FindFirstObjectByType<ScreenCaptureArchiver>();
            if (archiver == null)
            {
                if (mainCam != null)
                {
                    archiver = Undo.AddComponent<ScreenCaptureArchiver>(mainCam.gameObject);
                }
                else
                {
                    GameObject aObj = new GameObject("_ScreenCaptureArchiver");
                    archiver = aObj.AddComponent<ScreenCaptureArchiver>();
                    Undo.RegisterCreatedObjectUndo(aObj, "Create ScreenCaptureArchiver");
                }
            }
            archiver.RefreshExistingPhotos();

            // 2. 대장간 외벽 및 기억의 벽 (ArchiveWall) 보장
            ArchiveWall.EnsureWorkshopEnclosureWalls();
            ArchiveWall archiveWall = Object.FindFirstObjectByType<ArchiveWall>();
            if (archiveWall == null)
            {
                GameObject wallObj = ArchiveWall.CreateMemoryArchiveWall(new Vector3(0, 1.6f, -3.8f), Quaternion.identity);
                Undo.RegisterCreatedObjectUndo(wallObj, "Create Memory Archive Wall");
            }

            // 3. 6단계 검증기 보장
            Stage6Validator val6 = Object.FindFirstObjectByType<Stage6Validator>();
            if (val6 == null)
            {
                GameObject vObj = new GameObject("_Stage6Validator");
                val6 = vObj.AddComponent<Stage6Validator>();
                Undo.RegisterCreatedObjectUndo(vObj, "Create Stage6Validator");
            }

            // 구버전 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Undo.DestroyObjectImmediate(v1.gameObject);
            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Undo.DestroyObjectImmediate(v2.gameObject);
            Stage3Validator v3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (v3 != null) Undo.DestroyObjectImmediate(v3.gameObject);
            Stage4Validator v4 = Object.FindFirstObjectByType<Stage4Validator>();
            if (v4 != null) Undo.DestroyObjectImmediate(v4.gameObject);
            Stage5Validator v5 = Object.FindFirstObjectByType<Stage5Validator>();
            if (v5 != null) Undo.DestroyObjectImmediate(v5.gameObject);
        }

        [MenuItem("WarmthViewfinder/Setup 7단계 Scene (연속 촬영 & LIFO 벽면 아카이빙 영구 배치)", false, 8)]
        public static void SetupStage7SceneFromMenu()
        {
            EnsureSceneObjects(false);
            EnsureStage2Objects();
            EnsureStage3Objects();
            EnsureStage4Objects();
            EnsureStage5Objects();
            EnsureStage7Objects();

            Scene activeScene = SceneManager.GetActiveScene();
            string stage7Path = "Assets/Scenes/stage7.unity";
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            EditorSceneManager.SaveScene(activeScene, stage7Path);
            AssetDatabase.Refresh();
            RegisterBuildScene(stage7Path);
            Debug.Log($"[SceneSetupHelper] 7단계 영구 씬({stage7Path}) 구축 및 저장 완료!");
        }

        public static void EnsureStage7Objects()
        {
            // 1. ScreenCaptureArchiver 보장 (다중 사진 스택 관리)
            Camera mainCam = Camera.main;
            ScreenCaptureArchiver archiver = Object.FindFirstObjectByType<ScreenCaptureArchiver>();
            if (archiver == null)
            {
                if (mainCam != null)
                {
                    archiver = Undo.AddComponent<ScreenCaptureArchiver>(mainCam.gameObject);
                }
                else
                {
                    GameObject aObj = new GameObject("_ScreenCaptureArchiver");
                    archiver = aObj.AddComponent<ScreenCaptureArchiver>();
                    Undo.RegisterCreatedObjectUndo(aObj, "Create ScreenCaptureArchiver");
                }
            }
            archiver.RefreshExistingPhotos();

            // 2. 대장간 외벽 및 기억의 벽 (ArchiveWall) 보장
            ArchiveWall.EnsureWorkshopEnclosureWalls();
            ArchiveWall archiveWall = Object.FindFirstObjectByType<ArchiveWall>();
            if (archiveWall == null)
            {
                GameObject wallObj = ArchiveWall.CreateMemoryArchiveWall(new Vector3(0, 1.6f, -3.8f), Quaternion.identity);
                Undo.RegisterCreatedObjectUndo(wallObj, "Create Memory Archive Wall");
            }

            // 3. 7단계 검증기 보장
            Stage7Validator val7 = Object.FindFirstObjectByType<Stage7Validator>();
            if (val7 == null)
            {
                GameObject vObj = new GameObject("_Stage7Validator");
                val7 = vObj.AddComponent<Stage7Validator>();
                Undo.RegisterCreatedObjectUndo(vObj, "Create Stage7Validator");
            }

            // 구버전 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Undo.DestroyObjectImmediate(v1.gameObject);
            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Undo.DestroyObjectImmediate(v2.gameObject);
            Stage3Validator v3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (v3 != null) Undo.DestroyObjectImmediate(v3.gameObject);
            Stage4Validator v4 = Object.FindFirstObjectByType<Stage4Validator>();
            if (v4 != null) Undo.DestroyObjectImmediate(v4.gameObject);
            Stage5Validator v5 = Object.FindFirstObjectByType<Stage5Validator>();
            if (v5 != null) Undo.DestroyObjectImmediate(v5.gameObject);
        }

        [MenuItem("WarmthViewfinder/Setup 8단계 Scene (찰칵/벽부착/사각사각 오디오 & 아카이빙 영구 배치)", false, 9)]
        public static void SetupStage8SceneFromMenu()
        {
            EnsureSceneObjects(false);
            EnsureStage2Objects();
            EnsureStage3Objects();
            EnsureStage4Objects();
            EnsureStage5Objects();
            EnsureStage8Objects();

            Scene activeScene = SceneManager.GetActiveScene();
            string stage8Path = "Assets/Scenes/stage8.unity";
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }

            EditorSceneManager.SaveScene(activeScene, stage8Path);
            AssetDatabase.Refresh();
            RegisterBuildScene(stage8Path);
            Debug.Log($"[SceneSetupHelper] 8단계 영구 씬({stage8Path}) 구축 및 저장 완료!");
        }

        public static void EnsureStage8Objects()
        {
            // 1. ScreenCaptureArchiver 보장 (다중 사진 스택 관리)
            Camera mainCam = Camera.main;
            ScreenCaptureArchiver archiver = Object.FindFirstObjectByType<ScreenCaptureArchiver>();
            if (archiver == null)
            {
                if (mainCam != null)
                {
                    archiver = Undo.AddComponent<ScreenCaptureArchiver>(mainCam.gameObject);
                }
                else
                {
                    GameObject aObj = new GameObject("_ScreenCaptureArchiver");
                    archiver = aObj.AddComponent<ScreenCaptureArchiver>();
                    Undo.RegisterCreatedObjectUndo(aObj, "Create ScreenCaptureArchiver");
                }
            }
            archiver.RefreshExistingPhotos();

            // 2. ProceduralAudioSystem 보장 (찰칵 / 벽부착 / 사각사각)
            ProceduralAudioSystem audioSys = Object.FindFirstObjectByType<ProceduralAudioSystem>();
            if (audioSys == null)
            {
                GameObject aObj = new GameObject("_ProceduralAudioSystem");
                audioSys = aObj.AddComponent<ProceduralAudioSystem>();
                Undo.RegisterCreatedObjectUndo(aObj, "Create ProceduralAudioSystem");
            }

            // 3. 대장간 외벽 및 기억의 벽 (ArchiveWall) 보장
            ArchiveWall.EnsureWorkshopEnclosureWalls();
            ArchiveWall archiveWall = Object.FindFirstObjectByType<ArchiveWall>();
            if (archiveWall == null)
            {
                GameObject wallObj = ArchiveWall.CreateMemoryArchiveWall(new Vector3(0, 1.6f, -3.8f), Quaternion.identity);
                Undo.RegisterCreatedObjectUndo(wallObj, "Create Memory Archive Wall");
            }

            // 4. 8단계 검증기 보장
            Stage8Validator val8 = Object.FindFirstObjectByType<Stage8Validator>();
            if (val8 == null)
            {
                GameObject vObj = new GameObject("_Stage8Validator");
                val8 = vObj.AddComponent<Stage8Validator>();
                Undo.RegisterCreatedObjectUndo(vObj, "Create Stage8Validator");
            }

            // 구버전 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Undo.DestroyObjectImmediate(v1.gameObject);
            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Undo.DestroyObjectImmediate(v2.gameObject);
            Stage3Validator v3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (v3 != null) Undo.DestroyObjectImmediate(v3.gameObject);
            Stage4Validator v4 = Object.FindFirstObjectByType<Stage4Validator>();
            if (v4 != null) Undo.DestroyObjectImmediate(v4.gameObject);
            Stage5Validator v5 = Object.FindFirstObjectByType<Stage5Validator>();
            if (v5 != null) Undo.DestroyObjectImmediate(v5.gameObject);
            Stage6Validator v6 = Object.FindFirstObjectByType<Stage6Validator>();
            if (v6 != null) Undo.DestroyObjectImmediate(v6.gameObject);
            Stage7Validator v7 = Object.FindFirstObjectByType<Stage7Validator>();
            if (v7 != null) Undo.DestroyObjectImmediate(v7.gameObject);
        }

        public static void EnsureStage5Objects()
        {
            // 1. PermanentLightingSystem 보장
            Camera mainCam = Camera.main;
            PermanentLightingSystem lightSys = Object.FindFirstObjectByType<PermanentLightingSystem>();
            if (lightSys == null)
            {
                if (mainCam != null)
                {
                    lightSys = Undo.AddComponent<PermanentLightingSystem>(mainCam.gameObject);
                }
                else
                {
                    GameObject lObj = new GameObject("_PermanentLightingSystem");
                    lightSys = lObj.AddComponent<PermanentLightingSystem>();
                    Undo.RegisterCreatedObjectUndo(lObj, "Create PermanentLightingSystem");
                }
            }
            lightSys.RefreshSpots();

            // 2. 5단계 검증기 보장
            Stage5Validator val5 = Object.FindFirstObjectByType<Stage5Validator>();
            if (val5 == null)
            {
                GameObject vObj = new GameObject("_Stage5Validator");
                val5 = vObj.AddComponent<Stage5Validator>();
                Undo.RegisterCreatedObjectUndo(vObj, "Create Stage5Validator");
            }

            // 구버전 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Undo.DestroyObjectImmediate(v1.gameObject);
            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Undo.DestroyObjectImmediate(v2.gameObject);
            Stage3Validator v3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (v3 != null) Undo.DestroyObjectImmediate(v3.gameObject);
            Stage4Validator v4 = Object.FindFirstObjectByType<Stage4Validator>();
            if (v4 != null) Undo.DestroyObjectImmediate(v4.gameObject);
        }

        public static void EnsureStage4Objects()
        {
            // 1. 대장간 3대 온기 스팟 보장
            WarmthHazeSystem.SpawnForgeWarmthSpots();

            // 2. WarmthHazeSystem 보장
            Camera mainCam = Camera.main;
            WarmthHazeSystem hazeSystem = Object.FindFirstObjectByType<WarmthHazeSystem>();
            if (hazeSystem == null)
            {
                if (mainCam != null)
                {
                    hazeSystem = Undo.AddComponent<WarmthHazeSystem>(mainCam.gameObject);
                }
                else
                {
                    GameObject hObj = new GameObject("_WarmthHazeSystem");
                    hazeSystem = hObj.AddComponent<WarmthHazeSystem>();
                    Undo.RegisterCreatedObjectUndo(hObj, "Create WarmthHazeSystem");
                }
            }
            hazeSystem.RefreshAllSpots();

            // 3. 4단계 검증기 보장
            Stage4Validator val4 = Object.FindFirstObjectByType<Stage4Validator>();
            if (val4 == null)
            {
                GameObject vObj = new GameObject("_Stage4Validator");
                val4 = vObj.AddComponent<Stage4Validator>();
                Undo.RegisterCreatedObjectUndo(vObj, "Create Stage4Validator");
            }

            // 구버전 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Undo.DestroyObjectImmediate(v1.gameObject);
            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Undo.DestroyObjectImmediate(v2.gameObject);
            Stage3Validator v3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (v3 != null) Undo.DestroyObjectImmediate(v3.gameObject);
        }

        public static void EnsureStage3Objects()
        {
            // 1. PostProcessingController 보장
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.GetComponent<PostProcessingController>() == null)
            {
                Undo.AddComponent<PostProcessingController>(mainCam.gameObject);
            }

            // 2. 3단계 검증기 보장
            Stage3Validator val3 = Object.FindFirstObjectByType<Stage3Validator>();
            if (val3 == null)
            {
                GameObject vObj = new GameObject("_Stage3Validator");
                val3 = vObj.AddComponent<Stage3Validator>();
                Undo.RegisterCreatedObjectUndo(vObj, "Create Stage3Validator");
            }

            // 구버전 검증기 정리
            Stage1Validator v1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (v1 != null) Undo.DestroyObjectImmediate(v1.gameObject);
            Stage2Validator v2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (v2 != null) Undo.DestroyObjectImmediate(v2.gameObject);
        }

        public static void EnsureStage2Objects()
        {
            // 1. 카메라 뷰파인더 보장
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.GetComponent<CameraViewfinder>() == null)
            {
                Undo.AddComponent<CameraViewfinder>(mainCam.gameObject);
            }

            // 2. 대장간 책상 & 카메라 거치대 보장
            CameraDeskStand deskStand = Object.FindFirstObjectByType<CameraDeskStand>(FindObjectsInactive.Include);
            if (deskStand == null)
            {
                CameraPickupItem oldItem = Object.FindFirstObjectByType<CameraPickupItem>(FindObjectsInactive.Include);
                if (oldItem != null) Undo.DestroyObjectImmediate(oldItem.gameObject);

                GameObject workbench = Stage2Bootstrapper.SpawnWorkbenchWithCameraInWorld();
                Undo.RegisterCreatedObjectUndo(workbench, "Create Workbench with Camera Stand");
            }

            // 3. 2단계 검증기 보장
            Stage2Validator val2 = Object.FindFirstObjectByType<Stage2Validator>();
            if (val2 == null)
            {
                GameObject vObj = new GameObject("_Stage2Validator");
                val2 = vObj.AddComponent<Stage2Validator>();
                Undo.RegisterCreatedObjectUndo(vObj, "Create Stage2Validator");
            }

            // 구버전 1단계 검증기 정리
            Stage1Validator val1 = Object.FindFirstObjectByType<Stage1Validator>();
            if (val1 != null)
            {
                Undo.DestroyObjectImmediate(val1.gameObject);
            }
        }

        public static void RegisterBuildScene(string scenePath)
        {
            var currentScenes = EditorBuildSettings.scenes;
            bool exists = false;
            foreach (var s in currentScenes)
            {
                if (s.path == scenePath) { exists = true; break; }
            }
            if (!exists)
            {
                var newScenes = new EditorBuildSettingsScene[currentScenes.Length + 1];
                currentScenes.CopyTo(newScenes, 0);
                newScenes[newScenes.Length - 1] = new EditorBuildSettingsScene(scenePath, true);
                EditorBuildSettings.scenes = newScenes;
                Debug.Log($"[SceneSetupHelper] Build Settings에 등록 완료: {scenePath}");
            }
        }

        public static void EnsureSceneObjects(bool forceSave)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.isLoaded) return;

            bool sceneModified = false;

            // 1. 프리팹 및 머티리얼 보장
            PrefabCreator.GenerateAllPrefabs();

            // 2. 바닥 지형(대장간 바닥) 영구 생성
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
                ground.name = "Ground_Forge_Floor";
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(3f, 1f, 3f); // 30m x 30m

                Renderer rend = ground.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sharedMaterial = GetOrCreateFloorMaterial();
                }

                Undo.RegisterCreatedObjectUndo(ground, "Create Ground Floor");
                sceneModified = true;
                Debug.Log("[SceneSetupHelper] 에디터 바닥 평면(Ground_Forge_Floor) 영구 생성 완료");
            }

            // 3. 조명(디렉셔널 라이트) 영구 생성
            Light dirLight = Object.FindFirstObjectByType<Light>();
            if (dirLight == null)
            {
                GameObject lightObj = new GameObject("Directional Light (Warm)");
                Light lightComp = lightObj.AddComponent<Light>();
                lightComp.type = LightType.Directional;
                lightComp.color = new Color(1.0f, 0.94f, 0.86f);
                lightComp.intensity = 1.3f;
                lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

                Undo.RegisterCreatedObjectUndo(lightObj, "Create Directional Light");
                sceneModified = true;
                Debug.Log("[SceneSetupHelper] 에디터 웜톤 조명(Directional Light) 영구 생성 완료");
            }

            // 4. 플레이어 컨트롤러 영구 생성
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                GameObject playerObj = new GameObject("_PlayerController");
                playerObj.transform.position = new Vector3(0, 0, 0);

                // 컴포넌트 추가
                CharacterController cc = playerObj.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.center = new Vector3(0, 0.9f, 0);
                cc.stepOffset = 0.3f;

                player = playerObj.AddComponent<PlayerController>();

                // 카메라 바인딩
                Transform camHolder = playerObj.transform.Find("CameraHolder");
                if (camHolder == null)
                {
                    GameObject holderObj = new GameObject("CameraHolder");
                    holderObj.transform.SetParent(playerObj.transform);
                    holderObj.transform.localPosition = new Vector3(0, 1.62f, 0);
                    camHolder = holderObj.transform;
                }

                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.transform.SetParent(camHolder);
                    mainCam.transform.localPosition = Vector3.zero;
                    mainCam.transform.localRotation = Quaternion.identity;
                }
                else
                {
                    GameObject camObj = new GameObject("Main Camera");
                    mainCam = camObj.AddComponent<Camera>();
                    camObj.tag = "MainCamera";
                    camObj.AddComponent<AudioListener>();
                    camObj.transform.SetParent(camHolder);
                    camObj.transform.localPosition = Vector3.zero;
                    camObj.transform.localRotation = Quaternion.identity;
                }

                Undo.RegisterCreatedObjectUndo(playerObj, "Create Player Controller");
                sceneModified = true;
                Debug.Log("[SceneSetupHelper] 에디터 플레이어(_PlayerController) 영구 생성 및 카메라 연결 완료");
            }

            // 5. 유효성 검증기 영구 생성
            Stage1Validator validator = Object.FindFirstObjectByType<Stage1Validator>();
            if (validator == null)
            {
                GameObject valObj = new GameObject("_Stage1Validator");
                validator = valObj.AddComponent<Stage1Validator>();
                Undo.RegisterCreatedObjectUndo(valObj, "Create Stage1Validator");
                sceneModified = true;
                Debug.Log("[SceneSetupHelper] 에디터 검증기(_Stage1Validator) 영구 생성 완료");
            }

            // 6. 씬 저장
            if (sceneModified || forceSave)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
                AssetDatabase.SaveAssets();
                Debug.Log($"[SceneSetupHelper] 씬 영구 저장 완료: {activeScene.path}");
            }
        }

        private static Material GetOrCreateFloorMaterial()
        {
            string matPath = "Assets/Materials/HDRP/Mat_Forge_Floor.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = MaterialShaderHelper.GetSafeLitShader();
                mat = new Material(shader) { name = "Mat_Forge_Floor" };
                Color floorColor = new Color(0.2f, 0.19f, 0.18f, 1.0f);

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", floorColor);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", floorColor);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.2f);

                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }
    }
}
