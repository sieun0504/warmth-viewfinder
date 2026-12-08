# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더
> 기획서(`code-first-implementation-plan.md`)와 별도로 운영되는 실시간 개발 일지입니다.
> AI 에이전트가 구현 완료 단계마다 자동 업데이트합니다.

---

## 🟢 현재 진행 상태: 8단계 아날로그 오디오 피드백(찰칵/벽부착/사각사각) 및 stage8 씬 구축 완료
- **완료된 단계**: 
  - 1단계 (Core Architecture + 1인칭 조작 + 스왑 가능 프리팹 + stage1 씬)
  - 2단계 (카메라 습득 상호작용 + 책상 거치대 + 뷰파인더 35° 줌인 + stage2 씬)
  - 3단계 (마우스 휠 HDRP DoF 수동 초점 + 정초점 체결 시 따스한 Bloom 광채 상승 + stage3 씬)
  - 4단계 (온기 아지랑이 시스템 — 거리 기반 신기루 소멸/복원 + 뷰파인더 가시성 숨김 + stage4 씬)
  - 5단계 (영구 웜톤 라이팅 정착 시스템 — 카메라 조준 시 즉각 점등/소등 + 셔터 촬영 시 1.5초 영구 정착 + stage5 씬)
  - 6단계 (폴라로이드 사진 동적 캡처, 3D 프레임 생성, 대장간 기억의 벽 부착 및 공간 아카이빙 + stage6 씬)
  - 7단계 (폴라로이드 연속 촬영 다중 스택(LIFO) 관리, 카드 덱 레이어링 연출, 최근 사진부터 하나씩 순차 벽면 부착 + stage7 씬)
  - **8단계 (절차적 아날로그 오디오 피드백 — 셔터 촬영 "찰칵!", 벽면 부착 "탁!/콕!", 만년필 드로잉 "사각사각!" + stage8 씬)**
- **다음 대기 단계**: 최종 통합 검증 및 파이프라인 완결

---

## ✅ 완료된 작업

