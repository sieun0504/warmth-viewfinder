# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v10`)
> 이전 로그: [DevLog_Terrain_Camera-v9.md](DevLog_Terrain_Camera-v9.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage13.unity` (기존 씬·배치 위치 유지)
- **핵심 변경**:
  1. **카메라 촬영(셔터) 먹통 버그 근본 수정** (`PermanentLightingSystem` 클래스 선언 순서 복구 + `Main Camera` 불필요 `BoxCollider` 자동 제거)
  2. **3스팟 별빛·빛망울 신기루 VFX 시인성 대폭 강화** (HDRP 물리 노출 기준 밝기 약 14~15배 상향 + 크기 2~2.4배 확대 + 개수 2배 증가 + 십자 빛줄기 보강)

---

## ✅ 한 일 (Completed)

1. **카메라 촬영 기능 복구 (`05_PermanentLightingSystem-v11.cs` + `SceneSetupHelper.cs`)**
   - **원인**: v10에서 `GrandpaEndingInteractable` 클래스를 파일 맨 위에 선언하면서, Unity `fileID: 11500000`이 `Main Camera`의 `PermanentLightingSystem` 대신 `GrandpaEndingInteractable`로 매핑되어 좌클릭 셔터 입력이 동작하지 않고 `Main Camera`에 `BoxCollider`가 자동 추가됨
   - **해결**:
     - `05_PermanentLightingSystem-v11.cs` (기존 `.meta` GUID `67637497aa827da48833987dfcc38f33` 100% 보존): `PermanentLightingSystem`을 **1번째 최상단 클래스**로 복원, `GrandpaEndingInteractable`을 하단으로 이동 및 `[RequireComponent(typeof(BoxCollider))]` 제거
     - `PermanentLightingSystem.Awake()` 및 `SceneSetupHelper.SetupStage13PermanentPropsAndVfx()`에 `Main Camera`의 잘못 붙은 `BoxCollider` / `GrandpaEndingInteractable` 자동 제거 및 `PermanentLightingSystem` 자동 복구 안전장치 추가

2. **3스팟 따뜻한 별빛·빛망울 신기루 시인성 대폭 강화 (`Assets/VFXs/`)**
   - **`TX_StarFlare_Cross.png`**: 원거리(8~12m)에서도 십자 별빛이 얇아져 보이지 않도록 중심광과 가로·세로 십자 빛줄기를 도톰하고 또렷하게 보강
   - **`WarmthMirage_Ribbons.vfx`** (1겹 따뜻한 십자 별빛 퐁퐁):
     - HDRP 발광 밝기 약 15배 상향 (`r: 52, g: 44, b: 26` → `r: 45, g: 33, b: 16` → `r: 28, g: 19, b: 10`)
     - 크기 2배 확대 (`0.56 → 1.15`), 생성량 2배 이상 증가 (`6.5 → 14`), 바닥 범위(`radius 0.58m`) 및 상승 속도 강화
   - **`WarmthMirage_Motes.vfx`** (2겹 따뜻한 동글동글 빛망울 퐁퐁):
     - HDRP 발광 밝기 약 14배 상향 (`r: 36, g: 29, b: 16` → `r: 30, g: 22, b: 11` → `r: 18, g: 13, b: 7`)
     - 크기 2.4배 확대 (`0.18 → 0.44`), 생성량 증가 (`18 → 34`), 바닥 범위(`radius 0.68m`) 및 상승 속도 강화

3. **피드백 루프 검증 완료**
   - `WarmthMirage_Ribbons.vfx`, `WarmthMirage_Motes.vfx` — `blendMode: 0 (Additive)`, JSON 오류 0건, 누락 GUID 0건
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 빌드 검증 통과 (`Exit Code: 0`, 에러 0건)
   - `05_PermanentLightingSystem-v11.cs` 1번째 클래스 `PermanentLightingSystem` 확인 및 GUID `67637497aa827da48833987dfcc38f33` 보존 확인

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터 **`Assets/Scenes/stage13.unity`** 플레이 테스트:
  - 3개 스팟에서 따뜻한 십자 별빛 + 동글동글 빛망울이 멀리서도 또렷하게 퐁퐁 피어오르는지 확인
  - 우클릭 조준 + 좌클릭 셔터 촬영(찰칵 소리, 플래시, 스팟 온기 영구 정착, 폴라로이드 썸네일 저장) 정상 동작 확인
  - 3스팟 모두 촬영 후 1번 BGM 전환 → 작업대 위 할아버지의 편지/사진 발견 → 엔딩 확인
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 정리
