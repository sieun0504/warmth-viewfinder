# 할아버지의 대장간과 온기의 뷰파인더 - 코드-퍼스트 구현기획서

> **문서 개요**  
> 본 기획서는 Unity 6.3 HDRP 기반의 1인칭 감성 힐링 게임 **'할아버지의 대장간과 온기의 뷰파인더'**를 개발하기 위한 **코드-퍼스트(Code-First) & 의존성 기반(Dependency-Driven) 구현 명세서**입니다.  
> 인공지능(AntiGravity, Cursor, Claude Code 등 Agentic IDE)이 유니티의 GUI/인스펙터 의존성 및 순환 논리 오류 없이 단계별로 정확히 프로젝트를 빌드할 수 있도록 최적화되었습니다.

---

## 1. 개발 배경 및 3대 핵심 원칙

### 1.1 개발 배경
유니티 엔진의 GUI 기반 개발 방식(인스펙터 창에서의 마우스 드래그 앤 드롭, 오브젝트 수동 연결 등)은 AI 가 피드백 루프를 형성하기 어렵게 만듭니다. 본 프로젝트는 **코드-퍼스트 기법**을 적용하여 코드가 스스로 컴포넌트를 검색 및 연결하고 씬 환경을 자동 구성하도록 설계합니다.

### 1.2 3대 핵심 개발 원칙

1. **의존성 기반 순차 구현 (Dependency-Driven Implementation Order)**
   - 개발 요소 간 단방향 의존성을 정의하고, 00번부터 07번까지 엄격한 순서에 따라 작성합니다.
   - AI가 이전 구현 단계의 코드 레퍼런스를 참조하면서 순차적으로 빌드하여 논리가 꼬이는 현상을 방지합니다.

2. **코드-퍼스트 & 마우스 드래그 최소화 (Code-First & Inspector Minimization)**
   - 인스펙터 참조 바인딩 대신 `RequireComponent`, `FindFirstObjectByType`, `AddComponent` 및 `[RuntimeInitializeOnLoadMethod]`를 활용해 코드가 자율적으로 작동 환경을 구축합니다.
   - 단일 폴더(`Assets/Scripts/Core/`)에 **8개의 모듈형 스크립트**로 나누어 관리하여 AI 맥락 유지(Context Window) 효율성을 극대화합니다.

3. **독립성과 견고성을 갖춘 모듈형 아키텍처 (Decoupled & Robust Architecture)**
   - 최상위 레벨의 이벤트 버스(`GameEvents`)와 인터페이스(`IInteractable`, `ISpotTarget`)를 통해 모듈 간 결합도를 최소화합니다.
   - 추후 경량 AI(Chrome AI 등)가 단일 C# 스크립트 파일만 수정하더라도 프로젝트 전체 시스템이 깨지지 않고 안전하게 연동됩니다.

---

## 2. 모듈 의존성 파이프라인 및 파일 구조

### 2.1 단일 폴더 파일 구조
```text
Assets/
 └── Scripts/
      └── Core/
           ├── 00_CoreArchitecture.cs
           ├── 01_PlayerController.cs
           ├── 02_CameraViewfinder.cs
           ├── 03_PostProcessingController.cs
           ├── 04_WarmthHazeSystem.cs
           ├── 05_PermanentLightingSystem.cs
           ├── 06_ScreenCaptureArchiver.cs
           └── 07_GameBootstrapper.cs
```

### 2.2 모듈 간 단방향 의존성 흐름도
```text
[00_CoreArchitecture.cs] (시스템 코어 & 이벤트 버스)
       │
       ├─► [01_PlayerController.cs] (1인칭 이동 & 입력)
       │         │
       │         └─► [02_CameraViewfinder.cs] (메인 카메라 FOV 줌 & 시점 이동)
       │                   │
       ├─► [03_PostProcessingController.cs] (HDRP 수동 초점 & 블룸)
       ├─► [04_WarmthHazeSystem.cs] (스팟 감지 & 아지랑이 토글)
       │         │
       ├─► [05_PermanentLightingSystem.cs] (셔터 입력 & 영구 라이팅 정착)
       ├─► [06_ScreenCaptureArchiver.cs] (폴라로이드 캡처 & 벽면 부착)
       │
       └─► [07_GameBootstrapper.cs] (씬 자동 구축 및 코드 바인딩)
```