| # | 일시 | 항목 | 주요 구현 내용 | 관련 파일 |
|---|------|------|----------------|-----------|
| 1 | 2026-10-21 17:03 | 기존 코드 전면 초기화 | 이전 임시 빌드 스크립트 삭제 및 클린 상태 확보 | - |
| 2 | 2026-10-21 17:04 | 개발 로그 구조 개편 | 단계별 진행 상황 추적용 포맷 갱신 | `dev-log.md` |
| 3 | 2026-10-21 17:05 | 코어 아키텍처 및 셰이더 호환성 구축 | 중앙 이벤트 버스(`GameEvents`), 플레이어 상태 머신, 인터페이스 정의, HDRP/URP 렌더 파이프라인 자동 감지 및 핑크 머티리얼 방지 헬퍼(`MaterialShaderHelper`) | `Assets/Scripts/Core/00_CoreArchitecture.cs` |
| 4 | 2026-10-21 17:05 | New Input System 1인칭 조작기 | WASD 이동, 마우스 회전(Pitch/Yaw), 달리기(Shift), 앉기(C/Ctrl), 점프(Space), 우클릭 조준 토글 및 Swappable Prefab 로드/폴백 시스템 | `Assets/Scripts/Core/01_PlayerController.cs` |
| 5 | 2026-10-21 17:06 | 교체형 프리팹 생성 에디터 모듈 | `Assets/Resources/SwappablePrefabs/` 폴더 내에 외형 교체용 `Player_Rig.prefab`, `Prop_CameraBox.prefab` 및 HDRP Lit 머티리얼 자동 생성 | `Assets/Scripts/Editor/PrefabCreator.cs` |
| 6 | 2026-10-21 17:06 | 1단계 코드-퍼스트 자동 부트스트랩 | 빈 씬에서도 마우스 드래그 앤 드롭 없이 바닥 지형(30x30m), 조명, 플레이어 및 검증기를 런타임에 자동 생성 및 바인딩 | `Assets/Scripts/Core/07_Stage1Bootstrapper.cs` |
| 7 | 2026-10-21 17:06 | 런타임 피드백 루프 자동 검증기 & HUD | 플레이어 스폰, 카메라 피벗, 셰이더 유효성(핑크 방지), 이벤트 버스, 지형 착지 등 5대 항목 자동 진단 및 화면 좌상단 실시간 모니터링 HUD 제공 | `Assets/Scripts/Core/08_Stage1Validator.cs` |
| 8 | 2026-10-21 17:26 | 비실행 상태(Edit Mode) 영구 씬 배치 | 플레이 중이 아닐 때도 씬(Scene View / Hierarchy)에 바닥 지형(`Ground_Forge_Floor`), 웜톤 조명(`Directional Light (Warm)`), 플레이어(`_PlayerController`), 카메라 및 검증기를 영구 생성 및 씬 파일 자동 저장 | `Assets/Scripts/Editor/SceneSetupHelper.cs` |
| 9 | 2026-10-21 17:34 | 단계별 씬 폴더 및 `stage1.unity` 등록 | `Assets/Scenes/` 폴더 생성 및 1단계 영구 보관용 `stage1.unity` 생성 완료, 유니티 `EditorBuildSettings.asset` 씬 목록에 등록 완료 | `Assets/Scenes/stage1.unity` |
| 10 | 2026-10-21 17:45 | 월드 카메라 박스 습득 상호작용 | 대장간 바닥에 놓인 카메라 박스에 근접(2.5m) 시 `[E] 오래된 카메라 들기` 프롬프트 표시, E키 입력 시 카메라를 집어 들고 손에 장착(`HasCamera = true`) | `Assets/Scripts/Core/CameraPickupItem.cs` |
| 11 | 2026-10-21 17:45 | 카메라 뷰파인더 시스템 & 조준 제어 | 미소지 시 우클릭 조준 차단(사일런트), 카메라 소지 후 우클릭 시 FOV 60° → 35° 부드러운 줌인, 손 모델을 눈앞으로 이동, 코너 브래킷 및 도트 뷰파인더 레티클 표시 | `Assets/Scripts/Core/02_CameraViewfinder.cs` |
| 12 | 2026-10-21 17:45 | 2단계 전용 씬 분리 및 피드백 검증 | `Assets/Scenes/stage2.unity` 씬 구축 및 빌드 세팅 등록, 7대 핵심 항목 런타임 자동 진단 루프 구축 및 HUD 갱신 | `Assets/Scripts/Core/08_Stage2Validator.cs`, `07_Stage2Bootstrapper.cs` |
| 13 | 2026-10-21 17:51 | E키 카메라 내려놓기 및 초기 빈손 보장 | 시작 시 무조건 카메라 미소지 상태로 시작 보장, 카메라 소지 중 E키 입력 시 발치/바닥에 카메라를 안전하게 내려놓고 다시 주울 수 있는 양방향 상호작용 완결 | `Assets/Scripts/Core/02_CameraViewfinder.cs`, `CameraPickupItem.cs` |
| 14 | 2026-10-21 18:01 | 대장간 책상(Workbench) 전용 거치대 상호작용 | 책상 위에 카메라가 안정적으로 거치되어 시작, 들고 다닐 때는 화면 노이즈(내려놓기 문구) 완전 제거, 책상에 다가가 응시할 때만 `[E] 카메라 내려놓기` 표시 및 책상 위 원위치 영구 보존 완결 | `Assets/Scripts/Core/CameraDeskStand.cs`, `07_Stage2Bootstrapper.cs` |
| 15 | 2026-10-21 18:18 | **수동 초점(DoF) & 블룸 광채 감성 연출** | 조준 모드에서 마우스 휠 스크롤로 HDRP `DepthOfField` 수동 초점 거리(0.5m~12m) 조절, 중앙 레이캐스트 피사체 거리와 일치 시(오차 ±0.35m) **`Bloom.intensity`가 부드럽게 상승**하는 시선의 트임 연출 완성 | `Assets/Scripts/Core/03_PostProcessingController.cs` |
| 16 | 2026-10-21 18:18 | **3단계 전용 씬 분리 및 피드백 검증** | `Assets/Scenes/stage3.unity` 씬 구축 및 빌드 세팅 등록, Volume/DoF/Bloom 유효성, 휠 스크롤 초점 조절, 정초점 체결 연출 자동 진단 루프 구축 | `Assets/Scripts/Core/08_Stage3Validator.cs`, `07_Stage3Bootstrapper.cs` |
| 17 | 2026-10-21 18:23 | **3단계 핫픽스: 마우스 휠 초점 미작동 수정** | `scrollSensitivity` 0.0025→0.5 대폭 상향, Raw(±120)/Normalized(±1) scroll delta 양쪽 호환 정규화 로직 추가, Legacy `Input.mouseScrollDelta` 폴백 추가, HDRP DoF `quality` 오버라이드 활성화(Medium), 심도 대역(near/far band) 확장으로 블러 체감 강화, 처음 10회 디버그 로그 출력 | `Assets/Scripts/Core/03_PostProcessingController.cs` |
| 18 | 2026-10-21 18:35 | **3단계 핫픽스: 휠 감도 4.0f 상향 & 자동 픽업 제거** | `scrollSensitivity` 4.0f로 대폭 상향(휠 1노치당 4m 이동, 3틱으로 전 구간 커버), 검증기(`Stage3Validator`)의 강제 조작 시뮬레이션 코드(`Interact()`)를 완전 제거하고 순수 실시간 패시브 모니터링으로 전면 개편(플레이어 조작 간섭/카메라 혼자 들었다 놓기 현상 원천 해결), `Stage1Bootstrapper` 씬 필터링 보강 | `Assets/Scripts/Core/03_PostProcessingController.cs`, `Assets/Scripts/Core/08_Stage3Validator.cs`, `Assets/Scripts/Core/07_Stage1Bootstrapper.cs` |
| 19 | 2026-10-21 18:39 | **3단계 감도 추가 튜닝: 휠 감도 20.0f 상향** | `scrollSensitivity`를 4.0f에서 20.0f로 상향 조정하여 휠 1틱만으로도 즉각적이고 매우 빠른 초점 이동이 가능하도록 튜닝 완료 | `Assets/Scripts/Core/03_PostProcessingController.cs` |
| 20 | 2026-10-26 18:05 | **3단계 휠 감도 씬 직렬화 버그 픽스 & 10배 고속화** | `stage3.unity` 씬 파일에 초기값 `0.0025`가 직렬화 박제되어 C# 코드 설정치가 덮어씌워지던 문제 발견 및 2.5m/틱으로 씬 파일 직접 수정 완료. `PostProcessingController`의 `Awake`/`OnValidate`에 구버전 극소값 자동 보정 로직 추가 및 `focusSmoothingSpeed` 8->16 상향으로 휠 4~5틱 만에 0.5m~12m 전 구간을 쾌적하게 오가도록 완료 | `Assets/Scripts/Core/03_PostProcessingController.cs`, `Assets/Scenes/stage3.unity` |
| 21 | 2026-10-26 18:20 | **4단계 온기 아지랑이 신기루 & 뷰파인더 숨김 시스템** | 대장간 3대 스팟(화로, 모루, 흔들의자) 배치 및 따스한 아지랑이 파티클 연출. **거리 기반 신기루(2.5m 접근 시 자동 소멸 / 3.2m 이탈 시 복원)** 구현. **카메라 뷰파인더 조준(우클릭) 시 카메라 내부에서 아지랑이 완전 숨김(피사체 집중 연출)** 구현. `stage4.unity` 씬 구축 및 4단계 실시간 패시브 검증기(`Stage4Validator`) 구축 완료 | `Assets/Scripts/Core/04_WarmthHazeSystem.cs`, `08_Stage4Validator.cs`, `07_Stage4Bootstrapper.cs`, `Assets/Scenes/stage4.unity` |
| 22 | 2026-10-26 18:28 | **4단계 핫픽스: 영역 이탈 시 아지랑이 즉각 재생 & 민첩 반응** | 유니티 파티클의 `isPlaying` 잔류 상태로 인해 카메라를 들었다 내릴 때까지 재생이 지연되던 현상 원천 해결(`isPlaying` 조건 검사 제거 및 `hazeParticle.Play(true)` 무조건 즉시 호출, `Emit(4)` 즉시 방출). 복원 거리 완충값을 2.65m로 최적화하여 영역을 벗어나는 순간 즉시 아지랑이가 솟아오르도록 개선 완료 | `Assets/Scripts/Core/04_WarmthHazeSystem.cs` |
| 23 | 2026-10-26 18:35 | **4단계 씬 뷰(Edit Mode) 영구 프랍 배치 및 자동 저장** | 플레이(Play) 중이 아닐 때도 씬 뷰와 하이어라키에서 대장간 3대 스팟(화로, 모루, 흔들의자)과 작업대 책상이 항상 영구적으로 보이도록 `SceneSetupHelper`에 `AutoSetupScene` 및 `EnsureStage4Objects` 구축 완료. `WarmthViewfinder > Setup 4단계 Scene` 메뉴 추가 | `Assets/Scripts/Editor/SceneSetupHelper.cs`, `Assets/Scenes/stage4.unity` |
| 24 | 2026-10-26 18:48 | **5단계 영구 웜톤 라이팅 정착 시스템 구현** | 1. **카메라 뷰파인더 조준 시 라이트 즉각 점등(ON), 내리면 소등(OFF)** 구현. 2. **조준 중 마우스 좌클릭(셔터) 시 1.5초간 부드럽게 더욱 화사하게 차오르며 카메라를 내려도 꺼지지 않는 영구 정착(Fixed)** 구현. 3. 셔터 시각 화이트 플래시 효과 연동. `stage5.unity` 씬 구축, `Stage5Validator` 패시브 진단기 및 씬 뷰 영구 배치 완료 | `Assets/Scripts/Core/05_PermanentLightingSystem.cs`, `08_Stage5Validator.cs`, `07_Stage5Bootstrapper.cs`, `Assets/Scenes/stage5.unity` |
| 25 | 2026-10-26 19:05 | **5단계 핫픽스: 컴파일 중복 코드 제거 및 HDRP 고휘도(65,000~120,000 Lumen) 조명 동기화** | 이전 턴에서 발생한 문법 중복 오류를 완전 해소하여 정상 컴파일 복원. HDRP 환경(130,000 Lux 태양광)에서 라이트가 묻히지 않도록 `HDAdditionalLightData`를 직접 바인딩하여 65,000 Lumen(조준 시) ~ 120,000 Lumen(셔터 정착 시), 조명 범위 9.5m로 설정. 조준 시 즉각 점등/내리면 소등, 셔터 촬영 시 영구 점등 유지 완결 | `Assets/Scripts/Core/04_WarmthHazeSystem.cs` |
| 26 | 2026-10-26 19:28 | **6단계 폴라로이드 사진 촬영 및 대장간 벽면 공간 아카이빙** | 1. **화면 캡처 엔진**: 셔터 촬영 시 UI 오버레이 숨김 후 뷰포트 순수 렌더링 캡처. 2. **3D 폴라로이드 생성**: 클래식 화이트 종이 마운트 + 황동 압정 + 캡처 텍스처 투영. 3. **손에 쥐기 & 브리딩 모션**: 촬영 후 손에 쥐고 이동. 4. **공간 아카이빙(벽면 부착)**: 대장간 벽면(Raycast Normal 정렬 + Z-Fighting 방지 8mm 오프셋 + 손맛 ±3° 틸트)에 [E]키로 액자/핀 고정. 5. **사진 확대 감상(Inspection)**: 걸어둔 사진 응시 후 [E]키로 고해상도 상세 감상 모달 제공. 6. **대장간 기억의 벽(`ArchiveWall`)** 및 `stage6.unity` 영구 씬 구축 완결 | `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs`, `08_Stage6Validator.cs`, `07_Stage6Bootstrapper.cs`, `Assets/Scripts/Editor/SceneSetupHelper.cs`, `Assets/Scenes/stage6.unity` |
| 27 | 2026-10-26 19:50 | **6단계 핫픽스: 벽면 생성 콜라이더 Null 버그 수정, 대장간 사방 외벽 배치 및 손에 든 사진 콜라이더 격리** | 1. `CreateMemoryArchiveWall`에서 `GetComponent<BoxCollider>()` 호출로 인한 NullReference 예외 수정(`AddComponent<BoxCollider>()`로 변경). 2. 대장간 4방 외벽(`Forge_Enclosure_Walls`) 추가로 공방 내 어느 벽면이든 4.5m 거리에서 자유롭게 사진 부착 가능. 3. 손에 쥔 사진의 콜라이더를 비활성화하여 전방 레이캐스트 차단 현상 원천 해결. 4. 사진 전면 회전각(Z-축) 정상화로 플레이어와 벽면 양쪽에서 정방향 노출 완결 | `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs`, `07_Stage6Bootstrapper.cs`, `Assets/Scripts/Editor/SceneSetupHelper.cs` |
| 28 | 2026-10-26 21:00 | **6단계 핫픽스: New Input System 전면 통일 & 사진 감상 모달 종료 잠금 해제** | 1. `UnityEngine.Input.GetKeyDown` 호출로 발생하던 4,000회 이상의 `InvalidOperationException` 원천 박멸 (New Input System의 `Keyboard.current` 및 `Mouse.current`로 100% 교체). 2. 사진 감상 중 [E], [ESC], [Space], [Enter], 마우스 좌/우클릭 모두 즉시 정상 닫기 지원. 3. 감상 창이 닫히는 동일 프레임에서 벽면 사진과의 E키 재상호작용 방지(`WasClosedThisFrame`) 및 플레이어 이동/카메라 회전 잠금 연동 완료 | `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs`, `Assets/Scripts/Core/01_PlayerController.cs`, `Assets/Scripts/Core/02_CameraViewfinder.cs` |
| 29 | 2026-10-26 21:08 | **6단계 에디트 모드(Edit Mode) 영구 프랍/벽면 자동 배치 완결** | 1. `SceneSetupHelper`의 `AutoSetupScene`에 `stage6` 분기를 연결하여 에디터 진입/컴파일 시 대장간 4방 외벽(`Forge_Enclosure_Walls`)과 기억의 벽(`Wall_Forge_MemoryArchive`)이 자동으로 씬에 영구 생성 및 저장되도록 설정. 2. `Stage6Validator`에 `[ExecuteAlways]`를 부여하여 플레이 중이 아닐 때도 씬 뷰와 하이어라키에서 벽과 프랍들이 그대로 보이도록 완결. 3. 에디트 모드 안전 제거(`SafeDestroy`) 적용 | `Assets/Scripts/Editor/SceneSetupHelper.cs`, `Assets/Scripts/Core/08_Stage6Validator.cs`, `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs` |
| 30 | 2026-10-26 21:22 | **수동 초점 휠 감도 1/2 튜닝 (2.5m → 1.25m/틱)** | 휠 조작이 너무 빠르던 피드백을 반영하여 휠 1틱당 초점 이동량을 기존 2.5m에서 **1.25m(정확히 1/2)**로 감속 튜닝 완료. 스크립트 코드(`03_PostProcessingController.cs`) 및 `stage3`~`stage6` 모든 씬의 직렬화 값 동시 갱신 완료 | `Assets/Scripts/Core/03_PostProcessingController.cs`, `Assets/Scenes/stage3~6.unity` |
| 31 | 2026-10-27 19:45 | **7단계 다중 사진 연속 촬영 LIFO 스택 관리 및 최근 순차 벽면 부착 완결** | 1. 사진을 여러 번 연속 촬영해도 덮어씌워지지 않고 손에 든 사진 스택(`_handPhotos`)에 보관. 2. 손에 쥔 사진들이 카드 덱처럼 정돈되어 최신 사진이 맨 앞에 보이고 이전 사진들이 층위(Offset/Tilt)를 이루도록 레이어링 연출 구현. 3. 벽면에서 [E]키를 누를 때마다 **가장 최근에 촬영한 사진부터 하나씩 순서대로(LIFO)** 꺼내 벽에 부착 완결. 4. 동일 프레임 중복 부착 방지(`_lastPinFrame`) 및 남은 사진 장수 HUD 표시. 5. 신규 씬 `stage7.unity` 구축 및 빌드 세팅/부트스트래퍼/검증기 연동 완료 | `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs`, `07_Stage7Bootstrapper.cs`, `08_Stage7Validator.cs`, `SceneSetupHelper.cs`, `Assets/Scenes/stage7.unity` |
| 32 | 2026-10-27 19:59 | **사진 감상 모드 [Delete] 삭제 확인 팝업 및 [B] 만년필 자유 필기/드로잉 완결** | 1. **사진 삭제**: 감상 모드에서 `Delete` 입력 시 확인 다이얼로그 팝업 노출, `Delete`/`Enter` 시 벽면 3D 오브젝트 영구 제거 및 아카이브 갱신, `ESC` 취소 지원. 2. **만년필 자유 필기(드로잉)**: `B`키로 만년필 모드 토글, 560x700 캔버스에 마우스 드래그로 날짜, 제목, 서명, 그림을 자유 스케치. 3. **3D 월드 실시간 영구 동기화**: 3D 액자 전면 `Polaroid_InkOverlay` 쿼드를 통해 쓴 글씨가 벽면 액자에도 그대로 실시간 보존. 4. 잉크 3색(미드나잇블루, 세피아, 블랙), `C`키 전체 지우기 지원 | `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs`, `00_CoreArchitecture.cs`, `08_Stage7Validator.cs` |
| 33 | 2026-10-27 20:05 | **[X] 지우개 기능 추가 & 벽면 3D 폴라로이드 상시 가시화 핫픽스** | 1. **[X] 지우개(Eraser) 기능**: 감상 모드에서 `X`키를 누르면 지우개 모드로 전환(또는 B키 펜과 원터치 토글), 드래그한 영역의 만년필 잉크를 브러시 반경 단위로 부분 삭제. 2. 툴바 버튼 UI 및 단축키 연동 완결 | `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs`, `08_Stage7Validator.cs` |
| 34 | 2026-10-27 20:17 | **HDRP/Unlit 셰이더 프로퍼티(`_UnlitColorMap`) 바인딩 및 3D 폴라로이드 상시 가시화 완결** | 1. **흰 화면 원인 규명**: HDRP의 `HDRP/Unlit` 셰이더는 메인 텍스처 프로퍼티명이 `_BaseColorMap`이 아닌 `_UnlitColorMap`임. 이전 코드에서 `_UnlitColorMap`이 누락되어 텍스처가 전달되지 않고 기본 단색 화이트(White)가 노출되었던 문제 원천 해결. 2. `CreateSafePhotoMaterial` 및 `CreateSafeTransparentMaterial`에 `_UnlitColorMap`, `_UnlitColor`, `mat.mainTexture`, `_CullMode = 0`(양면 렌더링)을 정확히 바인딩. 3. `PolaroidPhoto`에 `EnsurePhotoTextureRendered()`를 추가하여 씬 진입/벽면 부착 시 텍스처 연결을 강제 갱신하고, 필기하지 않았을 때는 전면 잉크 쿼드 오버레이를 꺼두어(`enabled = false`) 3D 월드에서 캡처된 원본 사진이 100% 본래 색상과 밝기로 항상 선명하게 보이도록 완결 | `Assets/Scripts/Core/00_CoreArchitecture.cs`, `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs` |
| 35 | 2026-10-27 20:21 | **만년필 잉크 색상 팔레트 순서 변경 (1: 검정, 2: 빨강, 3: 파랑)** | 1. 사용자 피드백을 반영하여 만년필 잉크 색상 단축키 및 툴바 순서를 **1번: 검정(`Color(0.10, 0.10, 0.10)`), 2번: 빨강(`Color(0.85, 0.15, 0.15)`), 3번: 파랑(`Color(0.12, 0.25, 0.85)`)**으로 개편. 2. 기본 시작 색상을 1번(검정)으로 지정하고 툴바 UI 버튼 라벨 연동 완결 | `Assets/Scripts/Core/06_ScreenCaptureArchiver.cs` |
| 36 | 2026-10-27 20:28 | **8단계 아날로그 오디오 피드백(찰칵/벽부착/사각사각) 및 stage8 씬 구축 완결** | 1. **절차적 오디오 시스템(`ProceduralAudioSystem.cs`)**: 외부 오디오 에셋 종속 없이 수학적 파형 합성을 통해 고품질 사운드 실시간 생성. 2. **사진 촬영 "찰칵!"**: 미러 플립, 셔터막 주행, 스프링 래치 닫힘 4단계 기계식 셔터 사운드 연동. 3. **벽면 부착 "탁!/콕!"**: 황동 압정의 종이 관통 고음 탭과 나무 벽면 안착 타격감 사운드 연동. 4. **만년필 드로잉 "사각사각!"**: 감상 모드에서 마우스 드래그 속도에 반응하는 아날로그 종이 마찰음(및 지우개 "슥슥!") 연동. 5. 신규 씬 `stage8.unity` 구축 및 부트스트래퍼(`07_Stage8Bootstrapper.cs`), 자동 검증기(`08_Stage8Validator.cs`), 빌드 세팅 연동 완료 | `Assets/Scripts/Core/ProceduralAudioSystem.cs`, `06_ScreenCaptureArchiver.cs`, `07_Stage8Bootstrapper.cs`, `08_Stage8Validator.cs`, `SceneSetupHelper.cs`, `Assets/Scenes/stage8.unity` |
| 37 | 2026-10-27 20:38 | **실제 카메라 셔터 스튜디오 레코딩 오디오(`Camera_shutter.wav`) 탑재 및 교체** | 1. 전자 합성음의 한계를 넘어 실제 카메라의 찰칵 소리를 원하는 피드백을 반영하여 24-bit 44.1kHz 스튜디오 레코딩 기반의 진짜 카메라 셔터 오디오(`Assets/Resources/Audio/Camera_shutter.wav`)를 프로젝트에 탑재. 2. `ProceduralAudioSystem.cs`에서 `Resources.Load<AudioClip>("Audio/Camera_shutter")`를 통해 실제 셔터 사운드를 우선 재생하도록 교체 완료 | `Assets/Resources/Audio/Camera_shutter.wav`, `Assets/Scripts/Core/ProceduralAudioSystem.cs` |
| 38 | 2026-10-27 21:13 | **진짜 종이 사각사각 마찰음 개편 및 사진/드로잉 삭제 시 휴지통 버리기 사운드 탑재** | 1. **진짜 사각사각 필기음 개편**: 기존 단일 사인파 합성음을 원천 제거하고, 펜촉과 종이 섬유의 물리적 마찰(Stick-Slip 미세 스파이크, 2-폴 대역통과 필터, 고주파 텍스처 노이즈)에 기반한 4종의 고품질 사각사각 사운드(`Pen_scratch_0~3.wav`)를 제작 탑재하여 진짜 연필/만년필로 종이를 긁는 듯한 사실적인 필기 피드백 구현. 2. **휴지통 버리기 사운드 탑재**: 16-bit 44.1kHz 실제 종이 구김/폐기 오디오(`Paper_trash.wav`)를 탑재하고 `ProceduralAudioSystem.PlayTrashSound()` 구현. 3. **사운드 트리거 연동**: (1) 사진 감상 모드에서 폴라로이드 사진을 영구 삭제할 때(`DeleteInspectedPhoto`), (2) 브러시 드로잉 중 [C]키 또는 UI 버튼으로 전체 삭제할 때(`ClearDrawing`) 휴지통에 바스락 버리는 소리가 즉시 실시간 재생되도록 연동 완료. 4. 검증기 HUD에 휴지통 폐기 카운트 추가 | `Assets/Resources/Audio/Paper_trash.wav`, `Assets/Resources/Audio/Pen_scratch_0~3.wav`, `ProceduralAudioSystem.cs`, `06_ScreenCaptureArchiver.cs`, `08_Stage8Validator.cs` |

