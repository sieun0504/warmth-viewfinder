# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v6`)
> 이전 로그: [DevLog_Terrain_Camera-v5.md](DevLog_Terrain_Camera-v5.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage13.unity`
- **핵심 변경**: 고퀄리티 3대 프랍(`Furnace_Detail_Root`, `Anvil_Detail_Root`, `Chair_Detail_Root`) 및 `0001.vfx` (`VFX_WarmthMirage`)를 실제 `stage13.unity` 씬 Hierarchy에 영구 배치하고, 사용자가 씬 뷰에서 조절한 위치/크기를 플레이 시 덮어쓰지 않도록 보강 완료

---

## ✅ 한 일 (Completed)

1. **`04_WarmthHazeSystem-v13.cs` — 씬 배치 VFX 위치/크기 보존 처리 (기존 `.meta` GUID 및 `WarmthViewfinder.Core` 유지)**
   - **원인**: 기존 `ReplaceAllSpotsWithVfx`가 이미 씬에 존재하는 `VFX_WarmthMirage`에 대해서도 매번 `localScale = localScale`을 덮어쓰고 있었음
   - **해결**: `VFX_WarmthMirage`를 최초 생성할 때만 기본 위치·크기를 세팅하고, 이미 씬에 배치된 오브젝트가 있으면 사용자가 씬 뷰/인스펙터에서 수동 조절한 `Position`·`Rotation`·`Scale`을 그대로 보존하도록 수정

2. **`Assets/Scripts/Editor/SceneSetupHelper.cs` — `stage13` 고퀄리티 프랍 & `0001.vfx` 실제 씬 영구 배치 보강**
   - `SetupStage13PermanentPropsAndVfx()` 추가:
     - 3대 스팟 고퀄리티 프랍 생성 + 프로시저럴 메쉬 에셋(`Assets/Models/Procedural/*.asset`) 저장
     - 3대 스팟에 `VFX_WarmthMirage`(`Assets/VFXs/0001.vfx`) 실제 생성 및 `WarmthSpotTarget.hazeVfx` 참조 직렬화(`EditorUtility.SetDirty`)
     - `stage13` 씬이 열리거나 리컴파일될 때 자동으로 영구 배치 및 `SaveScene` 수행
   - 수동 실행 메뉴 `WarmthViewfinder > Setup stage13 (고퀄 프랍 + 0001.vfx 영구 배치)` 추가

3. **피드백 루프 검증 완료**
   - `04_WarmthHazeSystem-v13.cs` (`162/162`), `SceneSetupHelper.cs` (`142/142`) 중괄호 정합성 통과, 중복 `public class` 0건
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 통과 (`Exit Code: 0`, 컴파일 에러 0건)

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 **`Assets/Scenes/stage13.unity`**를 열고(또는 상단 메뉴 `WarmthViewfinder > Setup stage13` 클릭), Hierarchy의 `Spot_0_Furnace`, `Spot_1_Anvil`, `Spot_2_RockingChair` 아래에 실제 배치된 `Furnace_Detail_Root` / `Anvil_Detail_Root` / `Chair_Detail_Root` 및 `VFX_WarmthMirage` 위치·크기를 원하는 대로 미세 조절 후 `Ctrl+S` 저장
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치 또는 씬 직접 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 구축, 3대 스팟 완료 후 엔딩 연출
