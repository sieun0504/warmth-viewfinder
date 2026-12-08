# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v5`)
> 이전 로그: [DevLog_Terrain_Camera-v4.md](DevLog_Terrain_Camera-v4.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage13.unity`
- **핵심 변경**: `0001.vfx` 신기루 이펙트가 가까이 접근하거나 카메라 조준(1인칭) 시에도 화면에 남아있던 버그 수정 완료

---

## ✅ 한 일 (Completed)

1. **`04_WarmthHazeSystem-v12.cs` — `VisualEffect` 숨김/표시 로직 수정 (기존 `.meta` GUID 및 `WarmthViewfinder.Core` 유지)**
   - **원인**: `VisualEffect.Stop()` / `enabled = false`만 호출하면 같은 오브젝트의 `VFXRenderer`가 이미 생성된 GPU 입자를 계속 렌더링하며, `Reinit()` 호출 시 `OnPlay` 이벤트가 재실행되는 문제가 있었음
   - **해결**:
     - 숨김(`visible == false`) 시: `Stop()` 후 `VFX_WarmthMirage` 게임오브젝트 자체를 `SetActive(false)`로 꺼서 **2.5m 이내 접근 시**와 **우클릭 카메라 조준 시** 모두 즉시 완전히 사라지도록 수정
     - 복원(`visible == true`) 시: `SetActive(true)` + `enabled = true` + `Reinit()` + `Play()`로 깔끔하게 다시 피어오르도록 처리
     - 접근 소멸 시 서서히 흩어진 뒤 꺼지게 조절할 수 있는 `closeFadeOutDelay` 튜닝 프로퍼티(기본 `0`초 = 즉시 소멸) 추가

2. **피드백 루프 검증 완료**
   - `04_WarmthHazeSystem-v12.cs` 중괄호 정합성 통과 (`open=162 close=162 balanced=True`, 중복 클래스 0건)
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 통과 (`Exit Code: 0`, 컴파일 에러 0건)

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 **`Assets/Scenes/stage13.unity`** 재컴파일 후 플레이 테스트 (2.5m 이내 접근 시 소멸, 이탈 시 복원, 우클릭 카메라 모드 시 숨김 확인)
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치 또는 씬 직접 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 구축, 3대 스팟 완료 후 엔딩 연출
