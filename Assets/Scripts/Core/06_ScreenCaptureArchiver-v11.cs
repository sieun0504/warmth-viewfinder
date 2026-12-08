using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WarmthViewfinder.Core
{
    // =========================================================================
    // 1. 대장간 벽면 아카이빙 보드 (Memory Archive Wall)
    //    - 대장간의 따스한 추억과 사진들을 부착하는 전용 갤러리 벽
    // =========================================================================
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class ArchiveWall : MonoBehaviour, IInteractable
    {
        [Header("벽면 설정")]
        [SerializeField] private string wallName = "기억의 벽 (Memory Wall)";
        [SerializeField] private bool isDedicatedArchiveBoard = true;

        public string WallName => wallName;
        public bool IsDedicatedArchiveBoard => isDedicatedArchiveBoard;

        public string GetInteractionPrompt()
        {
            var archiver = FindFirstObjectByType<ScreenCaptureArchiver>();
            if (archiver != null && archiver.HasPhotoInHand)
            {
                int count = archiver.PhotosInHandCount;
                int currentIdx = archiver.CurrentHoldingPhoto != null ? archiver.CurrentHoldingPhoto.PhotoIndex : 1;
                return $"[E] 대장간 벽에 폴라로이드 사진 걸기 (최근 사진 #{currentIdx} • 남은 {count}장)";
            }
            return "[벽면] 촬영한 사진을 여기에 걸 수 있습니다";
        }

        public void Interact()
        {
            var archiver = FindFirstObjectByType<ScreenCaptureArchiver>();
            if (archiver != null && archiver.HasPhotoInHand)
            {
                archiver.PinCurrentPhotoToAimPoint();
            }
        }

        public static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        // 프로시저럴 지오메트리 팩토리: 대장간 기억의 벽 생성
        public static GameObject CreateMemoryArchiveWall(Vector3 position, Quaternion rotation)
        {
            GameObject wallRoot = new GameObject("Wall_Forge_MemoryArchive");
            wallRoot.transform.position = position;
            wallRoot.transform.rotation = rotation;

            // 1. 목재 메인 보드 (Rustic Timber Board)
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board_WoodBacking";
            board.transform.SetParent(wallRoot.transform);
            board.transform.localPosition = Vector3.zero;
            board.transform.localScale = new Vector3(5.2f, 3.0f, 0.15f);
            SafeDestroy(board.GetComponent<Collider>());

            Material woodMat = MaterialShaderHelper.CreateSafeMaterial("Mat_Archive_Wood", new Color(0.24f, 0.16f, 0.10f), 0.25f);
            Renderer boardRend = board.GetComponent<Renderer>();
            if (boardRend != null) boardRend.material = woodMat;

            // 2. 코르크/린넨 핀보드 내부 영역
            GameObject pinArea = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pinArea.name = "Board_CorkSurface";
            pinArea.transform.SetParent(wallRoot.transform);
            pinArea.transform.localPosition = new Vector3(0, -0.05f, 0.08f);
            pinArea.transform.localScale = new Vector3(4.8f, 2.5f, 0.04f);
            SafeDestroy(pinArea.GetComponent<Collider>());

            Material corkMat = MaterialShaderHelper.CreateSafeMaterial("Mat_Archive_Cork", new Color(0.50f, 0.38f, 0.26f), 0.15f);
            Renderer corkRend = pinArea.GetComponent<Renderer>();
            if (corkRend != null) corkRend.material = corkMat;

            // 3. 상단 황동 명판 (Signboard)
            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "Board_BrassSign";
            sign.transform.SetParent(wallRoot.transform);
            sign.transform.localPosition = new Vector3(0, 1.32f, 0.10f);
            sign.transform.localScale = new Vector3(2.4f, 0.24f, 0.04f);
            SafeDestroy(sign.GetComponent<Collider>());

            Material brassMat = MaterialShaderHelper.CreateSafeMaterial("Mat_Archive_Brass", new Color(0.85f, 0.70f, 0.30f), 0.65f, 0.8f);
            Renderer signRend = sign.GetComponent<Renderer>();
            if (signRend != null) signRend.material = brassMat;

            // 4. 루트 박스 콜라이더 및 컴포넌트 추가
            BoxCollider col = wallRoot.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(5.2f, 3.0f, 0.3f);

            ArchiveWall wallComp = wallRoot.AddComponent<ArchiveWall>();

            Debug.Log("[ArchiveWall] 대장간 기억의 벽(Wall_Forge_MemoryArchive) 생성 및 콜라이더 세팅 완료");
            return wallRoot;
        }

        // 대장간 4방 외벽(Enclosure Walls) 생성 팩토리
        public static void EnsureWorkshopEnclosureWalls()
        {
            if (GameObject.Find("Forge_Enclosure_Walls") != null) return;

            GameObject root = new GameObject("Forge_Enclosure_Walls");
            root.transform.position = Vector3.zero;

            Material wallMat = MaterialShaderHelper.CreateSafeMaterial("Mat_Forge_StoneWall", new Color(0.28f, 0.26f, 0.24f), 0.15f);

            // 남측 벽 (기억의 벽 뒷배경)
            CreateWallPiece(root.transform, "Wall_South", new Vector3(0, 2.5f, -4.2f), new Vector3(16f, 5.0f, 0.4f), wallMat);
            // 북측 벽 (화로/모루 뒷배경)
            CreateWallPiece(root.transform, "Wall_North", new Vector3(0, 2.5f, 9.0f), new Vector3(16f, 5.0f, 0.4f), wallMat);
            // 서측 벽 (흔들의자 좌측)
            CreateWallPiece(root.transform, "Wall_West", new Vector3(-8.0f, 2.5f, 2.4f), new Vector3(0.4f, 5.0f, 13.6f), wallMat);
            // 동측 벽
            CreateWallPiece(root.transform, "Wall_East", new Vector3(8.0f, 2.5f, 2.4f), new Vector3(0.4f, 5.0f, 13.6f), wallMat);

            Debug.Log("[ArchiveWall] 대장간 사방 외벽(Forge_Enclosure_Walls) 생성 완료");
        }

        private static void CreateWallPiece(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            wall.transform.localScale = scale;

            Renderer rend = wall.GetComponent<Renderer>();
            if (rend != null) rend.material = mat;

            // BoxCollider 자동 유지 (레이캐스트 수신용)
        }
    }

    // =========================================================================
    // 2. 3D 폴라로이드 사진 컴포넌트 (PolaroidPhoto)
    //    - +Z(전면): 사진 영역 + 황동 압정 핀
    //    - -Z(후면): 평평한 종이 마운트 뒤판
    // =========================================================================
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class PolaroidPhoto : MonoBehaviour, IInteractable
    {
        [Header("사진 메타데이터")]
        [SerializeField] private int photoIndex = 1;
        [SerializeField] private string targetSpotName = "대장간의 온기";
        [SerializeField] private string captureTimestamp = "";
        [SerializeField] private bool isPinnedOnWall = false;

        public int PhotoIndex => photoIndex;
        public string TargetSpotName => targetSpotName;
        public string CaptureTimestamp => captureTimestamp;
        public bool IsPinnedOnWall => isPinnedOnWall;
        public Texture2D PhotoTexture { get; private set; }

        // 만년필 손글씨/스케치 드로잉 캔버스
        public const int CanvasWidth = 560;
        public const int CanvasHeight = 700;
        public Texture2D DrawingTexture { get; private set; }
        private Color32[] _pixelBuffer;
        private Renderer _photoQuadRenderer;
        private Renderer _inkOverlayRenderer;
        private BoxCollider _boxCollider;

        public string GetInteractionPrompt()
        {
            if (isPinnedOnWall)
            {
                return $"[E] {targetSpotName} 폴라로이드 사진 감상하기";
            }
            return "[E] 사진";
        }

        public void Interact()
        {
            var archiver = FindFirstObjectByType<ScreenCaptureArchiver>();
            if (archiver != null)
            {
                archiver.ToggleInspectPhoto(this);
            }
        }

        private bool _hasDrawnInk = false;

        public void InitializePhoto(Texture2D tex, string spotName, int index)
        {
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
            }

            PhotoTexture = tex;
            targetSpotName = string.IsNullOrEmpty(spotName) ? "대장간의 온기" : spotName;
            photoIndex = index;
            captureTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            // 드로잉 텍스처 초기화 (투명 캔버스)
            DrawingTexture = new Texture2D(CanvasWidth, CanvasHeight, TextureFormat.RGBA32, false);
            DrawingTexture.filterMode = FilterMode.Bilinear;
            _pixelBuffer = new Color32[CanvasWidth * CanvasHeight];
            ClearDrawing();

            Build3DVisual(tex);
        }

        public void ClearDrawing()
        {
            _hasDrawnInk = false;
            if (_inkOverlayRenderer != null) _inkOverlayRenderer.enabled = false;

            if (DrawingTexture == null) return;
            if (_pixelBuffer == null || _pixelBuffer.Length != CanvasWidth * CanvasHeight)
            {
                _pixelBuffer = new Color32[CanvasWidth * CanvasHeight];
            }
            Color32 clearCol = new Color32(0, 0, 0, 0);
            for (int i = 0; i < _pixelBuffer.Length; i++)
            {
                _pixelBuffer[i] = clearCol;
            }
            DrawingTexture.SetPixels32(_pixelBuffer);
            DrawingTexture.Apply();
        }

        public void DrawLine(Vector2 from, Vector2 to, Color inkColor, int radius = 2)
        {
            if (DrawingTexture == null || _pixelBuffer == null) return;

            int x0 = Mathf.Clamp((int)from.x, 0, CanvasWidth - 1);
            int y0 = Mathf.Clamp((int)from.y, 0, CanvasHeight - 1);
            int x1 = Mathf.Clamp((int)to.x, 0, CanvasWidth - 1);
            int y1 = Mathf.Clamp((int)to.y, 0, CanvasHeight - 1);

            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                DrawCircleBrush(x0, y0, inkColor, radius);

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        public void DrawCircleBrush(int cx, int cy, Color inkColor, int radius)
        {
            if (_pixelBuffer == null) return;
            _hasDrawnInk = true;
            if (_inkOverlayRenderer != null && !_inkOverlayRenderer.enabled) _inkOverlayRenderer.enabled = true;
            Color32 inkCol32 = inkColor;
            int rSquared = radius * radius;

            for (int y = -radius; y <= radius; y++)
            {
                int py = cy + y;
                if (py < 0 || py >= CanvasHeight) continue;

                for (int x = -radius; x <= radius; x++)
                {
                    int px = cx + x;
                    if (px < 0 || px >= CanvasWidth) continue;

                    int distSq = x * x + y * y;
                    if (distSq <= rSquared)
                    {
                        int idx = py * CanvasWidth + px;
                        // 알파 블렌딩 적용
                        Color32 src = _pixelBuffer[idx];
                        float alpha = inkColor.a;
                        byte r = (byte)(inkCol32.r * alpha + src.r * (1f - alpha));
                        byte g = (byte)(inkCol32.g * alpha + src.g * (1f - alpha));
                        byte b = (byte)(inkCol32.b * alpha + src.b * (1f - alpha));
                        byte a = (byte)Mathf.Clamp(src.a + (inkCol32.a * 0.9f), 0, 255);
                        _pixelBuffer[idx] = new Color32(r, g, b, a);
                    }
                }
            }
        }

        public void EraseLine(Vector2 from, Vector2 to, int radius = 10)
        {
            if (DrawingTexture == null || _pixelBuffer == null) return;

            int x0 = Mathf.Clamp((int)from.x, 0, CanvasWidth - 1);
            int y0 = Mathf.Clamp((int)from.y, 0, CanvasHeight - 1);
            int x1 = Mathf.Clamp((int)to.x, 0, CanvasWidth - 1);
            int y1 = Mathf.Clamp((int)to.y, 0, CanvasHeight - 1);

            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                EraseCircleBrush(x0, y0, radius);

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        public void EraseCircleBrush(int cx, int cy, int radius)
        {
            if (_pixelBuffer == null) return;
            int rSquared = radius * radius;
            Color32 clearCol = new Color32(0, 0, 0, 0);

            for (int y = -radius; y <= radius; y++)
            {
                int py = cy + y;
                if (py < 0 || py >= CanvasHeight) continue;

                for (int x = -radius; x <= radius; x++)
                {
                    int px = cx + x;
                    if (px < 0 || px >= CanvasWidth) continue;

                    int distSq = x * x + y * y;
                    if (distSq <= rSquared)
                    {
                        int idx = py * CanvasWidth + px;
                        _pixelBuffer[idx] = clearCol;
                    }
                }
            }
        }

        public void ApplyDrawing()
        {
            if (_inkOverlayRenderer != null)
            {
                _inkOverlayRenderer.enabled = _hasDrawnInk;
            }

            if (DrawingTexture != null && _pixelBuffer != null)
            {
                DrawingTexture.SetPixels32(_pixelBuffer);
                DrawingTexture.Apply();
            }
        }

        public void MarkAsPinned()
        {
            isPinnedOnWall = true;
            if (_boxCollider != null) _boxCollider.enabled = true;
            EnsurePhotoTextureRendered();
        }

        private void Start()
        {
            EnsurePhotoTextureRendered();
        }

        public void EnsurePhotoTextureRendered()
        {
            if (_photoQuadRenderer == null)
            {
                Transform photoT = transform.Find("Polaroid_PhotoSurface");
                if (photoT != null) _photoQuadRenderer = photoT.GetComponent<Renderer>();
            }

            if (_photoQuadRenderer != null && PhotoTexture != null)
            {
                Material mat = _photoQuadRenderer.material;
                if (mat != null)
                {
                    if (mat.HasProperty("_UnlitColorMap")) mat.SetTexture("_UnlitColorMap", PhotoTexture);
                    if (mat.HasProperty("_BaseColorMap")) mat.SetTexture("_BaseColorMap", PhotoTexture);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", PhotoTexture);
                    if (mat.HasProperty("_UnlitColor")) mat.SetColor("_UnlitColor", Color.white);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                    try { mat.mainTexture = PhotoTexture; } catch {}
                }
            }

            if (_inkOverlayRenderer != null)
            {
                _inkOverlayRenderer.enabled = _hasDrawnInk;
            }
        }

        private void Build3DVisual(Texture2D tex)
        {
            _boxCollider = GetComponent<BoxCollider>();
            if (_boxCollider == null) _boxCollider = gameObject.AddComponent<BoxCollider>();
            _boxCollider.center = Vector3.zero;
            _boxCollider.size = new Vector3(0.36f, 0.44f, 0.04f);
            // 손에 쥐고 있을 때는 레이캐스트 방해 방지를 위해 콜라이더 꺼두기
            _boxCollider.enabled = isPinnedOnWall;

            // 1. 외곽 종이 마운트 (White Paper Mount)
            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Polaroid_PaperMount";
            paper.transform.SetParent(transform);
            paper.transform.localPosition = Vector3.zero;
            paper.transform.localScale = new Vector3(0.34f, 0.42f, 0.008f);
            Destroy(paper.GetComponent<Collider>());

            Material paperMat = MaterialShaderHelper.CreateSafeMaterial(
                $"Mat_PolaroidPaper_{photoIndex}",
                new Color(0.97f, 0.96f, 0.93f),
                0.2f
            );
            paper.GetComponent<Renderer>().material = paperMat;

            // 2. 사진 쿼드 (Photo Image Quad)
            // +Z(전면)으로 배치하여 벽이나 플레이어를 마주보도록 정렬
            GameObject photo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            photo.name = "Polaroid_PhotoSurface";
            photo.transform.SetParent(transform);
            photo.transform.localPosition = new Vector3(0, 0.038f, 0.005f);
            photo.transform.localRotation = Quaternion.Euler(0, 180f, 0); // 쿼드 뒷면 반전(전면이 +Z를 향하도록)
            photo.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
            Destroy(photo.GetComponent<Collider>());

            // Unlit 사진 전용 머티리얼 적용으로 조명/각도 상관없이 캡처된 원본 텍스처 100% 선명 노출 보장
            Material photoMat = MaterialShaderHelper.CreateSafePhotoMaterial(
                $"Mat_PolaroidTexture_{photoIndex}",
                tex
            );

            _photoQuadRenderer = photo.GetComponent<Renderer>();
            _photoQuadRenderer.material = photoMat;
            EnsurePhotoTextureRendered();

            // 3. 만년필 잉크 오버레이 쿼드 (Front Ink Overlay Quad)
            // 사진 및 종이 마운트 전면(0.0055f)에 배치하여 직접 쓴 손글씨와 그림이 3D 월드에서도 선명하게 투영됨
            GameObject inkOverlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
            inkOverlay.name = "Polaroid_InkOverlay";
            inkOverlay.transform.SetParent(transform);
            inkOverlay.transform.localPosition = new Vector3(0, 0f, 0.0055f);
            inkOverlay.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            inkOverlay.transform.localScale = new Vector3(0.34f, 0.42f, 1f);
            Destroy(inkOverlay.GetComponent<Collider>());

            Material inkMat = MaterialShaderHelper.CreateSafeTransparentMaterial(
                $"Mat_PolaroidInk_{photoIndex}",
                DrawingTexture
            );
            _inkOverlayRenderer = inkOverlay.GetComponent<Renderer>();
            _inkOverlayRenderer.material = inkMat;
            _inkOverlayRenderer.enabled = _hasDrawnInk; // 드로잉이 없을 때는 가림 방지

            // 4. 상단 황동 압정 (Brass Pin)
            GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pin.name = "Polaroid_BrassPin";
            pin.transform.SetParent(transform);
            pin.transform.localPosition = new Vector3(0, 0.185f, 0.009f);
            pin.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            pin.transform.localScale = new Vector3(0.024f, 0.010f, 0.024f);
            Destroy(pin.GetComponent<Collider>());

            Material pinMat = MaterialShaderHelper.CreateSafeMaterial(
                "Mat_Brass_Pin",
                new Color(0.88f, 0.72f, 0.32f),
                0.7f,
                0.85f
            );
            pin.GetComponent<Renderer>().material = pinMat;
        }
    }

    // =========================================================================
    // 3. 화면 캡처 및 공간 아카이빙 관리자 (ScreenCaptureArchiver)
    // =========================================================================
    [DisallowMultipleComponent]
    public class ScreenCaptureArchiver : MonoBehaviour
    {
        // =========================================================================
        // [튜닝 가이드] 아래 인스펙터 수치로 벽면 부착 거리 및 손에 든 사진 위치를 조절합니다.
        // =========================================================================

        [Header("1. 벽면 아카이빙(부착) 튜닝")]
        [Tooltip("플레이어 기준 벽면에 폴라로이드를 붙일 수 있는 최대 거리(m). 3인칭 시 카메라 뒤로 물러난 거리만큼 자동 보정됩니다.")]
        [Range(1.5f, 10.0f)]
        [SerializeField] private float wallAttachDistance = 4.5f;

        [Tooltip("벽면에 부착 판정을 허용할 레이어 마스크.")]
        [SerializeField] private LayerMask attachableLayers = ~0;

        [Tooltip("체크하면 기억의 벽(ArchiveWall 컴포넌트가 붙은 전용 보드)에만 폴라로이드를 부착할 수 있습니다. 책상·편지·프랍 오부착 방지.")]
        [SerializeField] private bool requireArchiveWallOnly = true;

        [Tooltip("벽면과 사진이 겹쳐 깜빡이지 않도록 벽 앞쪽으로 띄우는 간격(m).")]
        [Range(0.002f, 0.05f)]
        [SerializeField] private float wallSurfaceOffset = 0.008f;

        [Tooltip("벽에 꽂을 때 자연스러운 손맛을 주는 좌우 기울기 최대 각도(도).")]
        [Range(0f, 15f)]
        [SerializeField] private float wallPinRandomTilt = 3.5f;

        [Header("2. 손에 든 폴라로이드 위치 튜닝 (1인칭 / 3인칭)")]
        [Tooltip("1인칭 시점일 때 화면 우측 하단에 들고 있는 폴라로이드 위치(카메라 로컬 좌표).")]
        [SerializeField] private Vector3 firstPersonHandPhotoOffset = new Vector3(0.26f, -0.20f, 0.62f);

        [Tooltip("3인칭 탐색 시점일 때 화면 구석에 들고 있는 폴라로이드 위치(카메라 로컬 좌표). X/Y로 화면 구석 위치를 맞추세요.")]
        [SerializeField] private Vector3 thirdPersonHandPhotoOffset = new Vector3(0.55f, -0.26f, 0.95f);

        [Tooltip("3인칭 시점에서 손에 들고 있을 때 폴라로이드 크기 비율(1.0 = 원본 크기).")]
        [Range(0.3f, 1.2f)]
        [SerializeField] private float thirdPersonHandPhotoScale = 0.72f;

        [Tooltip("손에 들고 걸을 때 호흡에 따른 미세 흔들림 강도(0 = 흔들림 없음).")]
        [Range(0f, 3.0f)]
        [SerializeField] private float handPhotoBobbingScale = 1.0f;

        [Header("3. 우측 하단 폴라로이드 사진 나열 UI 튜닝")]
        [Tooltip("체크하면 찍은 폴라로이드를 화면 오른쪽 아래에 카드 목록으로 나열해 보여줍니다.")]
        [SerializeField] private bool showRightBottomPhotoTray = true;

        [Tooltip("체크하면 우클릭 카메라 조준(사진 촬영) 중에는 우측 하단 사진 목록을 자동으로 숨깁니다.")]
        [SerializeField] private bool hideThumbnailsWhileAiming = true;

        [Tooltip("체크하면 우측 하단 UI 목록을 사용할 때 공간에 둥둥 뜨는 손 3D 사진은 숨깁니다.")]
        [SerializeField] private bool hide3DHandPhotosWhenUsingTray = true;

        [Tooltip("우측 하단에 나열되는 폴라로이드 카드 가로 크기(px). 높이는 폴라로이드 비율에 맞춰 자동 계산됩니다.")]
        [Range(56f, 160f)]
        [SerializeField] private float thumbnailWidth = 92f;

        [Tooltip("나열된 폴라로이드 카드 사이의 가로 간격(px).")]
        [Range(2f, 24f)]
        [SerializeField] private float thumbnailSpacing = 8f;

        [Tooltip("화면 오른쪽 끝에서 카드 목록까지의 여백(px).")]
        [Range(8f, 80f)]
        [SerializeField] private float trayMarginRight = 24f;

        [Tooltip("화면 아래쪽 끝에서 카드 목록까지의 여백(px).")]
        [Range(8f, 80f)]
        [SerializeField] private float trayMarginBottom = 22f;

        [Tooltip("한 번에 우측 하단에 나열할 최대 사진 장수 (가장 최근 사진 기준).")]
        [Range(1, 10)]
        [SerializeField] private int maxVisibleThumbnails = 5;

        // 컴포넌트 참조
        private Camera _mainCamera;
        private CameraViewfinder _viewfinder;
        private PermanentLightingSystem _lightingSystem;
        private PlayerController _playerController;

        // 런타임 상태 (다중 사진 스택 관리)
        private readonly List<PolaroidPhoto> _handPhotos = new List<PolaroidPhoto>();
        public IReadOnlyList<PolaroidPhoto> HandPhotos => _handPhotos;
        public int PhotosInHandCount => _handPhotos.Count;
        public bool HasPhotoInHand => _handPhotos.Count > 0;
        public PolaroidPhoto CurrentHoldingPhoto => _handPhotos.Count > 0 ? _handPhotos[_handPhotos.Count - 1] : null;

        public int TotalCapturedCount { get; private set; } = 0;
        public int TotalPinnedCount { get; private set; } = 0;
        public bool IsInspectingPhoto { get; private set; } = false;
        public PolaroidPhoto InspectedPhoto { get; private set; }

        // 만년필 필기/드로잉 및 지우개 모드 상태
        public enum PenToolType { FountainPen, Eraser }
        public bool IsFountainPenMode { get; private set; } = false;
        public PenToolType CurrentPenTool { get; private set; } = PenToolType.FountainPen;
        public Color CurrentInkColor { get; private set; } = new Color(0.10f, 0.10f, 0.10f, 0.98f); // 1번: 검정 (기본값)
        private Vector2 _lastDrawingUvPos = -Vector2.one;
        private int _inkColorIndex = 0; // 0: 검정(1), 1: 빨강(2), 2: 파랑(3)

        // 사진 삭제 확인 모달 상태
        private bool _showDeleteConfirmModal = false;

        private readonly List<PolaroidPhoto> _allPhotos = new List<PolaroidPhoto>();
        public IReadOnlyList<PolaroidPhoto> AllPhotos => _allPhotos;

        // 벽면 조준 판정 상태
        public bool CanPinToWall { get; private set; } = false;
        public RaycastHit CurrentWallHit { get; private set; }
        private string _targetAimedSpotName = "";
        private int _lastPinFrame = -1;

        // UI 캡처 방지용 플래그
        public static bool IsCapturingFrame { get; private set; } = false;

        private void Awake()
        {
            _mainCamera = Camera.main;
            if (_mainCamera != null)
            {
                _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
            }
            _lightingSystem = FindFirstObjectByType<PermanentLightingSystem>();
            _playerController = GetComponentInParent<PlayerController>();
            if (_playerController == null) _playerController = FindFirstObjectByType<PlayerController>();

            RefreshExistingPhotos();
        }

        public void RefreshExistingPhotos()
        {
            _allPhotos.Clear();
            _allPhotos.AddRange(FindObjectsByType<PolaroidPhoto>(FindObjectsSortMode.None));
            int pinned = 0;
            for (int i = 0; i < _allPhotos.Count; i++)
            {
                if (_allPhotos[i] != null)
                {
                    _allPhotos[i].EnsurePhotoTextureRendered();
                    if (_allPhotos[i].IsPinnedOnWall) pinned++;
                }
            }
            TotalCapturedCount = _allPhotos.Count;
            TotalPinnedCount = pinned;
        }

        private void OnEnable()
        {
            GameEvents.OnShutterPressed += HandleShutterPressed;
        }

        private void OnDisable()
        {
            GameEvents.OnShutterPressed -= HandleShutterPressed;
        }

        private void HandleShutterPressed()
        {
            _targetAimedSpotName = "";
            if (_lightingSystem != null && _lightingSystem.CurrentAimedSpot != null)
            {
                _targetAimedSpotName = _lightingSystem.CurrentAimedSpot.SpotName;
            }

            StartCoroutine(RoutineCapturePolaroid());
        }

        private IEnumerator RoutineCapturePolaroid()
        {
            // 1. 캡처 프레임 시작: HUD / 레티클 / 오버레이를 1프레임 동안 숨겨 순수 뷰포트만 촬영
            IsCapturingFrame = true;
            yield return new WaitForEndOfFrame();

            // 2. 화면 스크린샷 텍스처 캡처
            Texture2D capturedTex = ScreenCapture.CaptureScreenshotAsTexture();
            IsCapturingFrame = false;

            if (capturedTex == null)
            {
                Debug.LogWarning("[ScreenCaptureArchiver] 화면 캡처 실패");
                yield break;
            }

            TotalCapturedCount++;
            ProceduralAudioSystem.PlayShutterSound();
            Debug.Log($"[ScreenCaptureArchiver] 찰칵! #{TotalCapturedCount} 사진 캡처 성공 ({capturedTex.width}x{capturedTex.height})");

            // 3. 3D 폴라로이드 사진 인스턴스 생성
            GameObject photoObj = new GameObject($"Polaroid_Photo_{TotalCapturedCount}");
            PolaroidPhoto photo = photoObj.AddComponent<PolaroidPhoto>();
            photo.InitializePhoto(capturedTex, _targetAimedSpotName, TotalCapturedCount);

            _allPhotos.Add(photo);

            // 손에 쥐기 스택에 추가 (최근 사진이 최상단에 오도록 관리)
            AddPhotoToHand(photo);

            // 4. 이벤트 전파
            GameEvents.RaisePolaroidCaptured(capturedTex);
        }

        public void AddPhotoToHand(PolaroidPhoto photo)
        {
            if (photo == null) return;

            // 손에 들고 있을 때는 콜라이더를 꺼서 전방 레이캐스트 차단 방지
            Collider col = photo.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            if (_mainCamera != null)
            {
                photo.transform.SetParent(_mainCamera.transform);
            }

            if (showRightBottomPhotoTray && hide3DHandPhotosWhenUsingTray)
            {
                photo.gameObject.SetActive(false);
            }

            _handPhotos.Add(photo);
            UpdateHandPhotosLayout(false);

            Debug.Log($"[ScreenCaptureArchiver] 사진 #{photo.PhotoIndex} 손에 보관 완료 (현재 손에 든 사진: {_handPhotos.Count}장)");
        }

        public void UpdateHandPhotosLayout(bool withBobbing = false)
        {
            if (_mainCamera == null) return;

            Vector3 bobOffset = Vector3.zero;
            if (withBobbing && handPhotoBobbingScale > 0f)
            {
                float time = Time.time;
                float bobY = Mathf.Sin(time * 2.5f) * 0.005f * handPhotoBobbingScale;
                float bobX = Mathf.Cos(time * 1.5f) * 0.003f * handPhotoBobbingScale;
                bobOffset = new Vector3(bobX, bobY, 0f);
            }

            bool isThirdPerson = (_playerController != null && _playerController.IsThirdPersonView);
            Vector3 basePos = isThirdPerson ? thirdPersonHandPhotoOffset : firstPersonHandPhotoOffset;
            float targetScale = isThirdPerson ? thirdPersonHandPhotoScale : 1.0f;

            for (int i = 0; i < _handPhotos.Count; i++)
            {
                PolaroidPhoto p = _handPhotos[i];
                if (p == null) continue;

                bool shouldHideInHand = showRightBottomPhotoTray && hide3DHandPhotosWhenUsingTray;
                if (p.gameObject.activeSelf == shouldHideInHand)
                {
                    p.gameObject.SetActive(!shouldHideInHand);
                }
                if (shouldHideInHand) continue;

                // 스택의 맨 위(가장 최근) = 0, 이전 사진일수록 depth 증가
                int depth = (_handPhotos.Count - 1 - i);
                float clampedDepth = Mathf.Min(depth, 5);

                // 최근 사진이 맨 앞에 보이고, 이전 사진들은 약간 뒤(+Z)와 왼쪽 아래로 정돈된 카드 덱 배치
                Vector3 layerOffset = new Vector3(-0.012f * clampedDepth, -0.008f * clampedDepth, 0.015f * clampedDepth) * targetScale;
                Quaternion layerRot = Quaternion.Euler(
                    14f + clampedDepth * 1.5f,
                    195f + clampedDepth * 2.2f,
                    -8f + clampedDepth * 1.0f
                );

                p.transform.localPosition = basePos + layerOffset + bobOffset;
                p.transform.localRotation = layerRot;
                p.transform.localScale = Vector3.one * targetScale;
            }
        }

        public static bool IsAnyPhotoInspecting { get; private set; } = false;
        private static int _lastInspectClosedFrame = -1;
        private int _inspectOpenedFrame = -1;
        private int _pendingCursorRelockFrames = 0;

        public static bool WasClosedThisFrame()
        {
            return Time.frameCount == _lastInspectClosedFrame;
        }

        private void Update()
        {
            if (GameEvents.IsIntroBlockingOrJustEnded()) return;

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera != null) _viewfinder = _mainCamera.GetComponent<CameraViewfinder>();
            }
            if (_playerController == null)
            {
                _playerController = FindFirstObjectByType<PlayerController>();
            }

            // 1. 사진 감상 모드 중 키 및 마우스 입력 처리
            if (IsInspectingPhoto)
            {
                // 열린 바로 그 프레임에서의 입력으로 즉시 닫히는 현상 방지
                if (Time.frameCount == _inspectOpenedFrame) return;

                Keyboard kb = Keyboard.current;
                Mouse m = Mouse.current;

                // 1-1. 삭제 확인 모달 팝업 상태일 때의 키 처리
                if (_showDeleteConfirmModal)
                {
                    if (kb != null)
                    {
                        if (kb.deleteKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                        {
                            DeleteInspectedPhoto();
                            return;
                        }
                        if (kb.escapeKey.wasPressedThisFrame)
                        {
                            _showDeleteConfirmModal = false;
                            return;
                        }
                    }
                    return; // 삭제 팝업 중에는 다른 감상 키 동작 방지
                }

                // 1-2. 감상 모드 중 [Delete] 키 입력 시 -> 삭제 확인 모달 팝업 열기
                if (kb != null && kb.deleteKey.wasPressedThisFrame)
                {
                    _showDeleteConfirmModal = true;
                    return;
                }

                // 1-3. [B] 키 입력 시 -> 만년필 펜 모드 토글/선택
                if (kb != null && kb.bKey.wasPressedThisFrame)
                {
                    if (IsFountainPenMode && CurrentPenTool == PenToolType.FountainPen)
                    {
                        IsFountainPenMode = false;
                        if (InspectedPhoto != null) InspectedPhoto.ApplyDrawing();
                    }
                    else
                    {
                        IsFountainPenMode = true;
                        CurrentPenTool = PenToolType.FountainPen;
                    }
                    _lastDrawingUvPos = -Vector2.one;
                    return;
                }

                // 1-4. [X] 키 입력 시 -> 지우개 모드 토글/선택
                if (kb != null && kb.xKey.wasPressedThisFrame)
                {
                    if (IsFountainPenMode && CurrentPenTool == PenToolType.Eraser)
                    {
                        CurrentPenTool = PenToolType.FountainPen;
                    }
                    else
                    {
                        IsFountainPenMode = true;
                        CurrentPenTool = PenToolType.Eraser;
                    }
                    _lastDrawingUvPos = -Vector2.one;
                    return;
                }

                // 1-5. 만년필/지우개 모드 활성화 중일 때의 키 처리
                if (IsFountainPenMode)
                {
                    // 드로잉 중 마우스 커서 표시 유지
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;

                    if (kb != null)
                    {
                        // [C] 잉크 전체 지우기 (초기화)
                        if (kb.cKey.wasPressedThisFrame && InspectedPhoto != null)
                        {
                            InspectedPhoto.ClearDrawing();
                            ProceduralAudioSystem.PlayTrashSound();
                        }
                        // [ESC] 만년필/지우개 모드만 종료하고 일반 감상 모드로 복귀
                        if (kb.escapeKey.wasPressedThisFrame)
                        {
                            IsFountainPenMode = false;
                            _lastDrawingUvPos = -Vector2.one;
                            if (InspectedPhoto != null) InspectedPhoto.ApplyDrawing();
                            return;
                        }
                        // [1, 2, 3] 만년필 잉크 색상 변경 (자동으로 펜 모드로 전환)
                        if (kb.digit1Key.wasPressedThisFrame) { CurrentPenTool = PenToolType.FountainPen; SetInkColor(0); }
                        if (kb.digit2Key.wasPressedThisFrame) { CurrentPenTool = PenToolType.FountainPen; SetInkColor(1); }
                        if (kb.digit3Key.wasPressedThisFrame) { CurrentPenTool = PenToolType.FountainPen; SetInkColor(2); }
                    }
                    return; // 드로잉/지우개 중에는 감상 모드가 닫히지 않도록 보호
                }

                // 1-5. 일반 감상 모드 중 닫기 입력
                bool closePressed = false;
                if (kb != null)
                {
                    if (kb.eKey.wasPressedThisFrame ||
                        kb.escapeKey.wasPressedThisFrame ||
                        kb.spaceKey.wasPressedThisFrame ||
                        kb.enterKey.wasPressedThisFrame)
                    {
                        closePressed = true;
                    }
                }

                if (closePressed)
                {
                    CloseInspectPhoto();
                }
                return;
            }

            // 2. 손에 사진을 쥐고 있을 때 흔들림(Breathing Bobbing) 및 덱 레이아웃 동기화
            if (HasPhotoInHand && _mainCamera != null)
            {
                UpdateHandPhotosLayout(true);
            }

            // 3. 벽면 감지 레이캐스트 (사진 부착 판정)
            CheckWallAiming();

            // 4. E키 입력 시 벽면에 부착
            HandlePinInput();
        }

        private bool TryRaycastAttachableWall(float extraDistance, float maxNormalYAbs, out RaycastHit wallHit)
        {
            wallHit = default;
            if (_mainCamera == null) return false;

            float thirdPersonCompensation = _playerController != null ? _playerController.CurrentCameraBackDistance : 0f;
            float effectiveDistance = wallAttachDistance + extraDistance + thirdPersonCompensation;

            Ray ray = new Ray(_mainCamera.transform.position, _mainCamera.transform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, effectiveDistance, attachableLayers, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return false;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            Transform playerRoot = _playerController != null ? _playerController.transform.root : transform.root;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;

                // 플레이어나 들고 있는 사진 자신들을 맞추는 경우 제외
                if (col.transform.root == playerRoot) continue;

                bool isHandPhoto = false;
                for (int j = 0; j < _handPhotos.Count; j++)
                {
                    if (_handPhotos[j] != null && col.transform.root == _handPhotos[j].transform.root)
                    {
                        isHandPhoto = true;
                        break;
                    }
                }
                if (isHandPhoto) continue;

                // 이미 벽에 붙어 있는 폴라로이드를 응시 중이면 감상(Interact) 우선
                if (col.GetComponentInParent<PolaroidPhoto>() != null)
                {
                    return false;
                }

                // 전용 사진 부착 보드(ArchiveWall)만 허용 (책상·엔딩 편지·프랍 등에 오부착 원천 차단)
                if (requireArchiveWallOnly && col.GetComponentInParent<ArchiveWall>() == null)
                {
                    return false;
                }

                if (Mathf.Abs(hits[i].normal.y) < maxNormalYAbs)
                {
                    wallHit = hits[i];
                    return true;
                }
                return false;
            }

            return false;
        }

        private void CheckWallAiming()
        {
            CanPinToWall = false;
            CurrentWallHit = default;

            if (_mainCamera == null || !HasPhotoInHand) return;

            // 카메라 뷰파인더 조준 중일 때는 벽면 부착 방지 (사진 촬영 우선)
            if (_viewfinder != null && _viewfinder.IsAiming) return;

            if (TryRaycastAttachableWall(0f, 0.7f, out RaycastHit hit))
            {
                CanPinToWall = true;
                CurrentWallHit = hit;
            }
        }

        private void HandlePinInput()
        {
            if (!HasPhotoInHand) return;
            if (_viewfinder != null && _viewfinder.IsAiming) return;

            bool ePressed = false;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame) ePressed = true;

            if (ePressed)
            {
                if (CanPinToWall)
                {
                    PinCurrentPhotoToAimPoint();
                }
                else if (TryRaycastAttachableWall(0.5f, 0.75f, out RaycastHit hit))
                {
                    PinLatestPhotoToWall(hit);
                }
            }
        }

        public void PinCurrentPhotoToAimPoint()
        {
            if (!HasPhotoInHand) return;
            if (Time.frameCount == _lastPinFrame) return; // 동일 프레임 중복 부착 방지

            RaycastHit hit = CurrentWallHit;
            if (hit.collider == null)
            {
                TryRaycastAttachableWall(0.5f, 0.75f, out hit);
            }

            if (hit.collider == null)
            {
                Debug.LogWarning("[ScreenCaptureArchiver] 사진을 부착할 수 있는 유효한 벽면을 향하고 있지 않습니다.");
                return;
            }

            PinLatestPhotoToWall(hit);
        }

        public void PinLatestPhotoToWall(RaycastHit hit)
        {
            if (!HasPhotoInHand) return;
            if (Time.frameCount == _lastPinFrame) return;

            _lastPinFrame = Time.frameCount;

            // 스택의 맨 마지막(가장 최근에 촬영한 사진)부터 하나 꺼내서 부착
            int lastIndex = _handPhotos.Count - 1;
            PolaroidPhoto photoToPin = _handPhotos[lastIndex];
            _handPhotos.RemoveAt(lastIndex);

            PinPhotoToWall(photoToPin, hit);

            // 남은 사진들 레이아웃 즉시 재정렬 (그 다음 최신 사진이 손의 맨 앞으로 위치)
            UpdateHandPhotosLayout(false);
        }

        public void PinPhotoToWall(PolaroidPhoto photo, RaycastHit hit)
        {
            if (photo == null) return;

            // 카메라 하위 관계 해제 및 활성화/원본 크기 복원
            photo.gameObject.SetActive(true);
            photo.transform.SetParent(null);
            photo.transform.localScale = Vector3.one;

            // Z-Fighting 방지를 위해 법선 방향으로 띄움
            Vector3 attachPos = hit.point + hit.normal * wallSurfaceOffset;

            // 벽면을 평평하게 마주보도록 정렬(법선 방향을 향함) + 자연스러운 손맛(미세 틸트)
            float randomTilt = UnityEngine.Random.Range(-wallPinRandomTilt, wallPinRandomTilt);
            Quaternion baseRot = Quaternion.LookRotation(hit.normal, Vector3.up);
            Quaternion tiltRot = baseRot * Quaternion.Euler(0, 0, randomTilt);

            photo.transform.position = attachPos;
            photo.transform.rotation = tiltRot;
            photo.MarkAsPinned();

            ProceduralAudioSystem.PlayPinningSound();

            TotalPinnedCount++;
            Debug.Log($"[ScreenCaptureArchiver] 폴라로이드 사진 #{photo.PhotoIndex} '{photo.TargetSpotName}' 벽면 부착 완료! (남은 손 사진: {_handPhotos.Count}장, 총 부착: {TotalPinnedCount}장)");
        }

        public void ToggleInspectPhoto(PolaroidPhoto photo)
        {
            if (photo == null) return;

            if (IsInspectingPhoto && InspectedPhoto == photo)
            {
                CloseInspectPhoto();
            }
            else
            {
                OpenInspectPhoto(photo);
            }
        }

        public void SetInkColor(int idx)
        {
            _inkColorIndex = idx;
            switch (idx)
            {
                case 0:
                    CurrentInkColor = new Color(0.10f, 0.10f, 0.10f, 0.98f); // 1번: 검정 (카본 블랙)
                    break;
                case 1:
                    CurrentInkColor = new Color(0.85f, 0.15f, 0.15f, 0.95f); // 2번: 빨강 (클래식 잉크 레드)
                    break;
                case 2:
                    CurrentInkColor = new Color(0.12f, 0.25f, 0.85f, 0.95f); // 3번: 파랑 (로열 잉크 블루)
                    break;
            }
        }

        public void DeleteInspectedPhoto()
        {
            if (InspectedPhoto == null) return;

            // 휴지통에 버리는 듯한 바스락 사운드 재생
            ProceduralAudioSystem.PlayTrashSound();

            PolaroidPhoto toDelete = InspectedPhoto;
            int idx = toDelete.PhotoIndex;
            string spot = toDelete.TargetSpotName;

            _allPhotos.Remove(toDelete);
            TotalPinnedCount = Mathf.Max(0, TotalPinnedCount - 1);

            _showDeleteConfirmModal = false;
            CloseInspectPhoto();

            Destroy(toDelete.gameObject);
            Debug.Log($"[ScreenCaptureArchiver] 벽면 폴라로이드 사진 #{idx} '{spot}' 삭제 완료 (남은 부착 사진: {TotalPinnedCount}장)");
        }

        public void OpenInspectPhoto(PolaroidPhoto photo)
        {
            if (photo == null) return;
            IsInspectingPhoto = true;
            IsAnyPhotoInspecting = true;
            InspectedPhoto = photo;
            _inspectOpenedFrame = Time.frameCount;

            IsFountainPenMode = false;
            _showDeleteConfirmModal = false;
            _lastDrawingUvPos = -Vector2.one;
            _pendingCursorRelockFrames = 0;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log($"[ScreenCaptureArchiver] '{photo.TargetSpotName}' 사진 확대 감상 시작");
        }

        public void CloseInspectPhoto()
        {
            if (InspectedPhoto != null)
            {
                InspectedPhoto.ApplyDrawing();
            }

            IsInspectingPhoto = false;
            IsAnyPhotoInspecting = false;
            IsFountainPenMode = false;
            _showDeleteConfirmModal = false;
            _lastDrawingUvPos = -Vector2.one;
            InspectedPhoto = null;
            _lastInspectClosedFrame = Time.frameCount;
            _pendingCursorRelockFrames = 2;

            if (_playerController != null)
            {
                _playerController.LockCursor(true);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            Debug.Log("[ScreenCaptureArchiver] 사진 확대 감상 닫기");
        }

        private void LateUpdate()
        {
            // Unity 에디터에서 ESC로 감상 창을 닫을 때 에디터가 커서를 푸는 현상을 다음 프레임에 확실히 복구
            if (_pendingCursorRelockFrames > 0)
            {
                _pendingCursorRelockFrames--;
                if (!IsInspectingPhoto && !IsAnyPhotoInspecting && !GameEvents.IsIntroBlockingInput && !PermanentLightingSystem.IsEndingOverlayActive)
                {
                    if (_playerController != null)
                    {
                        _playerController.LockCursor(true);
                    }
                    else
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                }
            }
        }

        // =========================================================================
        // HUD 및 인터랙션 안내 문구
        // =========================================================================
        private void OnGUI()
        {
            // 인트로 중이거나 스크린샷 캡처 중에는 UI 숨김
            if (GameEvents.IsIntroBlockingInput || IsCapturingFrame) return;

            // 1. 사진 자세히 보기(Inspection) 모달
            if (IsInspectingPhoto && InspectedPhoto != null && InspectedPhoto.PhotoTexture != null)
            {
                float modalWidth = Mathf.Min(560f, Screen.width * 0.85f);
                float modalHeight = modalWidth * 1.25f;
                Rect modalRect = new Rect((Screen.width - modalWidth) * 0.5f, (Screen.height - modalHeight) * 0.46f, modalWidth, modalHeight);

                Color prevColor = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.80f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

                // 폴라로이드 외곽 종이 베이스
                GUI.color = new Color(0.97f, 0.96f, 0.93f, 1f);
                GUI.DrawTexture(modalRect, Texture2D.whiteTexture);

                // 사진 영역 (정방형)
                float photoPadding = modalWidth * 0.08f;
                float photoSize = modalWidth - (photoPadding * 2f);
                Rect photoRect = new Rect(modalRect.x + photoPadding, modalRect.y + photoPadding, photoSize, photoSize);

                GUI.color = Color.white;
                GUI.DrawTexture(photoRect, InspectedPhoto.PhotoTexture, ScaleMode.ScaleAndCrop);

                // 만년필 잉크 레이어 (손글씨 / 드로잉)
                if (InspectedPhoto.DrawingTexture != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(modalRect, InspectedPhoto.DrawingTexture, ScaleMode.StretchToFill);
                }

                // 하단 텍스트 및 날짜
                GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 17,
                    fontStyle = FontStyle.Bold
                };
                titleStyle.normal.textColor = new Color(0.18f, 0.16f, 0.15f);

                Rect textRect = new Rect(modalRect.x, modalRect.y + photoPadding + photoSize + 10f, modalWidth, 26f);
                GUI.Label(textRect, $"{InspectedPhoto.TargetSpotName}의 기억 #{InspectedPhoto.PhotoIndex}", titleStyle);

                GUIStyle subStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Italic
                };
                subStyle.normal.textColor = new Color(0.45f, 0.42f, 0.40f);
                Rect dateRect = new Rect(modalRect.x, textRect.yMax, modalWidth, 22f);
                GUI.Label(dateRect, $"{InspectedPhoto.CaptureTimestamp} 촬영됨", subStyle);

                // -------------------------------------------------------------
                // 만년필 및 지우개 드로잉 마우스 이벤트 처리
                // -------------------------------------------------------------
                if (IsFountainPenMode && !_showDeleteConfirmModal)
                {
                    Event evt = Event.current;
                    if (evt != null)
                    {
                        Vector2 mPos = evt.mousePosition;
                        if (modalRect.Contains(mPos))
                        {
                            float relX = (mPos.x - modalRect.x) / modalRect.width;
                            float relY = (mPos.y - modalRect.y) / modalRect.height;
                            Vector2 uvPos = new Vector2(
                                Mathf.Clamp(relX * PolaroidPhoto.CanvasWidth, 0, PolaroidPhoto.CanvasWidth - 1),
                                Mathf.Clamp((1f - relY) * PolaroidPhoto.CanvasHeight, 0, PolaroidPhoto.CanvasHeight - 1)
                            );

                            if (evt.type == EventType.MouseDown && evt.button == 0)
                            {
                                _lastDrawingUvPos = uvPos;
                                if (CurrentPenTool == PenToolType.FountainPen)
                                {
                                    InspectedPhoto.DrawCircleBrush((int)uvPos.x, (int)uvPos.y, CurrentInkColor, 2);
                                    ProceduralAudioSystem.PlayPenScratchSound(3f);
                                }
                                else
                                {
                                    InspectedPhoto.EraseCircleBrush((int)uvPos.x, (int)uvPos.y, 12);
                                    ProceduralAudioSystem.PlayEraserScratchSound(3f);
                                }
                                InspectedPhoto.ApplyDrawing();
                                evt.Use();
                            }
                            else if (evt.type == EventType.MouseDrag && evt.button == 0)
                            {
                                if (_lastDrawingUvPos.x >= 0)
                                {
                                    float strokeDist = Vector2.Distance(_lastDrawingUvPos, uvPos);
                                    if (CurrentPenTool == PenToolType.FountainPen)
                                    {
                                        InspectedPhoto.DrawLine(_lastDrawingUvPos, uvPos, CurrentInkColor, 2);
                                        ProceduralAudioSystem.PlayPenScratchSound(strokeDist);
                                    }
                                    else
                                    {
                                        InspectedPhoto.EraseLine(_lastDrawingUvPos, uvPos, 12);
                                        ProceduralAudioSystem.PlayEraserScratchSound(strokeDist);
                                    }
                                    InspectedPhoto.ApplyDrawing();
                                }
                                _lastDrawingUvPos = uvPos;
                                evt.Use();
                            }
                            else if (evt.type == EventType.MouseUp && evt.button == 0)
                            {
                                _lastDrawingUvPos = -Vector2.one;
                                InspectedPhoto.ApplyDrawing();
                                evt.Use();
                            }
                        }
                        else if (evt.type == EventType.MouseUp)
                        {
                            _lastDrawingUvPos = -Vector2.one;
                        }
                    }
                }

                // -------------------------------------------------------------
                // 모드별 툴바 및 버튼
                // -------------------------------------------------------------
                if (IsFountainPenMode)
                {
                    // 상단 모드 배너
                    Rect topBannerRect = new Rect(modalRect.x, modalRect.y - 42f, modalWidth, 34f);
                    GUI.color = new Color(0.15f, 0.12f, 0.08f, 0.95f);
                    GUI.Box(topBannerRect, GUIContent.none);
                    GUIStyle bannerStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 13,
                        fontStyle = FontStyle.Bold
                    };
                    bannerStyle.normal.textColor = CurrentPenTool == PenToolType.FountainPen
                        ? new Color(1.0f, 0.88f, 0.45f)
                        : new Color(0.5f, 0.9f, 1.0f);

                    string bannerText = CurrentPenTool == PenToolType.FountainPen
                        ? "✒️ 만년필 필기 모드 — 마우스로 날짜, 서명, 그림을 자유롭게 적어보세요"
                        : "🧹 지우개 모드 — 마우스 드래그로 지우고 싶은 만년필 잉크를 지우세요";
                    GUI.color = Color.white;
                    GUI.Label(topBannerRect, bannerText, bannerStyle);

                    // 하단 툴바
                    Rect toolbarRect = new Rect(modalRect.x, modalRect.yMax + 10f, modalWidth, 48f);
                    GUI.color = new Color(0.12f, 0.12f, 0.12f, 0.94f);
                    GUI.Box(toolbarRect, GUIContent.none);

                    GUI.color = Color.white;
                    float btnY = toolbarRect.y + 8f;
                    float btnH = 32f;

                    // 도구 전환: 펜(B) vs 지우개(X)
                    GUI.color = CurrentPenTool == PenToolType.FountainPen ? new Color(1.0f, 0.9f, 0.6f) : Color.white;
                    if (GUI.Button(new Rect(toolbarRect.x + 8f, btnY, 78f, btnH), "✒️ 펜 (B)"))
                    {
                        CurrentPenTool = PenToolType.FountainPen;
                    }

                    GUI.color = CurrentPenTool == PenToolType.Eraser ? new Color(0.6f, 0.9f, 1.0f) : Color.white;
                    if (GUI.Button(new Rect(toolbarRect.x + 90f, btnY, 82f, btnH), "🧹 지우개 (X)"))
                    {
                        CurrentPenTool = PenToolType.Eraser;
                    }
                    GUI.color = Color.white;

                    // 잉크 색상 선택 버튼 3종 (1: 검정, 2: 빨강, 3: 파랑)
                    if (GUI.Button(new Rect(toolbarRect.x + 176f, btnY, 72f, btnH), _inkColorIndex == 0 ? "● 검정" : "검정 (1)"))
                    {
                        CurrentPenTool = PenToolType.FountainPen;
                        SetInkColor(0);
                    }
                    if (GUI.Button(new Rect(toolbarRect.x + 252f, btnY, 76f, btnH), _inkColorIndex == 1 ? "● 빨강" : "빨강 (2)"))
                    {
                        CurrentPenTool = PenToolType.FountainPen;
                        SetInkColor(1);
                    }
                    if (GUI.Button(new Rect(toolbarRect.x + 332f, btnY, 72f, btnH), _inkColorIndex == 2 ? "● 파랑" : "파랑 (3)"))
                    {
                        CurrentPenTool = PenToolType.FountainPen;
                        SetInkColor(2);
                    }

                    // 잉크 전체 지우기 버튼
                    if (GUI.Button(new Rect(toolbarRect.x + 408f, btnY, 74f, btnH), "전체삭제 (C)"))
                    {
                        InspectedPhoto.ClearDrawing();
                        ProceduralAudioSystem.PlayTrashSound();
                    }

                    // 작성 완료 버튼
                    if (GUI.Button(new Rect(toolbarRect.x + 486f, btnY, 66f, btnH), "완료 (ESC)"))
                    {
                        IsFountainPenMode = false;
                        _lastDrawingUvPos = -Vector2.one;
                        InspectedPhoto.ApplyDrawing();
                    }
                }
                else
                {
                    // 일반 감상 모드 하단 컨트롤 바
                    Rect inspectBarRect = new Rect(modalRect.x, modalRect.yMax + 10f, modalWidth, 48f);
                    GUI.color = new Color(0.12f, 0.12f, 0.12f, 0.94f);
                    GUI.Box(inspectBarRect, GUIContent.none);

                    GUI.color = Color.white;
                    float btnY = inspectBarRect.y + 8f;
                    float btnH = 32f;

                    // 만년필로 기록하기 버튼
                    if (GUI.Button(new Rect(inspectBarRect.x + 8f, btnY, 142f, btnH), "✒️ 만년필 필기 (B)"))
                    {
                        IsFountainPenMode = true;
                        CurrentPenTool = PenToolType.FountainPen;
                        _lastDrawingUvPos = -Vector2.one;
                    }

                    // 지우개 버튼
                    if (GUI.Button(new Rect(inspectBarRect.x + 154f, btnY, 115f, btnH), "🧹 지우개 (X)"))
                    {
                        IsFountainPenMode = true;
                        CurrentPenTool = PenToolType.Eraser;
                        _lastDrawingUvPos = -Vector2.one;
                    }

                    // 사진 삭제 버튼
                    GUI.color = new Color(1.0f, 0.7f, 0.7f);
                    if (GUI.Button(new Rect(inspectBarRect.x + 273f, btnY, 142f, btnH), "🗑️ 사진 삭제 (Delete)"))
                    {
                        _showDeleteConfirmModal = true;
                    }
                    GUI.color = Color.white;

                    // 닫기 버튼
                    if (GUI.Button(new Rect(inspectBarRect.x + 419f, btnY, 133f, btnH), "✖ 닫기 (E / ESC)"))
                    {
                        if (Event.current != null) Event.current.Use();
                        CloseInspectPhoto();
                    }
                }

                // -------------------------------------------------------------
                // 사진 삭제 확인 다이얼로그 모달 (Delete 누름 시)
                // -------------------------------------------------------------
                if (_showDeleteConfirmModal)
                {
                    float confirmW = 460f;
                    float confirmH = 200f;
                    Rect confirmRect = new Rect((Screen.width - confirmW) * 0.5f, (Screen.height - confirmH) * 0.5f, confirmW, confirmH);

                    // 딤 배경
                    GUI.color = new Color(0f, 0f, 0f, 0.85f);
                    GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

                    // 다이얼로그 박스
                    GUI.color = new Color(0.16f, 0.10f, 0.10f, 0.98f);
                    GUI.Box(confirmRect, GUIContent.none);

                    GUI.color = Color.white;
                    GUIStyle dialogTitleStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 17,
                        fontStyle = FontStyle.Bold
                    };
                    dialogTitleStyle.normal.textColor = new Color(1.0f, 0.45f, 0.45f);

                    GUI.Label(new Rect(confirmRect.x, confirmRect.y + 20f, confirmW, 28f), "🗑️ 폴라로이드 사진 삭제 확인", dialogTitleStyle);

                    GUIStyle dialogDescStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 13,
                        fontStyle = FontStyle.Normal
                    };
                    dialogDescStyle.normal.textColor = new Color(0.92f, 0.90f, 0.88f);

                    GUI.Label(new Rect(confirmRect.x + 20f, confirmRect.y + 55f, confirmW - 40f, 50f),
                        $"이 사진을 벽면에서 완전히 삭제하시겠습니까?\n삭제된 사진은 복구되지 않습니다.", dialogDescStyle);

                    float dlgBtnY = confirmRect.y + 130f;
                    float dlgBtnW = 190f;
                    float dlgBtnH = 38f;

                    // 영구 삭제 버튼
                    GUI.color = new Color(1.0f, 0.35f, 0.35f);
                    if (GUI.Button(new Rect(confirmRect.x + 30f, dlgBtnY, dlgBtnW, dlgBtnH), "🗑️ 영구 삭제 (Delete / Enter)"))
                    {
                        DeleteInspectedPhoto();
                    }

                    // 취소 버튼
                    GUI.color = Color.white;
                    if (GUI.Button(new Rect(confirmRect.x + confirmW - dlgBtnW - 30f, dlgBtnY, dlgBtnW, dlgBtnH), "✖ 취소 (ESC)"))
                    {
                        _showDeleteConfirmModal = false;
                    }
                }

                GUI.color = prevColor;
                return;
            }

            // 2. 벽면 조준 시 사진 걸기 안내 문구
            if (HasPhotoInHand && CanPinToWall)
            {
                float promptWidth = 520f;
                float promptHeight = 44f;
                Rect promptRect = new Rect((Screen.width - promptWidth) * 0.5f, Screen.height * 0.72f, promptWidth, promptHeight);

                Color prev = GUI.color;
                GUI.color = new Color(0.12f, 0.10f, 0.08f, 0.92f);
                GUI.Box(promptRect, GUIContent.none);

                GUIStyle promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
                promptStyle.normal.textColor = new Color(1.0f, 0.88f, 0.45f);

                GUI.color = Color.white;
                string photoLabel = CurrentHoldingPhoto != null ? $"최근 사진 #{CurrentHoldingPhoto.PhotoIndex}" : "사진";
                GUI.Label(promptRect, $"[E] 대장간 벽에 걸기 ({photoLabel}부터 부착 • 남은 {PhotosInHandCount}장)", promptStyle);
                GUI.color = prev;
            }
            // 3. 손에 사진을 쥐고 있을 때 우측 하단 폴라로이드 나열 UI (조준 중 숨김 옵션 반영)
            bool isAimingNow = (_viewfinder != null && _viewfinder.IsAiming);
            if (HasPhotoInHand && showRightBottomPhotoTray)
            {
                if (!hideThumbnailsWhileAiming || !isAimingNow)
                {
                    DrawRightBottomPhotoTray();
                }
            }
            else if (HasPhotoInHand && !CanPinToWall)
            {
                float guideWidth = 520f;
                float guideHeight = 34f;
                Rect guideRect = new Rect((Screen.width - guideWidth) * 0.5f, Screen.height * 0.90f, guideWidth, guideHeight);

                Color prev = GUI.color;
                GUI.color = new Color(0.08f, 0.08f, 0.08f, 0.88f);
                GUI.Box(guideRect, GUIContent.none);

                GUIStyle guideStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Normal
                };
                guideStyle.normal.textColor = new Color(0.95f, 0.92f, 0.85f);

                GUI.color = Color.white;
                string countLabel = PhotosInHandCount > 1 ? $"{PhotosInHandCount}장 소지 중 (최근 촬영본 우선)" : "1장 소지 중";
                GUI.Label(guideRect, $"폴라로이드 {countLabel} — 벽면을 바라보고 [E]를 눌러 하나씩 부착하세요.", guideStyle);
                GUI.color = prev;
            }
        }

        private void DrawRightBottomPhotoTray()
        {
            if (_handPhotos.Count == 0) return;

            int visibleCount = Mathf.Min(_handPhotos.Count, maxVisibleThumbnails);
            int startIdx = _handPhotos.Count - visibleCount;

            float cardW = thumbnailWidth;
            float cardH = cardW * 1.24f;
            float totalCardsWidth = visibleCount * cardW + (visibleCount - 1) * thumbnailSpacing;
            float headerHeight = 26f;
            float headerGap = 6f;

            float startX = Screen.width - trayMarginRight - totalCardsWidth;
            float cardTopY = Screen.height - trayMarginBottom - cardH;

            Color prevColor = GUI.color;

            // 상단 요약 배지 (총 보유 장수 + 부착 안내)
            float badgeWidth = Mathf.Max(totalCardsWidth, 240f);
            float badgeX = Screen.width - trayMarginRight - badgeWidth;
            Rect headerRect = new Rect(badgeX, cardTopY - headerHeight - headerGap, badgeWidth, headerHeight);

            GUI.color = new Color(0.08f, 0.07f, 0.06f, 0.85f);
            GUI.DrawTexture(headerRect, Texture2D.whiteTexture);

            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(8, 10, 0, 0)
            };
            headerStyle.normal.textColor = CanPinToWall
                ? new Color(1.0f, 0.88f, 0.42f)
                : new Color(0.95f, 0.92f, 0.86f);

            int hiddenCount = _handPhotos.Count - visibleCount;
            string overflowText = hiddenCount > 0 ? $" (+{hiddenCount}장)" : "";
            string actionHint = CanPinToWall ? "[E] 벽에 붙이기 가능" : "벽 보고 [E] 부착";
            GUI.color = Color.white;
            GUI.Label(headerRect, $"📸 {PhotosInHandCount}장{overflowText}  •  {actionHint}", headerStyle);

            GUIStyle captionStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            captionStyle.normal.textColor = new Color(0.18f, 0.16f, 0.14f);

            GUIStyle nextTagStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 9,
                fontStyle = FontStyle.Bold
            };
            nextTagStyle.normal.textColor = new Color(0.15f, 0.10f, 0.02f);

            // 오래된 사진(왼쪽) -> 가장 최근 사진(오른쪽, NEXT 부착 대상) 순으로 나열
            for (int k = 0; k < visibleCount; k++)
            {
                PolaroidPhoto photo = _handPhotos[startIdx + k];
                if (photo == null) continue;

                bool isNextToPin = (startIdx + k == _handPhotos.Count - 1);
                float x = startX + k * (cardW + thumbnailSpacing);
                Rect cardRect = new Rect(x, cardTopY, cardW, cardH);

                // 다음 부착 대상 카드 강조 테두리
                if (isNextToPin)
                {
                    Rect borderRect = new Rect(cardRect.x - 2f, cardRect.y - 2f, cardRect.width + 4f, cardRect.height + 4f);
                    GUI.color = new Color(1.0f, 0.84f, 0.32f, 0.98f);
                    GUI.DrawTexture(borderRect, Texture2D.whiteTexture);
                }
                else
                {
                    Rect shadowRect = new Rect(cardRect.x + 2f, cardRect.y + 2f, cardRect.width, cardRect.height);
                    GUI.color = new Color(0f, 0f, 0f, 0.42f);
                    GUI.DrawTexture(shadowRect, Texture2D.whiteTexture);
                }

                // 폴라로이드 흰색 종이 프레임
                GUI.color = new Color(0.97f, 0.96f, 0.93f, 0.98f);
                GUI.DrawTexture(cardRect, Texture2D.whiteTexture);

                // 내부 사진 영역
                float pad = Mathf.Max(4f, cardW * 0.06f);
                float bottomCaptionH = Mathf.Max(18f, cardH * 0.22f);
                Rect texRect = new Rect(
                    cardRect.x + pad,
                    cardRect.y + pad,
                    cardRect.width - pad * 2f,
                    cardRect.height - pad - bottomCaptionH
                );

                if (photo.PhotoTexture != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(texRect, photo.PhotoTexture, ScaleMode.ScaleAndCrop);
                }
                else
                {
                    GUI.color = new Color(0.2f, 0.2f, 0.2f, 1f);
                    GUI.DrawTexture(texRect, Texture2D.whiteTexture);
                }

                // NEXT 배지 (가장 최근 사진)
                if (isNextToPin)
                {
                    Rect tagRect = new Rect(texRect.x + 2f, texRect.y + 2f, 34f, 14f);
                    GUI.color = new Color(1.0f, 0.85f, 0.35f, 0.95f);
                    GUI.DrawTexture(tagRect, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(tagRect, "NEXT", nextTagStyle);
                }

                // 하단 번호 & 스팟명 캡션
                Rect capRect = new Rect(cardRect.x + 3f, texRect.yMax + 1f, cardRect.width - 6f, bottomCaptionH - 2f);
                GUI.color = Color.white;
                GUI.Label(capRect, $"#{photo.PhotoIndex} {photo.TargetSpotName}", captionStyle);
            }

            GUI.color = prevColor;
        }
    }
}
