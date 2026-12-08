# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v9`)
> 이전 로그: [DevLog_Terrain_Camera-v8.md](DevLog_Terrain_Camera-v8.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage13.unity` (기존 씬·스크립트·VFX 배치 위치 100% 그대로 유지)
- **핵심 변경**: 불길처럼 보이던 주황 리본을 제거하고, **참고 이미지 스타일의 따뜻한 십자 별빛 + 동글동글 빛망울(보케)이 바닥에서 위로 퐁퐁 피어오르는 2중 신기루 VFX**로 전면 교체 완료

---

## ✅ 한 일 (Completed)

1. **전용 고해상도 반짝이 텍스처 2종 직접 제작 (`Assets/VFXs/Textures/`)**
   - **`TX_StarFlare_Cross.png`** (512×512 Straight-Alpha PNG, GUID `9a6e1c43fa5d6082c7304ead126f5b34`):
     - 밝은 중심광 + 길고 가느다란 십자(4방향) 빛줄기 + 은은한 대각선 잔광 + 주변을 감싸는 미니 보케 및 별가루
   - **`TX_SoftBokeh_Orb.png`** (512×512 Straight-Alpha PNG, GUID `ab7f2d540b6e7193d8415fbe23706c45`):
     - 부드럽고 몽글몽글하게 퍼지는 원형 빛망울(보케) 글로우

2. **2중 신기루 VFX 전면 교체 (기존 GUID 유지 → 스크립트 수정 0개)**
   - **1겹 — 따뜻한 십자 별빛 퐁퐁 (`Assets/VFXs/WarmthMirage_Ribbons.vfx`)**:
     - 기존 불꽃 리본 구조 제거, **빛 합성(`Additive`, `blendMode: 0`)** 기반 별빛 이미터로 교체
     - 납작한 바닥 원반(`radius 0.46m`)에서 십자 별빛이 **빠르게 퐁! 커지며 등장 → 공중에서 한 번 더 반짝이며 천천히 상승 → 사르르 소멸**
     - 색감: 따뜻한 순백~아이보리 중심 → 샴페인 골드 → 은은한 살구 크림빛
   - **2겹 — 따뜻한 빛망울 & 별가루 퐁퐁 (`Assets/VFXs/WarmthMirage_Motes.vfx`)**:
     - `TX_SoftBokeh_Orb.png` + **빛 합성(`Additive`)** 적용
     - 따뜻한 밀크 골드·햇살 크림빛의 동그란 빛망울들이 십자 별빛 사이로 바닥에서 함께 퐁퐁 떠오름

3. **검증 완료**
   - 텍스처 2종 어두운 배경 합성 시각 검사 통과 (검은 테두리 없음, 선명한 십자광·부드러운 보케 확인)
   - `WarmthMirage_Ribbons.vfx`, `WarmthMirage_Motes.vfx` 모두 `blendMode: 0 (Additive)`, JSON 문법 오류 0건, 누락 GUID 0건 검증 통과

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 **`Assets/Scenes/stage13.unity`** 확인 — 3개 스팟에서 따뜻한 십자 별빛 + 동글동글 빛망울이 바닥에서 퐁퐁 피어오르는지 확인
- [ ] 크기/밀도/속도 미세 조정이 필요하면 추가 피드백 반영 (또는 VFX 파일 더블클릭으로 직접 조절 가능)
- [ ] 플레이 테스트: 접근 소멸(2.5m), 카메라 조준 숨김, 3스팟 완료 후 1번 BGM 전환 및 할아버지 편지/사진 엔딩 확인
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 정리
