using UnityEngine;
using UnityEngine.UI; // uGUI 슬라이드를 사용할 때 필요

public class SunController : MonoBehaviour
{
    [Header("Light Settings")]
    [Tooltip("회전시킬 Directional Light를 연결해주세요.")]
    public Light directionalLight;

    [Header("UI Settings")]
    [Tooltip("시간을 조절할 UI 슬라이드를 연결해주세요.")]
    public Slider timeSlider;

    void Start()
    {
        // 슬라이드가 연결되어 있다면 값이 바뀔 때마다 메서드가 호출되도록 이벤트 등록
        if (timeSlider != null)
        {
            // 기본값 설정 (0 ~ 1 사이로 동작)
            timeSlider.minValue = 0f;
            timeSlider.maxValue = 1f;

            timeSlider.onValueChanged.AddListener(OnSliderValueChanged);

            // 초기 슬라이드 값에 맞춰 빛 회전 초기화
            OnSliderValueChanged(timeSlider.value);
        }
        else
        {
            Debug.LogWarning("Time Slider가 연결되지 않았습니다!");
        }
    }

    // 슬라이드 값이 변할 때 실행되는 함수
    public void OnSliderValueChanged(float value)
    {
        if (directionalLight == null) return;

        // 슬라이드 값(0~1)을 0도~360도 회전값으로 변환
        // X축 회전(Pitch)을 조절하면 태양이 떠오르고 지는 각도를 만들 수 있습니다.
        float xRotation = value * 360f;

        // X축을 기준으로 회전시키고, Y축과 Z축은 원하는 기본 각도 유지 (예: Y축 170도 등)
        directionalLight.transform.rotation = Quaternion.Euler(xRotation, 170f, 0f);

        // 추가 연출: 시간에 따라 빛의 밝기(Intensity)나 색상을 조절하고 싶다면 여기에 작성할 수 있습니다.
        // 예: 밤(X축 회전이 90도~270도 사이)일 때 빛을 약하게 만들기
        UpdateLightIntensity(xRotation);
    }

    void UpdateLightIntensity(float xRot)
    {
        // 0도(낮) ~ 180도(저녁/밤) 구간을 기준으로 계산 (간단한 예시)
        // 각도가 수평 아래로 내려가면(90도~270도) 밤으로 간주
        if (xRot > 90f && xRot < 270f)
        {
            // 밤에는 빛을 부드럽게 꺼줌
            directionalLight.intensity = 0.1f;
        }
        else
        {
            // 낮이나 노을에는 밝기 유지
            directionalLight.intensity = 1.0f;
        }
    }

    void OnDestroy()
    {
        // 메모리 누수 방지를 위해 이벤트 리스너 해제
        if (timeSlider != null)
        {
            timeSlider.onValueChanged.RemoveListener(OnSliderValueChanged);
        }
    }
}