---

## 3. 단계별 C# 스크립트 상세 구현 명세

---

### Step 0. `00_CoreArchitecture.cs`
- **의존성**: 없음 (프로젝트 최고위 기반 모듈)
- **주요 역할**: 상태 열거형, 중앙 이벤트 버스, 공통 인터페이스 정의
- **상세 명세**:
  ```csharp
  // 1. 플레이어 상태 열거형
  public enum PlayerStateType { Exploring, Aiming }

  // 2. 디커플링을 위한 중앙 이벤트 버스 (C# Action)
  public static class GameEvents
  {
      public static event System.Action<PlayerStateType> OnPlayerStateChanged;
      public static event System.Action OnShutterPressed;
      public static event System.Action<int> OnSpotLightFixed; // spotId
      public static event System.Action<UnityEngine.Texture2D> OnPolaroidCaptured;
      public static event System.Action<bool> OnHazeToggled;

      public static void RaisePlayerStateChanged(PlayerStateType state) => OnPlayerStateChanged?.Invoke(state);
      public static void RaiseShutterPressed() => OnShutterPressed?.Invoke();
      public static void RaiseSpotLightFixed(int id) => OnSpotLightFixed?.Invoke(id);
      public static void RaisePolaroidCaptured(UnityEngine.Texture2D tex) => OnPolaroidCaptured?.Invoke(tex);
      public static void RaiseHazeToggled(bool active) => OnHazeToggled?.Invoke(active);
  }

  // 3. 상호작용 및 스팟 인터페이스
  public interface IInteractable
  {
      void Interact();
  }

  public interface ISpotTarget
  {
      int SpotId { get; }
      bool IsTargeted { get; }
      UnityEngine.Vector3 Position { get; }
  }
  ```

---

### Step 1. `01_PlayerController.cs`
- **의존성**: `00_CoreArchitecture`
- **주요 역할**: 1인칭 탐색 이동(WASD, Shift 달리기, Space 점프, C 앉기) 및 조작 상태 전환
- **상세 명세**:
  - `RequireComponent(typeof(CharacterController))`를 사용하여 컴포넌트 자동 보장.
  - 마우스 회전 수신 및 `Cursor.lockState = CursorLockMode.Locked` 제어.
  - 우클릭(RMB) 입력 시 `GameEvents.RaisePlayerStateChanged(PlayerStateType.Aiming)` 호출.
  - `Aiming` 상태 전환 시 플레이어 이동 속도를 감속하거나 고정하여 뷰파인더 집중 환경 유도.

---

### Step 2. `02_CameraViewfinder.cs`
- **의존성**: `00_CoreArchitecture`, `01_PlayerController`
- **주요 역할**: 단일 메인 카메라(`Camera.main`) 중심의 뷰파인더 줌인/줌아웃 연출
- **상세 명세**:
  - `Exploring` 모드: 기본 FOV(60도), 기본 1인칭 눈높이 위치.
  - `Aiming` 모드: FOV 35도로 줌인, 카메라 피벗 위치로 `Vector3.Lerp` 이동.
  - 별도의 시네마틱 패키지(Cinemachine) 없이 코드로 카메라 FOV 및 Transform 매끄럽게 보정.
  - `GameEvents.OnPlayerStateChanged` 이벤트를 구독하여 카메라 전환을 자동 처리.

---

### Step 3. `03_PostProcessingController.cs`
- **의존성**: `00_CoreArchitecture`, `02_CameraViewfinder`
- **주요 역할**: 마우스 휠 스크롤 입력을 통한 HDRP `DepthOfField` (수동 초점) 및 `Bloom` (빛 번짐) 동적 조정
- **상세 명세**:
  - 씬 내 `Volume` 컴포넌트를 탐색하고 `VolumeProfile` 오버라이드 실시간 추출.
  - `Aiming` 상태일 때 마우스 휠(`Input.GetAxis("Mouse ScrollWheel")`) 입력 수신.
  - `DepthOfField.focusDistance` 값을 0.5m ~ 10m 범위로 스무스하게 변경.
  - 초점이 목표 사물 거리와 부합할 때 `Bloom.intensity`와 `scatter` 값을 동적으로 상승시켜 몽환적인 감성 연출 구현.

