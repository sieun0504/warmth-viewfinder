# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v1`)
> 규칙 4(DevLog & Status Tracker)에 따라 버전 번호를 붙여 상시 운영하는 개발 일지입니다.

---

## 🟢 현재 상태 (2026-12-02)
- **작업 씬**: `Assets/Scenes/stage11.unity` (`stage10.unity` 보존 및 복제 생성, 빌드 세팅 등록 완료)
- **핵심 변경**: `Mixamo_Player`를 3인칭 탐색 ↔ 1인칭 조준 하이브리드 플레이어 본체로 통합 완료

---

## ✅ 한 일 (Completed)

1. **안전한 롤백을 위한 `stage11.unity` 생성 및 빌드 등록**
   - `Assets/Scenes/stage10.unity`를 원본 그대로 보존한 채 `Assets/Scenes/stage11.unity`로 복제 생성 (GUID: `49e0c5f4bb4c4439b43b92206ea4b742`)
   - `ProjectSettings/EditorBuildSettings.asset`에 `Assets/Scenes/stage11.unity` 등록
   - `stage11.unity` 내 `_PlayerController` 시작 위치를 `z: -2.172` → `z: -1.2`로 보정하여 스폰 직후 뒤쪽 벽(`Wall_Forge_MemoryArchive`, `z: -3.8`)과의 3인칭 카메라 여유 공간 확보

2. **`01_PlayerController-v10.cs` 구현 (기존 `01_PlayerController.cs` 대체 · `.meta` GUID 유지)**
   - **원인/과제**: 기존 `_PlayerController`가 임시 `Player_Rig` 캡슐을 생성해 씬 내 `Mixamo_Player`와 분리되어 있었고, 3인칭 ↔ 1인칭 전환 및 애니메이션 연동이 없었음
   - **해결**:
     - `Mixamo_Player` 자동 탐색/연결 (`characterVisualRoot` 또는 `autoFindCharacterName`), `applyRootMotion = false` 고정 및 내부 콜라이더 비활성화
     - `Mixamo_Player.controller` 전이 조건(`Idle ↔ Walk ↔ Run`)에 맞춰 이동/달리기 파라미터 실시간 동기화
     - 평소(`Exploring`)에는 3인칭 어깨 너머 카메라(`thirdPersonCameraOffset`) + `SphereCastAll` 기반 벽 충돌 방지(플레이어 자신 제외)
     - 우클릭(`Aiming`, 카메라 소지 시)에는 1인칭 눈 위치(`firstPersonCameraOffset`)로 부드럽게 전환하고 캐릭터 메쉬 자동 숨김(`hideCharacterWhileAiming`)으로 시야 가림 방지
     - 4개 섹션(이동·시점·3인칭/1인칭·캐릭터/애니메이션) 인스펙터 튜닝 프로퍼티 및 한글 설명 주석/툴팁 완비

3. **`02_CameraViewfinder-v10.cs` 구현 (기존 `02_CameraViewfinder.cs` 대체 · `.meta` GUID 유지)**
   - 3인칭 탐색 중(`IsThirdPersonView`) 카메라 모델(`Held_Camera_Visual`)을 `Mixamo_Player`의 `RightHand` 본에 부착하고, 우클릭 1인칭 조준 시 눈앞 위치(`heldAimLocalPos`)로 복귀
   - 3인칭에서 카메라가 캐릭터 뒤에 위치한 만큼 `[E]`키 상호작용 레이캐스트 사거리 자동 보정 + `RaycastAll` 기반 플레이어 자기 콜라이더 무시
   - FOV·사거리·손 카메라 위치·1인칭 카메라 위치 인스펙터 튜닝 프로퍼티 정리

4. **`06_ScreenCaptureArchiver-v10.cs` 구현 (기존 `06_ScreenCaptureArchiver.cs` 대체 · `.meta` GUID 유지)**
   - 3인칭 탐색 중 손에 든 폴라로이드가 3인칭 카메라 시야를 가리지 않도록 `thirdPersonHandPhotoOffset` / `thirdPersonHandPhotoScale` 적용 및 벽면 부착 시 `Vector3.one` 복원
   - 벽면 부착(`TryRaycastAttachableWall`)에 3인칭 카메라 거리 자동 보정 및 플레이어/손 사진 제외 처리 적용
   - 벽면 부착·손 폴라로이드 위치 인스펙터 튜닝 프로퍼티 정리

5. **피드백 루프 검증 (컴파일 및 참조 무결성)**
   - 중괄호(`{}`) 정합성 및 `namespace WarmthViewfinder.Core` 일관성 검증 통과 (`01_PlayerController-v10.cs`, `02_CameraViewfinder-v10.cs`, `06_ScreenCaptureArchiver-v10.cs` 모두 짝 일치, 중복 `public class` 0건)
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 완료 (`Exit Code: 0`, 컴파일 에러 0건)
   - `Assets/Scenes/stage11.unity` 내부 스크립트/프리팹 GUID 참조 및 `ProjectSettings/EditorBuildSettings.asset` 등록 확인 완료

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 `Assets/Scenes/stage11.unity`를 열어 플레이 테스트 (3인칭 이동/달리기 모션, 손 카메라 위치 `handCameraLocalPos`/`handCameraLocalEuler` 미세 튜닝, 우클릭 1인칭 전환 및 촬영/벽 부착 확인)
- [ ] (필요 시) `stage11.unity`의 `Mixamo_Player` Animator에 남아 있던 예전 `m_WarningMessage` 캐시 경고 및 3인칭 손 카메라 각도 미세 조정
- [ ] (보류 중) `.exe` 빌드 단계 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치 또는 씬 직접 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 구축, 3대 스팟 완료 후 엔딩 연출
