# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v7`)
> 이전 로그: [DevLog_Terrain_Camera-v6.md](DevLog_Terrain_Camera-v6.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage13.unity` (씬 추가 없이 기존 `stage13`에서 이어서 진행)
- **핵심 변경**: BGM 2번 기본 → 3스팟 완료 시 1번 전환(감상 시만 3번) 로직 및 작업대 위 '할아버지의 편지와 오래된 사진' 발견 → 엔딩 연출 구현 완료

---

## ✅ 한 일 (Completed)

1. **`BGMAudioController-v12.cs` — BGM 서사 전환 로직 구현 (기존 `.meta` GUID 및 `defaultReferences` 3곡 연결 100% 보존)**
   - **기본 상태 (3스팟 모두 찍기 전)**: `2번 노래(2.mp3)`를 기본 재생 (탐색·조준 공통)
   - **폴라로이드 확대 감상 시에만**: `3번 노래(3 (2).mp3)`로 부드럽게 전환
   - **3가지 스팟 모두 촬영 및 영구 정착 완료 시**: `NotifyAllSpotsCompleted()`로 `1번 노래(1.mp3)`로 부드럽게 크로스페이드 전환
   - 볼륨(`masterVolume`, `defaultTrack2Volume`, `allSpotsTrack1Volume`, `inspectingTrack3Volume`) 및 전환 속도(`fadeSpeed`, `scheduledStartDelay`) 인스펙터 튜닝 프로퍼티 정리

2. **`05_PermanentLightingSystem-v10.cs` — 할아버지의 편지 & 사진 발견(방안 A) 및 엔딩 구현 (기존 `.meta` GUID 및 `WarmthViewfinder.Core` 유지)**
   - 3개 스팟(화로·모루·흔들의자)이 모두 영구 정착되면:
     - `BGMAudioController.NotifyAllSpotsCompleted()` 호출 (1번 노래 전환)
     - 대장간 작업대(`Prop_Workbench`) 위에 밀랍 인장 편지 봉투 + 할아버지가 나를 찍은 오래된 폴라로이드 사진 + 맥동하는 따뜻한 황금빛 포인트 라이트(`Grandpa_LetterAndPhoto`, `GrandpaEndingInteractable`)가 자동 등장
     - 화면 상단에 *"대장간에 모든 온기가 돌아왔습니다... 작업대 위에 할아버지의 편지와 오래된 사진이 놓여 있습니다."* 알림 배너 표시
   - 작업대로 걸어가 `[E]`로 확인 시:
     - **1페이지 (`ReadingLetter`)**: 화로·모루·흔들의자의 추억과 할아버지가 대장간을 아꼈던 이유를 담은 편지 + 할아버지가 찍은 오래된 폴라로이드 사진 표시 (`grandpaPhotoTexture` 미지정 시 따뜻한 기본 빈티지 폴라로이드 자동 생성)
     - **2페이지 (`EndingCredits`)**: 페이드인 엔딩 타이틀·추억 요약·엔딩 인사 표시 (`편지 다시 읽기` / `대장간 계속 둘러보기` 지원)
   - 인스펙터에서 편지 제목/본문, 사진 이미지(`grandpaPhotoTexture`), 사진 캡션, 엔딩 문구, 작업대 위 배치 좌표(`letterSpawnOffsetOnWorkbench`), 빛 밝기 등 모두 직접 튜닝 가능

3. **피드백 루프 검증 완료**
   - `BGMAudioController-v12.cs` (`29/29`), `05_PermanentLightingSystem-v10.cs` (`97/97`) 중괄호 일치, 중복 `public class` 0건
   - `BGMAudioController-v12.cs.meta`의 `bgmExploring`(1.mp3), `bgmAiming`(2.mp3), `bgmInspecting`(3 (2).mp3) 기본 연결 유지 확인
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 통과 (`Exit Code: 0`, 컴파일 에러 0건)

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 **`Assets/Scenes/stage13.unity`** 플레이 테스트:
  - 시작 시 2번 노래 재생 확인 → 벽 폴라로이드 감상 시 3번 노래 전환 확인
  - 화로·모루·흔들의자 3곳을 모두 촬영해 온기 정착 완료 시 1번 노래 전환 + 작업대 위 편지/사진 등장 확인
  - 작업대 위 편지 `[E]`로 읽어보기 → 엔딩 화면 → `대장간 계속 둘러보기` 확인
- [ ] (선택) `Main Camera`의 `PermanentLightingSystem` 인스펙터에서 `Grandpa Photo Texture`에 원하시는 일러스트/사진 이미지 넣기 및 편지 글귀 다듬기
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 정리