---

### Step 4. `04_WarmthHazeSystem.cs`
- **의존성**: `00_CoreArchitecture`, `01_PlayerController`, `02_CameraViewfinder`
- **주요 역할**: 대장간 내 3개 스팟(화로, 모루, 흔들의자) 감지 및 E키 입력에 따른 아지랑이 토글
- **상세 명세**:
  - 각 스팟 오브젝트에 `ISpotTarget` 인터페이스 적용.
  - `Aiming` 모드에서 E키 입력 시 `GameEvents.RaiseHazeToggled()`를 호출하고, 해당 스팟의 `ParticleSystem` 아지랑이 효과 ON/OFF 토글.
  - 메인 카메라 중앙 Raycast를 통해 플레이어가 올바른 스팟을 응시 중인지 실시간 검증(`IsTargeted` 갱신).

---

### Step 5. `05_PermanentLightingSystem.cs`
- **의존성**: `00_CoreArchitecture`, `04_WarmthHazeSystem`
- **주요 역할**: 셔터(LMB) 입력 시 해당 스팟의 웜톤 라이팅 영구 정착 연출
- **상세 명세**:
  - `GameEvents.OnShutterPressed` 이벤트 발생 시 조준 중인 스팟의 `SpotId` 확인.
  - 비활성화되어 있던 웜톤 Point/Spot Light의 `enabled = true` 전환.
  - Coroutine을 사용하여 Light Intensity를 0부터 목표 밝기까지 1.5초간 서서히 상승시켜 차가운 대장간에 온기가 퍼지는 '시선의 트임' 정서 표현.
  - 정착 완료 후 `GameEvents.RaiseSpotLightFixed(spotId)` 전송.

---

### Step 6. `06_ScreenCaptureArchiver.cs`
- **의존성**: `00_CoreArchitecture`, `02_CameraViewfinder`, `05_PermanentLightingSystem`
- **주요 역할**: 화면 캡처, 3D 폴라로이드 사진 동적 생성 및 대장간 벽면 부착
- **상세 명세**:
  - 셔터 입력 시 `ScreenCapture.CaptureScreenshotAsTexture()`를 통해 현재 뷰포트 픽셀 데이터 추출.
  - 동적 생성된 3D 폴라로이드 프리팹 머티리얼의 `_BaseMap` (Albedo) 텍스처에 캡처본 즉시 할당.
  - 생성된 폴라로이드를 손에 들고 벽면에 근접하여 E키 입력 시, Raycast Normal 각도에 맞춰 사진을 벽면에 평평하게 부착시키는 공간 아카이빙 구현.

---

### Step 7. `07_GameBootstrapper.cs`
- **의존성**: 모든 모듈 (`00` ~ `06`)
- **주요 역할**: 씬 시작 시 코드로 전체 시스템 자동 빌드 및 바인딩 (코드-퍼스트 완결)
- **상세 명세**:
  - `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` 적용.
  - 씬 시작 전 `_GameCore` 매니저 오브젝트를 자동 생성하고, Step 01부터 Step 06까지의 모든 컴포넌트를 `AddComponent`로 자동 바인딩.
  - 인스펙터 드래그 앤 드롭 작업 없이 씬 실행만으로 전체 기능이 구동되는 자동 환경 구성.

---

## 4. AI 에이전트 개발 및 가이드라인

1. **순차적 개발 지시법**:
   - AI 에이전트에 개발을 요청할 때 반드시 `00_CoreArchitecture.cs` -> `01_PlayerController.cs` -> ... 순서로 스크립트를 하나씩 완성하도록 지시합니다.
2. **단일 파일 수정 안전성**:
   - 특정 기능 수정 시(예: 수동 초점 알고리즘 변경), `03_PostProcessingController.cs` 파일만 전달하더라도 Step 00의 이벤트 버스 규격을 준수하므로 다른 코드가 깨지지 않습니다.
3. **유니티 씬 구성 최소화**:
   - 빈 씬(Empty Scene)에 메인 카메라와 지형 오브젝트, 3개의 스팟 태그 오브젝트만 생성해 두면 `07_GameBootstrapper.cs`가 필요한 매니저 시스템을 자동으로 로드합니다.
