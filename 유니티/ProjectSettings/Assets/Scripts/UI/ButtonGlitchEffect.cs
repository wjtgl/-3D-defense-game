using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 버튼 호버 시 글리치 효과를 주는 스크립트
// 각 버튼 오브젝트에 붙임
public class ButtonGlitchEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("흔들림 설정")]
    public float shakeIntensity = 3f;       // 흔들림 강도
    public float shakeSpeed = 30f;          // 흔들림 속도

    [Header("스케일 설정")]
    public float scalePulseAmount = 0.05f;  // 커졌다 작아지는 정도
    public float scalePulseSpeed = 8f;      // 펄스 속도

    [Header("색상 설정")]
    public Color normalColor = Color.white;
    public Color glitchColor = new Color(0f, 1f, 1f, 1f);      // 시안색 글리치
    public Color clickColor = new Color(1f, 0f, 0.5f, 1f);     // 클릭 시 핑크

    [Header("글리치 깜빡임")]
    public float flickerSpeed = 15f;        // 깜빡임 속도

    private RectTransform rectTransform;
    private Image image;
    private Vector3 originalPosition;
    private Vector3 originalScale;
    private bool isHovering = false;
    private float time = 0f;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        image = GetComponent<Image>();
        originalPosition = rectTransform.localPosition;
        originalScale = rectTransform.localScale;
    }

    void Update()
    {
        if (!isHovering) return;

        time += Time.deltaTime;

        // 흔들림 효과 (Perlin Noise 기반)
        float shakeX = (Mathf.PerlinNoise(time * shakeSpeed, 0f) - 0.5f) * shakeIntensity;
        float shakeY = (Mathf.PerlinNoise(0f, time * shakeSpeed) - 0.5f) * shakeIntensity;
        rectTransform.localPosition = originalPosition + new Vector3(shakeX, shakeY, 0f);

        // 스케일 펄스 효과
        float pulse = 1f + Mathf.Sin(time * scalePulseSpeed) * scalePulseAmount;
        rectTransform.localScale = originalScale * pulse;

        // 색상 깜빡임 효과
        float flicker = Mathf.PerlinNoise(time * flickerSpeed, 0.5f);
        if (image != null)
            image.color = Color.Lerp(normalColor, glitchColor, flicker);
    }

    // 마우스 올릴 때
    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        time = 0f;

        // 호버 효과음 재생
        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayButtonHoverSFX();
    }

    // 마우스 뗄 때 → 원래 상태로 복구
    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        rectTransform.localPosition = originalPosition;
        rectTransform.localScale = originalScale;
        if (image != null)
            image.color = normalColor;
    }

    // 클릭 시 순간 색상 번쩍 + 효과음
    public void OnPointerClick(PointerEventData eventData)
    {
        if (image != null)
            image.color = clickColor;

        // 클릭 효과음 재생
        if (SFXManager.Instance != null)
            SFXManager.Instance.PlayButtonClickSFX();
    }
}