using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 정의 : 인게임 설정 패널의 슬라이더 연동 스크립트
// SettingsUI 오브젝트에 붙이고 Inspector에서 슬롯 연결
public class SettingsUI : MonoBehaviour
{
    [Header("BGM 슬라이더")]
    public Slider bgmSlider;                    // BGM > Slider
    public TextMeshProUGUI bgmPercentText;      // BGM > BGMTextPercent

    [Header("SFX 슬라이더")]
    public Slider sfxSlider;                    // SFX > Slider
    public TextMeshProUGUI sfxPercentText;      // SFX > SFXTextPercent

    void Start()
    {
        // PlayerPrefs에서 저장된 볼륨 불러와서 슬라이더 초기화
        float savedBGM = PlayerPrefs.GetFloat("BGMVolume", 1f);
        float savedSFX = PlayerPrefs.GetFloat("SFXVolume", 1f);

        if (bgmSlider != null)
        {
            bgmSlider.value = savedBGM;
            UpdateBGMText(savedBGM);
            // OnValueChanged 코드로 등록
            bgmSlider.onValueChanged.AddListener(OnBGMSliderChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = savedSFX;
            UpdateSFXText(savedSFX);
            // OnValueChanged 코드로 등록
            sfxSlider.onValueChanged.AddListener(OnSFXSliderChanged);
        }
    }

    // BGM 슬라이더 값 변경 시 호출
    public void OnBGMSliderChanged(float value)
    {
        UpdateBGMText(value);

        // BGMManager 실시간 볼륨 적용
        if (BGMManager.Instance != null)
            BGMManager.Instance.SetVolume(value);

        // PlayerPrefs 자동 저장
        PlayerPrefs.SetFloat("BGMVolume", value);
    }

    // SFX 슬라이더 값 변경 시 호출
    public void OnSFXSliderChanged(float value)
    {
        UpdateSFXText(value);

        // SFXManager 실시간 볼륨 적용
        if (SFXManager.Instance != null)
            SFXManager.Instance.SetVolume(value);

        // PlayerPrefs 자동 저장
        PlayerPrefs.SetFloat("SFXVolume", value);
    }

    // 슬라이더 값 0~1을 0~100 정수 텍스트로 변환
    private void UpdateBGMText(float value)
    {
        if (bgmPercentText != null)
            bgmPercentText.text = $"{Mathf.RoundToInt(value * 100)}";
    }

    private void UpdateSFXText(float value)
    {
        if (sfxPercentText != null)
            sfxPercentText.text = $"{Mathf.RoundToInt(value * 100)}";
    }
}