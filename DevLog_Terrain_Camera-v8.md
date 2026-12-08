# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v8`)
> 이전 로그: [DevLog_Terrain_Camera-v7.md](DevLog_Terrain_Camera-v7.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage13.unity` (기존 씬 유지, 사용자가 맞춰둔 VFX 위치·크기 100% 보존)
- **핵심 변경**: 단순 기본 점 이펙트(`0001.vfx`)에서 **유니티 6.3 HDRP 100% 호환 커스텀 2중 신기루 VFX(황금·신비빛 굽이치는 리본 + 반짝이는 빛 알갱이)** 로 업그레이드 완료

---

## ✅ 한 일 (Completed)

1. **커스텀 2중 신기루 VFX 에셋 제작 (`Assets/VFXs/`)** — 기존 `0001.vfx`는 백업으로 보존
   - **`Assets/VFXs/Textures/TX_Trail_A.png`** (+ `.meta`, GUID `ca534fdb5dbbc2a489dc93093edbb425`): 유니티 6.3 공식 리본 트레일 텍스처 배치
   - **`Assets/VFXs/WarmthMirage_Ribbons.vfx`** (1겹 — 메인 신기루 리본, 유니티 6.3 공식 `MultiStripsSpawnRate` 기반 커스텀):
     - 6가닥의 빛 리본이 3D 바람결(Curl 노이즈)을 타고 부드럽게 굽이치며 피어오름
     - 색상 그라디언트를 **따뜻한 호박빛·황금빛 → 몽환적인 진주빛·은은한 라벤더빛** HDR 발광으로 조율 (HDRP 블룸 + 소프트 파티클 경계 처리)
     - 대장간 화로·모루·흔들의자 크기에 맞춰 중심 `(0,0,0)` 정렬, 스폰 폭(`-0.35~0.35m`), 상승 속도(`1.05`), 리본 굵기(`0.42`), 투명도(`2.6`) 차분하게 튜닝
   - **`Assets/VFXs/WarmthMirage_Motes.vfx`** (2겹 — 떠다니는 추억의 빛 알갱이, 유니티 6.3 공식 `Simple_Loop` + 내장 `Sparkle.tga` 기반 커스텀):
     - 기존 `0001.vfx`의 어긋난 좌표 오프셋(`z=1.08m`)과 아래로 떨어지는 중력(`-9.81`) 문제를 완전히 제거하고 중심 `(0, 0.15, 0)` 정렬 + 부드러운 상승 부력(`+0.18`) 적용
     - 따뜻한 금빛·꿀빛·은은한 복숭아 진주빛의 별빛 알갱이가 리본 사이로 천천히 떠오르며 자연스럽게 페이드 인/아웃

2. **`04_WarmthHazeSystem-v14.cs` 업그레이드 (기존 `.meta` GUID `63f4991cd34eb6042b80dc880d9e80af` 100% 유지)**
   - 기본 신기루 이펙트를 `WarmthMirage_Ribbons.vfx` (1겹) + `WarmthMirage_Motes.vfx` (2겹)로 자동 연결
   - 2겹(`VFX_WarmthMotes`)을 `VFX_WarmthMirage`의 자식 오브젝트로 배치하여 씬에서 **`VFX_WarmthMirage` 하나만 움직여도 두 겹이 같이 이동/확대**되도록 구성
   - 인스펙터에서 1겹/2겹 VFX 교체, 2겹 켜기/끄기(`enableSparkleMotesLayer`), 구버전 `0001.vfx` 자동 업그레이드 옵션 제공
   - `WarmthSpotTarget.ApplyVisibility` 보강: 접근 소멸(2.5m) 및 우클릭 카메라 조준 숨김 시 부모·자식 두 겹 VFX가 동시에 깔끔하게 꺼지고 다시 피어오르도록 처리

3. **`SceneSetupHelper.cs` 연동**
   - `stage13.unity` 로드 시 및 메뉴 `WarmthViewfinder > Setup stage13 (고퀄 프랍 + 2중 신기루 VFX 영구 배치)` 실행 시, 기존 `VFX_WarmthMirage`의 위치·회전·크기를 100% 보존하면서 새 2중 신기루 VFX를 영구 배치 및 저장

4. **피드백 루프 검증 완료**
   - `WarmthMirage_Ribbons.vfx` (46 GUIDs, 22 JSON 블록), `WarmthMirage_Motes.vfx` (29 GUIDs, 8 JSON 블록) — JSON 문법 오류 0건, 누락 GUID 0건
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 통과 (`Exit Code: 0`, 컴파일 에러 0건)

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 **`Assets/Scenes/stage13.unity`** 열기/복귀 후 새 2중 신기루 VFX(황금·신비빛 리본 + 반짝이 빛 알갱이) 확인 (자동 적용되며, 필요 시 상단 메뉴 `WarmthViewfinder > Setup stage13 (고퀄 프랍 + 2중 신기루 VFX 영구 배치)` 클릭)
- [ ] 3개 스팟 위치·크기 취향에 맞게 미세 조정 후 플레이 테스트 (접근 소멸, 카메라 조준 숨김, 3스팟 완료 후 1번 BGM 전환 및 할아버지 편지/사진 엔딩)
- [ ] (선택) `WarmthMirage_Ribbons.vfx` / `WarmthMirage_Motes.vfx` 더블클릭 시 VFX Graph 창에서 색상·밀도 자유 튜닝 가능
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 정리