---

## 🔄 진행 중인 작업 (8단계 완료)
- [x] 폴라로이드 연속 촬영 LIFO 스택 & 최근 사진부터 순차 벽면 부착 완료
- [x] 감상 모드 [Delete] 삭제 확인 다이얼로그 및 벽면 제거 완료
- [x] 감상 모드 [B] 만년필 자유 필기/스케치 & 3D 액자 영구 동기화 완료
- [x] 감상 모드 [X] 지우개(Eraser) 기능 및 부분 지우기 완결
- [x] 감상 모드가 아닐 때도 벽에 걸린 3D 폴라로이드 사진이 상시 선명하게 보이도록 HDRP `_UnlitColorMap` 바인딩 완결
- [x] 만년필 잉크 색상 순서 개편 (1: 검정, 2: 빨강, 3: 파랑) 완료
- [x] 8단계 절차적 오디오 피드백 (벽면 부착 "탁!/콕!", 필기 "사각사각!") 완료
- [x] 진짜 실제 카메라 기계식 셔터 사운드(`Camera_shutter.wav`) 탑재 및 교체 완료
- [x] 진짜 종이 질감의 아날로그 사각사각 필기 사운드(`Pen_scratch_0~3.wav`) 개편 완료
- [x] 사진 영구 삭제 및 브러시 전체 삭제([C]키) 시 바스락거리는 휴지통 폐기 사운드(`Paper_trash.wav`) 연동 완료
- [ ] 사용자 기능 테스트 및 피드백 수렴

