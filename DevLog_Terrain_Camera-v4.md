# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v4`)
> 이전 로그: [DevLog_Terrain_Camera-v3.md](DevLog_Terrain_Camera-v3.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage13.unity` (`stage12.unity` 원본 보존 상태 유지, 빌드 세팅 등록 완료)
- **핵심 변경**: 대장간 3대 스팟의 신기루 아지랑이를 `Assets/VFXs/0001.vfx` (`VisualEffect`)로 교체 완료

---

## ✅ 한 일 (Completed)

1. **롤백용 `Assets/Scenes/stage13.unity` 생성 및 빌드 등록**
   - `Assets/Scenes/stage12.unity`를 보존한 채 `Assets/Scenes/stage13.unity`를 복제 생성 (GUID: `f21e94aecc944b48902044eeefdbf5c5`)
   - `ProjectSettings/EditorBuildSettings.asset`에 `stage13.unity` 등록 완료

2. **`04_WarmthHazeSystem-v11.cs` — `0001.vfx` 기반 신기루 VFX 연동 (기존 `.meta` GUID 및 `WarmthViewfinder.Core` 유지)**
   - `UnityEngine.VFX.VisualEffect` 지원 추가 (`WarmthSpotTarget.hazeVfx`, `AttachVfx`)
   - 3대 스팟(화로·모루·흔들의자)의 기존 `FX_WarmthHaze`(`ParticleSystem`)를 `VFX_WarmthMirage` (`VisualEffect` + `Assets/VFXs/0001.vfx`)로 자동 교체 (`ReplaceAllSpotsWithVfx`)
   - **기존 신기루 규칙 100% 유지**:
     - 거리 `2.5m` 이하 접근 시 `vfx.Stop()`으로 자연스럽게 소멸, `2.65m` 이상 이탈 시 `vfx.Play()`로 복원
     - 우클릭 1인칭 카메라 조준 시 `clearVfxImmediatelyOnAim` 설정에 따라 즉시 숨김(`Stop + Reinit + enabled=false`)
   - 인스펙터 튜닝 항목(`mirageVfxAsset`, `replaceParticleWithVfxOnStart`, `vfxLocalOffset`, `vfxLocalScale`, `clearVfxImmediatelyOnAim`) 정리 및 한글 설명 추가

3. **`Assets/Scripts/Editor/SceneSetupHelper.cs` — 에디터 `stage13` 자동 VFX 배치**
   - `stage13` 씬을 열면 에디트 모드에서도 자동으로 `0001.vfx`가 3대 스팟에 부착 및 저장되도록 연결
   - 수동 실행 메뉴 `WarmthViewfinder/Replace 3대 스팟 신기루를 0001.vfx로 교체` 추가

4. **피드백 루프 검증 완료**
   - `04_WarmthHazeSystem-v11.cs` (`open=157 close=157 balanced=True`), `SceneSetupHelper.cs` (`open=137 close=137 balanced=True`) 중괄호 정합성 통과
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 통과 (`Exit Code: 0`, 컴파일 에러 0건, 중복 클래스 0건)

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 **`Assets/Scenes/stage13.unity`**를 열고 3대 스팟의 `0001.vfx` 신기루 위치(`vfxLocalOffset`)·크기(`vfxLocalScale`) 확인 및 플레이 테스트
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치 또는 씬 직접 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 구축, 3대 스팟 완료 후 엔딩 연출
