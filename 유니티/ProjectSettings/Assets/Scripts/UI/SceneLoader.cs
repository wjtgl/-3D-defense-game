using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// 메인 화면 버튼 기능을 관리하는 스크립트
// 빈 GameObject (예: UIManager)에 붙임
public class SceneLoader : MonoBehaviour
{
    // Start 버튼 → Stage Select 씬으로 이동
    public void OnClickStart()
    {
        SceneManager.LoadScene("Stage Select");
    }

    // 종료 버튼
    public void OnClickExit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // 뒤로가기 버튼 → Main Menu 씬으로 이동
    public void OnClickBack()
    {
        SceneManager.LoadScene("Main Menu");
    }

    // Stage Select 전용

    [Header("Stage Select")]
    public GameObject stage1Text;
    public GameObject stage2Text;
    public GameObject stage3Text;

    void Start()
    {
        // Stage Select 씬에서만 실행 (Main Menu에는 해당 오브젝트가 없으니까)
        if (stage1Text != null) SetStageText(0);

        // 설정 패널 시작 시 숨김
        if (settingsPanel != null) settingsPanel.SetActive(false);

        // 크레딧 패널 시작 시 숨김
        if (creditsPanel != null) creditsPanel.SetActive(false);

        // PlayerPrefs에서 저장된 볼륨 불러오기
        // 저장된 값 없으면 기본값 1로 설정
        float savedBGM = PlayerPrefs.GetFloat("BGMVolume", 1f);
        float savedSFX = PlayerPrefs.GetFloat("SFXVolume", 1f);

        if (bgmSlider != null)
        {
            bgmSlider.value = savedBGM;
            UpdateBGMText(savedBGM);
        }
        if (sfxSlider != null)
        {
            sfxSlider.value = savedSFX;
            UpdateSFXText(savedSFX);
        }

        // BGM 실제 볼륨 적용
        if (BGMManager.Instance != null)
            BGMManager.Instance.SetVolume(savedBGM);
    }

    // 인덱스에 맞는 텍스트만 켜고 나머지는 끔
    private void SetStageText(int index)
    {
        // 각각 null 체크 ? Stage Select 씬에서만 존재하는 오브젝트라 Main Menu에서 에러 방지
        if (stage1Text != null) stage1Text.SetActive(index == 0);
        if (stage2Text != null) stage2Text.SetActive(index == 1);
        if (stage3Text != null) stage3Text.SetActive(index == 2);
    }

    public void OnHoverStage1() { SetStageText(0); }
    public void OnHoverStage2() { SetStageText(1); }
    public void OnHoverStage3() { SetStageText(2); }

    public void OnClickStage1() { SceneManager.LoadScene("Stage 1"); }
    public void OnClickStage2() { Debug.Log("Stage 2 준비 중"); }
    public void OnClickStage3() { Debug.Log("Stage 3 준비 중"); }

    // 설정 패널 전용 (Main Menu -> Settings)

    [Header("설정 패널")]
    public GameObject settingsPanel;        // Settings → Panel 오브젝트
    public Slider bgmSlider;                // 배경음 슬라이더
    public Slider sfxSlider;                // 효과음 슬라이더
    public TextMeshProUGUI bgmPercentText;  // 배경음 퍼센트 텍스트
    public TextMeshProUGUI sfxPercentText;  // 효과음 퍼센트 텍스트

    // 설정 아이콘 클릭 시 패널 열기/닫기 토글
    public void OnClickSettings()
    {
        if (settingsPanel == null) return;
        bool isOpen = settingsPanel.activeSelf;
        settingsPanel.SetActive(!isOpen);
    }

    // BGM 슬라이더 값 변경 시 호출 (OnValueChanged에 연결)
    public void OnBGMSliderChanged(float value)
    {
        UpdateBGMText(value);

        // BGMManager에 실시간 볼륨 적용
        if (BGMManager.Instance != null)
            BGMManager.Instance.SetVolume(value);

        // PlayerPrefs 자동저장
        PlayerPrefs.SetFloat("BGMVolume", value);
    }

    // SFX 슬라이더 값 변경 시 호출 (OnValueChanged에 연결)
    public void OnSFXSliderChanged(float value)
    {
        UpdateSFXText(value);

        // SFX 파일 생기면 여기에 연동
        // PlayerPrefs 자동저장
        PlayerPrefs.SetFloat("SFXVolume", value);
    }

    // 확인 버튼 → 패널 닫기
    public void OnClickConfirm()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    // 슬라이더 값 0~1을 0~100% 텍스트로 변환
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

    [Header("크레딧 패널")]
    public GameObject creditsPanel; // CreditsPanel 오브젝트 연결

    public void OnClickCredits()
    {
        if (creditsPanel == null) return;
        creditsPanel.SetActive(true);
    }

    public void OnClickCreditsClose()
    {
        if (creditsPanel == null) return;
        creditsPanel.SetActive(false);
    }
}