---

## 🔴 남은 단계 (Roadmap)

### 최종 통합 검증
- [ ] `07_GameBootstrapper.cs` — 씬 시작 시 단일 코드로 전체 시스템(00~08) 자동 빌드 및 바인딩
- [ ] 빈 씬에서도 단 한 번의 실행으로 1인칭 조작부터 폴라로이드 벽면 아카이빙 및 오디오까지 무결점 작동 검증
- [ ] `stage_final.unity` 씬 생성 및 보관

---

## 📁 파일 구조 현황

```text
Assets/
  Scenes/
    stage1.unity               ← [보존] 1단계 프로토타입 씬
    stage2.unity               ← [보존] 2단계 뷰파인더 & 책상 거치대 씬
    stage3.unity               ← [보존] 3단계 수동 초점 & 블룸 감성 연출 씬
    stage4.unity               ← [보존] 4단계 온기 아지랑이 신기루 씬
    stage5.unity               ← [보존] 5단계 영구 웜톤 라이팅 정착 씬
    stage6.unity               ← [보존] 6단계 폴라로이드 촬영 및 공간 아카이빙 씬
    stage7.unity               ← [보존] 7단계 연속 촬영 다중 사진 LIFO 아카이빙 씬
    stage8.unity               ← [완료] 8단계 절차적 오디오 피드백(찰칵/부착/사각사각) 씬
  Materials/
    HDRP/
      Mat_Forge_Floor.mat      ← 대장간 바닥 머티리얼
      Mat_Player_Coat.mat      ← 플레이어 의상 머티리얼
      Mat_Player_Skin.mat      ← 플레이어 스킨 머티리얼
      Mat_Camera_Body.mat      ← 빈티지 카메라 본체 머티리얼
      Mat_Camera_Lens.mat      ← 카메라 렌즈 금속/유리 머티리얼
      Mat_Workbench_Wood.mat   ← 대장간 책상 원목 상판 머티리얼
      Mat_Workbench_Iron.mat   ← 대장간 책상 주철 다리 머티리얼
  Resources/
    SwappablePrefabs/
      Player_Rig.prefab        ← 1단계 플레이어 프리팹
      Prop_CameraBox.prefab    ← 2단계 카메라 박스 프리팹
      Prop_Workbench.prefab    ← 대장간 책상 프리팹
  Scripts/
    Core/
      00_CoreArchitecture.cs   ← 이벤트 버스, 상태 머신, 머티리얼/셰이더 안전 팩토리
      01_PlayerController.cs   ← 1인칭 조작, 이동 물리, 카메라 피벗, 프리팹 바인딩
      02_CameraViewfinder.cs   ← FOV 35° 줌, 상호작용 레이캐스트, 뷰파인더 레티클
      03_PostProcessingController.cs ← HDRP DoF 수동 초점 조절 & 블룸 광채 상승 연출
      04_WarmthHazeSystem.cs   ← 온기 아지랑이 파티클 + 신기루 소멸/복원 + 웜톤 라이트
      05_PermanentLightingSystem.cs ← 셔터(LMB) 영구 웜톤 라이팅 정착 및 화이트 플래시
      06_ScreenCaptureArchiver.cs ← 화면 캡처, 3D 폴라로이드(LIFO 스택 관리), 벽면 부착 및 사진 감상
      CameraDeskStand.cs       ← 대장간 책상 카메라 거치/습득/반납 상호작용 컴포넌트
      07_Stage1Bootstrapper.cs ← 1단계 씬 자동 빌드
      07_Stage2Bootstrapper.cs ← 2단계 씬 자동 빌드
      07_Stage3Bootstrapper.cs ← 3단계 씬 자동 빌드
      07_Stage4Bootstrapper.cs ← 4단계 씬 자동 빌드
      07_Stage5Bootstrapper.cs ← 5단계 씬 자동 빌드
      07_Stage6Bootstrapper.cs ← 6단계 씬 자동 빌드
      07_Stage7Bootstrapper.cs ← 7단계 씬 자동 빌드
      07_Stage8Bootstrapper.cs ← 8단계 씬 자동 빌드 (찰칵/벽부착/사각사각 오디오 연동)
      08_Stage1Validator.cs    ← 1단계 자동 검증기
      08_Stage2Validator.cs    ← 2단계 자동 검증기
      08_Stage3Validator.cs    ← 3단계 자동 검증기
      08_Stage4Validator.cs    ← 4단계 자동 검증기
      08_Stage5Validator.cs    ← 5단계 자동 검증기
      08_Stage6Validator.cs    ← 6단계 자동 검증기
      08_Stage7Validator.cs    ← 7단계 자동 검증기 (연속 촬영 LIFO 스택 및 순차 벽면 부착 모니터링)
      08_Stage8Validator.cs    ← 8단계 자동 검증기 (절차적 오디오 피드백 모니터링)
      ProceduralAudioSystem.cs ← 실시간 수학적 합성 오디오 엔진 (찰칵/벽부착/사각사각)
    Editor/
      PrefabCreator.cs         ← 프리팹 생성 에디터 도구
      SceneSetupHelper.cs      ← stage1~stage8 씬 영구 배치 및 빌드 등록 도구
```

---

*마지막 업데이트: 2026-10-27 21:13 — 사각사각 필기 사운드 질감 개편 및 사진/드로잉 휴지통 버리기 사운드(Paper_trash.wav) 연동 완결*

