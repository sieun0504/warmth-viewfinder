# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v2`)
> 이전 로그: [DevLog_Terrain_Camera-v1.md](DevLog_Terrain_Camera-v1.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage11.unity` (기존 `stage10.unity` 보존 상태 유지)
- **핵심 변경**: 3인칭 자유 회전 카메라, 이동 방향 캐릭터 회전, `crouch Idle` / `Crouched Walking` / `Jump` 애니메이션 연동, 우측 하단 폴라로이드 사진 목록 UI 구현 완료

---

## ✅ 한 일 (Completed)

1. **`01_PlayerController-v11.cs` — 3인칭 자유 카메라 + 이동 방향 회전 + 앉기/점프 모션 연동**
   - **원인**: 기존에는 마우스 `_yaw` 회전이 플레이어 루트(`transform`)를 직접 돌려 화면 회전 시 캐릭터가 제자리에서 함께 돌고, `A/D` 입력 시 정면을 본 채 게걸음하는 문제가 있었음. 또한 `Crouch` / `IsGrounded` / `Jump` 애니메이션 파라미터가 연결되어 있지 않았음.
   - **해결**:
     - 플레이어 루트는 고정하고 `_cameraHolder`가 수평(`_yaw`)·수직(`_pitch`) 자유 카메라 회전을 담당하도록 분리
     - `WASD` 입력 시 카메라가 바라보는 수평 방향을 기준으로 이동 방향을 계산하고, `Mixamo_Player` 모델이 그 이동 방향으로 부드럽게 회전(`characterTurnSpeed`)하도록 개선
     - 우클릭 1인칭 조준(`Aiming`) 전환 시에는 캐릭터 정면을 카메라 시선에 맞춰 정렬
     - `Animator` 파라미터(`Walk`, `Run`, `Crouch`, `IsGrounded`, `Jump` 트리거) 실시간 동기화 및 착지/점프 직후 떨림 방지 보정
     - 인스펙터 튜닝 항목(`characterTurnSpeed`, `toggleCrouchMode`, `allowJumpWhileCrouching`, `jumpAnimTriggerLockTime` 등) 정리 및 한글 설명 추가

2. **`06_ScreenCaptureArchiver-v11.cs` — 우측 하단 폴라로이드 사진 나열 UI 구현 (조준 중 숨김)**
   - **원인**: 3인칭 상태에서 손에 든 3D 폴라로이드가 공간에 어색하게 떠 있어 어떤 사진을 몇 장 찍었는지 직관적으로 파악하기 어려웠음.
   - **해결**:
     - 손에 보유 중인 3D 폴라로이드는 공간에서 숨기고(`hide3DHandPhotosWhenUsingTray`), 화면 오른쪽 아래에 실제 사진 썸네일·번호·장소명·보유 장수·`NEXT` 강조 배지를 카드 형태로 나열(`DrawRightBottomPhotoTray`)
     - 우클릭 1인칭 카메라 조준(사진 촬영) 중에는 시야를 가리지 않도록 자동 숨김(`hideThumbnailsWhileAiming = true`)
     - 벽 앞에서 `[E]` 입력 시 가장 최근 카드(`NEXT`)가 목록에서 빠지며 3D 폴라로이드로 벽면에 정상 부착
     - 썸네일 크기(`thumbnailWidth`), 간격(`thumbnailSpacing`), 여백(`trayMarginRight`, `trayMarginBottom`), 최대 표시 수(`maxVisibleThumbnails`) 등 인스펙터 튜닝 항목 정리

3. **`Mixamo_Player.controller` & `SceneSetupHelper.cs` — `crouch Idle`, `Crouched Walking`, `Jump` 연결**
   - `Assets/Prefab/Animation/Mixamo_Player.controller`에 `CrouchIdle`, `CrouchWalk`, `Jump` 상태 및 `Crouch`, `IsGrounded`, `Jump` 파라미터·전이 규칙 추가
   - `Assets/Scripts/Editor/SceneSetupHelper.cs`에 `[InitializeOnLoad]` 기반 자동 FBX 임포트 보정(`EnsureMixamoAnimationsConfigured`)을 추가하여 `crouch Idle.fbx`, `Crouched Walking.fbx`, `Jump.fbx`를 `Mixamo_Player`와 동일한 `Humanoid` 아바타 및 `Loop Time`(앉기 2종)으로 자동 설정되도록 구성

4. **피드백 루프 검증 완료**
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 통과 (`Exit Code: 0`, 컴파일 에러 0건, 신규 비권장 경고 외 추가 경고 0건)
   - `Mixamo_Player.controller` 내 6개 애니메이션 클립(`Idle`, `Walk`, `Run`, `crouch Idle`, `Crouched Walking`, `Jump`) GUID 매칭 검증 통과 (`True`)
   - 중복 `public class` 0건 및 `WarmthViewfinder.Core` / `WarmthViewfinder.EditorScripts` 네임스페이스 정합성 확인

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터로 돌아가 컴파일 및 FBX 자동 리임포트(`SceneSetupHelper`) 완료 후 **`Assets/Scenes/stage11.unity`** 플레이 테스트
  - 마우스 화면 회전 시 캐릭터가 제자리에서 따라 돌지 않고 카메라만 도는지 확인
  - `A/D/S/W` 이동 시 캐릭터가 이동 방향으로 몸을 돌려 걷고 뛰는지 확인
  - `C`/`Ctrl` 앉기(`crouch Idle` / `Crouched Walking`) 및 `Space` 점프(`Jump`) 모션 전환 확인
  - 사진 촬영 중 우측 하단 사진 목록이 숨겨지고, 3인칭 복귀 시 우측 하단에 사진 목록이 나열되는지 확인
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치 또는 씬 직접 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 구축, 3대 스팟 완료 후 엔딩 연출
