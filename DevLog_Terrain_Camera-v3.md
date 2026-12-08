# 개발 로그 — 할아버지의 대장간과 온기의 뷰파인더 (`DevLog_Terrain_Camera-v3`)
> 이전 로그: [DevLog_Terrain_Camera-v2.md](DevLog_Terrain_Camera-v2.md)

---

## 🟢 현재 상태 (2026-12-03)
- **작업 씬**: `Assets/Scenes/stage12.unity` (`stage11.unity` 원본 보존 상태 유지, 빌드 세팅 등록 완료)
- **핵심 변경**: 대장간 3대 온기 스팟(화로·모루·흔들의자)을 커스텀 프로시저럴 3D 메쉬 및 다중 재질 디테일 모델로 업그레이드 완료

---

## ✅ 한 일 (Completed)

1. **롤백용 `Assets/Scenes/stage12.unity` 생성 및 빌드 등록**
   - `Assets/Scenes/stage11.unity`를 보존한 채 `Assets/Scenes/stage12.unity`를 복제 생성 (GUID: `c8cf962dd2e540a0b68ea567c62f6c8e`)
   - `ProjectSettings/EditorBuildSettings.asset`에 `stage12.unity` 등록 완료

2. **`04_WarmthHazeSystem-v10.cs` — 3대 스팟 고퀄리티 프로시저럴 모델링 업그레이드 (기존 `.meta` GUID 및 `WarmthViewfinder.Core` 유지)**
   - **원인**: 기존 3개 스팟이 단순 큐브 3~4개, 원통 1개로만 이루어져 프로토타입 느낌이 강했음
   - **해결**:
     - **화로(`Spot_0_Furnace`)**: 계단식 석조 기단, 개별 코너 벽돌 블록, 그을음 내벽, 철제 프레임과 황동 리벳, 석쇠와 다면체 숯/석탄 덩어리(HDRP Emissive 자체 발광), 사다리꼴 테이퍼드 후드(`BuildTaperedBoxMesh`), 굴뚝 & 굴뚝 갓(Cap), 가죽/목재 풀무(Bellows) & 부지깽이 디테일 구현
     - **모루(`Spot_1_Anvil`)**: 참나무 껍질/심재 2톤 통나무 받침대 + 철제 보강 밴드 2줄 & 리벳 + 사다리꼴 고정 발판 + **커스텀 런던 패턴 단조 모루 메쉬(`BuildLondonAnvilMesh` — 잘록한 허리, 평면 작업대, 뿔, 힐)** + 폴리싱된 작업면(Hardy/Pritchel 구멍) + 쇠망치와 달궈진 단조 막대 소품 구현
     - **흔들의자(`Spot_2_RockingChair`)**: **둥근 곡선 록커 레일(`BuildCurvedArcRailMesh`)**, 원통형 다리와 가로 보강목, 좌판 쿠션, 6개 수직 살대(Spindles)와 크레스트 레일 등받이, 팔걸이, 등받이에 걸친 따뜻한 무릎담요 디테일 + 선택적 잔잔한 흔들림(`enableRockingChairSway`) 구현
     - **자동 업그레이드**: `UpgradeAllLegacySpotsInScene`이 기존 구버전 큐브 스팟의 위치·아지랑이·조명·콜라이더는 유지한 채 외형만 새 디테일 모델로 자동 교체
     - **튜닝 항목 정리**: `disappearDistance`, `reappearDistance`, `hazeEmissionMultiplier`, `baseTargetIntensity`, `fixedEndIntensity`, `warmthLightRange`, `furnaceEmberGlowIntensity`, `enableRockingChairSway`, `rockingSwayAngle`, `rockingSwaySpeed`

3. **`Assets/Scripts/Editor/SceneSetupHelper.cs` — 에디터 씬 뷰 자동 업그레이드 및 메쉬 에셋 저장**
   - `stage12` 씬을 열거나 메뉴(`WarmthViewfinder/Upgrade 3대 스팟 고퀄리티 모델링 적용`)를 실행하면 에디트 모드에서도 즉시 3대 스팟이 업그레이드되고 커스텀 메쉬(`Proc_*`)가 `Assets/Models/Procedural/*.asset`에 영구 저장되도록 구현

4. **피드백 루프 검증 완료**
   - `04_WarmthHazeSystem-v10.cs` (`open=136 close=136 balanced=True`), `SceneSetupHelper.cs` (`open=133 close=133 balanced=True`) 중괄호 정합성 통과
   - Unity `6000.6.0f1` 내장 Roslyn 컴파일러(`csc.dll`)로 `Assembly-CSharp` 및 `Assembly-CSharp-Editor` 전체 빌드 검증 통과 (`Exit Code: 0`, 컴파일 에러 0건, 중복 클래스 0건)
   - `stage12.unity` 내 3대 스팟 `WarmthSpotTarget` GUID(`63f4991cd34eb6042b80dc880d9e80af`) 참조 일치 확인

---

## 🔄 남은 일 (Next Steps & Todo)

- [ ] Unity 에디터에서 **`Assets/Scenes/stage12.unity`**를 열고 3대 스팟(화로·모루·흔들의자) 외형 및 플레이 시 아지랑이·조명·사진 촬영 확인
- [ ] (보류 중) `.exe` 빌드 시 `BGMAudioController` 음원(`Assets/sound/`) `Resources/Sound/` 배치 또는 씬 직접 배치
- [ ] (최종 통합) `07_GameBootstrapper.cs` 단일 통합 부트스트래퍼 및 `stage_final.unity` 구축, 3대 스팟 완료 후 엔딩 연출
