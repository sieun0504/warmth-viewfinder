using UnityEngine;

namespace WarmthViewfinder.Core
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class CameraPickupItem : MonoBehaviour, IInteractable
    {
        [Header("상호작용 설정")]
        [SerializeField] private string promptText = "[E] 오래된 카메라 들기";
        [SerializeField] private float bobbingSpeed = 2f;
        [SerializeField] private float bobbingHeight = 0.05f;

        private Vector3 _initialLocalPos;
        public bool IsPickedUp { get; private set; } = false;

        private void Start()
        {
            _initialLocalPos = transform.localPosition;
        }

        private void Update()
        {
            if (IsPickedUp) return;

            // 은은한 호버 애니메이션으로 상호작용 가능한 아이템임을 암시
            float newY = _initialLocalPos.y + (Mathf.Sin(Time.time * bobbingSpeed) * bobbingHeight);
            transform.localPosition = new Vector3(_initialLocalPos.x, newY, _initialLocalPos.z);
        }

        public string GetInteractionPrompt()
        {
            return promptText;
        }

        public void Interact()
        {
            if (IsPickedUp) return;

            IsPickedUp = true;
            Debug.Log("[CameraPickupItem] 플레이어가 오래된 카메라를 손에 들었습니다.");

            // 카메라 장착 이벤트 발생
            GameEvents.RaiseCameraEquipped(true);

            // 월드 오브젝트 비활성화
            gameObject.SetActive(false);
        }

        public void DropAt(Vector3 position)
        {
            transform.position = position;
            _initialLocalPos = transform.localPosition;
            IsPickedUp = false;
            gameObject.SetActive(true);
            Debug.Log($"[CameraPickupItem] 카메라가 {position}에 내려놓아졌습니다.");
        }
    }
}
