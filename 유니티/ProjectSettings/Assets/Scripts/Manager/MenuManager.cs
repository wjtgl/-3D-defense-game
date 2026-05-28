using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MenuManager : MonoBehaviour
{
    public static MenuManager instance;

    [Header("메뉴 패널")]
    public GameObject menuPanel;
    public CanvasGroup menuCanvasGroup;
    public GameObject menuBackgroundPanel;

    [Header("패널 애니메이션 설정")]
    public float animDuration = 0.3f;

    [Header("설정 패널")]
    public GameObject settingsUI;

    private bool isMenuOpen = false;
    private bool isSettingsOpen = false;
    private Coroutine animCoroutine;
    private Coroutine settingsCoroutine;
    private CanvasGroup settingsCanvasGroup;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 0f;
            menuCanvasGroup.interactable = false;
            menuCanvasGroup.blocksRaycasts = false;
        }
        if (menuBackgroundPanel != null) menuBackgroundPanel.SetActive(false);

        // 설정 패널 초기화
        if (settingsUI != null)
        {
            settingsCanvasGroup = settingsUI.GetComponent<CanvasGroup>();
            settingsUI.SetActive(false);
            if (settingsCanvasGroup != null)
            {
                settingsCanvasGroup.alpha = 0f;
                settingsCanvasGroup.interactable = false;
                settingsCanvasGroup.blocksRaycasts = false;
            }
        }
    }

    void Update()
    {
        // ESC 키로 메뉴 토글 (씬 전환 중에는 무시)
        if (Input.GetKeyDown(KeyCode.Escape) && menuCanvasGroup != null)
            OnClickMenuButton();
    }

    // Menu_Button On Click()에 연결
    public void OnClickMenuButton()
    {
        if (isMenuOpen) CloseMenu();
        else OpenMenu();
    }

    public void OpenMenu()
    {
        isMenuOpen = true;
        Time.timeScale = 0f;

        // BGM 일시정지
        if (BGMManager.Instance != null)
            BGMManager.Instance.PauseBGM();

        menuPanel.SetActive(true);
        if (menuBackgroundPanel != null) menuBackgroundPanel.SetActive(true);
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(AnimatePanel(menuCanvasGroup, true, animDuration));
    }

    public void CloseMenu()
    {
        if (menuCanvasGroup == null) return;

        // 설정 패널 열려있으면 먼저 닫기
        if (isSettingsOpen) CloseSettings();

        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = StartCoroutine(CloseMenuCoroutine());
    }

    IEnumerator CloseMenuCoroutine()
    {
        yield return StartCoroutine(AnimatePanel(menuCanvasGroup, false, animDuration));

        if (menuCanvasGroup == null) yield break;
        menuPanel.SetActive(false);
        if (menuBackgroundPanel != null) menuBackgroundPanel.SetActive(false);
        isMenuOpen = false;
        Time.timeScale = 1f;

        // BGM 재개 (멈춘 지점부터)
        if (BGMManager.Instance != null)
            BGMManager.Instance.ResumeBGM();
    }

    // 설정 버튼 On Click()에 연결
    public void OnClickSetting()
    {
        if (isSettingsOpen) CloseSettings();
        else OpenSettings();
    }

    public void OpenSettings()
    {
        if (settingsUI == null) return;
        isSettingsOpen = true;

        // 설정 패널을 맨 앞으로
        settingsUI.transform.SetAsLastSibling();
        settingsUI.SetActive(true);

        if (settingsCoroutine != null) StopCoroutine(settingsCoroutine);
        settingsCoroutine = StartCoroutine(AnimatePanel(settingsCanvasGroup, true, animDuration));
    }

    public void CloseSettings()
    {
        if (settingsUI == null) return;
        if (settingsCoroutine != null) StopCoroutine(settingsCoroutine);
        settingsCoroutine = StartCoroutine(CloseSettingsCoroutine());
    }

    IEnumerator CloseSettingsCoroutine()
    {
        yield return StartCoroutine(AnimatePanel(settingsCanvasGroup, false, animDuration));
        if (settingsUI != null) settingsUI.SetActive(false);
        isSettingsOpen = false;
    }

    // 공용 패널 페이드 애니메이션
    IEnumerator AnimatePanel(CanvasGroup cg, bool open, float duration)
    {
        if (cg == null) yield break;

        float elapsed = 0f;
        float startAlpha = open ? 0f : 1f;
        float endAlpha = open ? 1f : 0f;

        cg.interactable = false;
        cg.blocksRaycasts = false;

        while (elapsed < duration)
        {
            if (cg == null) yield break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            cg.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }

        if (cg == null) yield break;
        cg.alpha = endAlpha;

        if (open)
        {
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }
    }

    // 계속하기 버튼 On Click()에 연결
    public void OnClickContinue()
    {
        CloseMenu();
    }

    // 다시하기 버튼 On Click()에 연결
    public void OnClickRestart()
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = null;

        Time.timeScale = 1f;
        if (BGMManager.Instance != null)
            BGMManager.Instance.ResumeBGM();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // 나가기 버튼 On Click()에 연결
    public void OnClickExit()
    {
        if (animCoroutine != null) StopCoroutine(animCoroutine);
        animCoroutine = null;

        Time.timeScale = 1f;
        if (BGMManager.Instance != null)
            BGMManager.Instance.ResumeBGM();
        SceneManager.LoadScene("Stage Select");
    }
}