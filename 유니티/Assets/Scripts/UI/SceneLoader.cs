using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// 메인 화면 및 스테이지 선택 버튼 기능을 관리하는 통합 스크립트
// 빈 GameObject (예: UIManager)에 부착
public class SceneLoader : MonoBehaviour
{
    // Start 버튼 → Stage Select 씬으로 이동 (여기도 로딩 씬을 거치게 할 수도 있지만 바로 가려면 기존 유지)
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
        float savedBGM = PlayerPrefs.GetFloat("BGMVolume", 1f);
        float savedSFX = PlayerPrefs.GetFloat("SFXVolume", 1f);

        // BGM 실제 볼륨 적용
        if (BGMManager.Instance != null)
            BGMManager.Instance.SetVolume(savedBGM);
    }

    // 인덱스에 맞는 텍스트만 켜고 나머지는 끔
    private void SetStageText(int index)
    {
        if (stage1Text != null) stage1Text.SetActive(index == 0);
        if (stage2Text != null) stage2Text.SetActive(index == 1);
        if (stage3Text != null) stage3Text.SetActive(index == 2);
    }

    public void OnHoverStage1() { SetStageText(0); }
    public void OnHoverStage2() { SetStageText(1); }
    public void OnHoverStage3() { SetStageText(2); }

    // ★ [수정]: 스테이지 클릭 시 곧바로 안 넘어가고, 로딩 씬("Loading scene")을 거쳐서 이동하도록 연동!
    public void OnClickStage1() { LoadStageWithLoading("Stage 1"); }
    public void OnClickStage2() { LoadStageWithLoading("Stage 2"); }
    public void OnClickStage3() { LoadStageWithLoading("Stage 3"); }

    // 공통: 로딩 씬 호출 전용 내부 함수
    private void LoadStageWithLoading(string targetSceneName)
    {
        PlayerPrefs.SetString("TargetScene", targetSceneName);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Loading scene");
    }

    // 설정 패널 전용 (Main Menu -> Settings)

    [Header("설정 패널")]
    public GameObject settingsPanel;         // Settings → Panel 오브젝트

    // 설정 아이콘 클릭 시 패널 열기/닫기 토글
    public void OnClickSettings()
    {
        if (settingsPanel == null) return;
        bool isOpen = settingsPanel.activeSelf;
        settingsPanel.SetActive(!isOpen);
    }

    // 확인 버튼 → 패널 닫기
    public void OnClickConfirm()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    // 메인 메뉴 설정 패널 닫기 버튼 On Click()에 연결
    public void OnClickSettingsClose()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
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